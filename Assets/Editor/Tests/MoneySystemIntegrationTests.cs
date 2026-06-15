using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor;
using Scritps;
using Object = UnityEngine.Object;

namespace Editor.Tests
{
    /// <summary>
    /// End-to-end integration tests for the money system.
    /// Tests the full flow: enemy death → reward added → tower purchase → cost deducted → game over freezes everything.
    /// </summary>
    public class MoneySystemIntegrationTests
    {
        private FakeGameLoop _fakeGameLoop;
        private GameObject _enemyGO;
        private EnemyMediator _enemy;
        private MethodInfo _enemyAwakeMethod;

        [SetUp]
        public void Setup()
        {
            ServiceLocator.ClearAll();

            // Register fake game loop
            _fakeGameLoop = new FakeGameLoop();
            _fakeGameLoop.Money = 200f;
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            // Create enemy
            _enemyGO = new GameObject("TestEnemy");
            var rigidbody = _enemyGO.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            _enemy = _enemyGO.AddComponent<EnemyMediator>();

            // Set reward to 25
            var enemySo = new SerializedObject(_enemy);
            var rewardProp = enemySo.FindProperty("reward");
            rewardProp.floatValue = 25f;
            enemySo.ApplyModifiedProperties();

            // Call Awake
            _enemyAwakeMethod = typeof(EnemyMediator).GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _enemyAwakeMethod.Invoke(_enemy, null);
        }

        [TearDown]
        public void Teardown()
        {
            ServiceLocator.ClearAll();
            if (_enemyGO != null)
                Object.DestroyImmediate(_enemyGO);
        }

        [Test]
        public void FullEconomyFlow_KillEnemy_BuildTower_GameOver()
        {
            // === Phase 1: Start with 200 money ===
            Assert.AreEqual(200f, _fakeGameLoop.Money, 0.001f,
                "Setup: GameLoop should start with 200 money");

            // === Phase 2: Kill enemy → reward added ===
            _enemy.TakeDamage(3f); // Lethal — reward = 25
            Assert.AreEqual(225f, _fakeGameLoop.Money, 0.001f,
                "After killing enemy with reward 25: 200 + 25 = 225");

            // === Phase 3: Spend money (simulating tower build) ===
            bool spent = _fakeGameLoop.SpendMoney(80f);
            Assert.IsTrue(spent, "SpendMoney(80) should succeed when Money = 225");
            Assert.AreEqual(145f, _fakeGameLoop.Money, 0.001f,
                "After spending 80 on tower: 225 - 80 = 145");

            // === Phase 4: Insufficient funds returns false ===
            bool overspent = _fakeGameLoop.SpendMoney(999f);
            Assert.IsFalse(overspent, "SpendMoney(999) should fail when Money = 145");
            Assert.AreEqual(145f, _fakeGameLoop.Money, 0.001f,
                "Money should remain 145 after failed spend");

            // === Phase 5: Game over freezes economy ===
            _fakeGameLoop.SetGameOver();
            Assert.IsTrue(_fakeGameLoop.IsGameOver, "GameOver should be set");

            _fakeGameLoop.AddMoney(100f);
            Assert.AreEqual(145f, _fakeGameLoop.Money, 0.001f,
                "After game over, AddMoney should not change money");

            bool postGameOverSpend = _fakeGameLoop.SpendMoney(10f);
            Assert.IsFalse(postGameOverSpend, "After game over, SpendMoney should return false");
            Assert.AreEqual(145f, _fakeGameLoop.Money, 0.001f,
                "After game over, money should remain unchanged");
        }

        [Test]
        public void TowerCostFlow_BuildWhenAffordable_BlockWhenNot()
        {
            var scriptsAssembly = typeof(PointToTower).Assembly;
            var towerMediatorType = scriptsAssembly.GetType("Scritps.TowerMediator");
            var pointerEventsType = scriptsAssembly.GetType("Scritps.PointerInteractionEvents");

            // Create PointToTower environment
            var towerPrefab = new GameObject("TestTowerPrefab");
            var towerMediatorComponent = towerPrefab.AddComponent(towerMediatorType);

            // Set cost = 80
            var towerSo = new SerializedObject(towerMediatorComponent);
            var costProp = towerSo.FindProperty("cost");
            costProp.floatValue = 80f;
            towerSo.ApplyModifiedProperties();

            var pointToTowerGO = new GameObject("TestPointToTower");
            pointToTowerGO.AddComponent<BoxCollider>();
            pointToTowerGO.AddComponent(pointerEventsType);
            var pointToTower = pointToTowerGO.AddComponent<PointToTower>();

            // Assign tower prefab
            var ptSo = new SerializedObject(pointToTower);
            var towerMediatorProp = ptSo.FindProperty("towerMediator");
            towerMediatorProp.objectReferenceValue = towerMediatorComponent;
            ptSo.ApplyModifiedProperties();

            // Call Awake
            var awakeMethod = typeof(PointToTower).GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            awakeMethod.Invoke(pointToTower, null);

            // --- Test: Sufficient money ---
            _fakeGameLoop.Money = 200f;
            int beforeCount = Object.FindObjectsByType(towerMediatorType, FindObjectsSortMode.None).Length;

            var notifyMethod = typeof(PointToTower).GetMethod("NotifyTowerClicked",
                BindingFlags.NonPublic | BindingFlags.Instance);
            notifyMethod.Invoke(pointToTower, null);

            int afterCount = Object.FindObjectsByType(towerMediatorType, FindObjectsSortMode.None).Length;
            Assert.AreEqual(beforeCount + 1, afterCount,
                "Tower should be instantiated when money (200) >= cost (80)");
            Assert.AreEqual(120f, _fakeGameLoop.Money, 0.001f,
                "Money should be reduced by cost (200 - 80 = 120)");

            // --- Test: Insufficient money ---
            _fakeGameLoop.Money = 50f;
            beforeCount = Object.FindObjectsByType(towerMediatorType, FindObjectsSortMode.None).Length;

            // Need a fresh towerMediator component since the previous one was instantiated
            // The existing point still has its pointer disabled from first build
            // So create a second point for the insufficient money test
            var pointToTowerGO2 = new GameObject("TestPointToTower2");
            pointToTowerGO2.AddComponent<BoxCollider>();
            pointToTowerGO2.AddComponent(pointerEventsType);
            var pointToTower2 = pointToTowerGO2.AddComponent<PointToTower>();

            var ptSo2 = new SerializedObject(pointToTower2);
            var towerMediatorProp2 = ptSo2.FindProperty("towerMediator");
            towerMediatorProp2.objectReferenceValue = towerMediatorComponent;
            ptSo2.ApplyModifiedProperties();

            var awakeMethod2 = typeof(PointToTower).GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            awakeMethod2.Invoke(pointToTower2, null);

            notifyMethod.Invoke(pointToTower2, null);

            afterCount = Object.FindObjectsByType(towerMediatorType, FindObjectsSortMode.None).Length;
            Assert.AreEqual(beforeCount, afterCount,
                "Tower should NOT be instantiated when money (50) < cost (80)");
            Assert.AreEqual(50f, _fakeGameLoop.Money, 0.001f,
                "Money should remain unchanged when build is blocked");

            // Cleanup
            Object.DestroyImmediate(towerPrefab);
            Object.DestroyImmediate(pointToTowerGO);
            Object.DestroyImmediate(pointToTowerGO2);
        }

        private class FakeGameLoop : IGameLoop
        {
            public float Money { get; set; }
            public bool IsGameOver { get; set; }
            public bool IsVictory { get; set; }
            public int CurrentWave { get; set; }
            public int TotalWaves { get; set; }
            public event Action<float> MoneyChanged;
            public event Action<int, int> WaveChanged;
            public event Action<bool> GameOverChanged;
            public void AddMoney(float amount)
            {
                if (IsGameOver) return;
                Money += amount;
            }
            public bool SpendMoney(float amount)
            {
                if (IsGameOver || Money < amount) return false;
                Money -= amount;
                return true;
            }
            public void SetGameOver() => IsGameOver = true;
            public void SetVictory() { IsGameOver = true; IsVictory = true; }
            public void UpdateWave(int current, int total)
            {
                CurrentWave = current;
                TotalWaves = total;
                WaveChanged?.Invoke(current, total);
            }
        }
    }
}
