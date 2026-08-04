using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Scritps;
using Object = UnityEngine.Object;

namespace Editor.Tests
{
    /// <summary>
    /// EditMode tests for EnemyMediator2D (2D counterpart of legacy EnemyMediator).
    /// Mirrors the pattern of EnemyMediatorTests: fake IGameLoop in ServiceLocator,
    /// reflection for private lifecycle methods, SerializedObject for private
    /// serialized fields. Lethal TakeDamage ends with Object.Destroy() which is a
    /// no-op (and logs an error) in edit mode — LogAssert.Expect proves the code path.
    /// </summary>
    public class EnemyMediator2DTests
    {
        private const float DefaultMoveSpeed = 2f;

        private GameObject _enemyGO;
        private EnemyMediator2D _enemy;
        private FakeGameLoop _fakeGameLoop;
        private MethodInfo _awakeMethod;
        private MethodInfo _fixedUpdateMethod;
        private readonly List<GameObject> _pathNodes = new List<GameObject>();

        [SetUp]
        public void Setup()
        {
            ServiceLocator.ClearAll();

            _fakeGameLoop = new FakeGameLoop();
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            _enemyGO = new GameObject("TestEnemy2D");
            var rigidbody = _enemyGO.AddComponent<Rigidbody2D>();
            rigidbody.bodyType = RigidbodyType2D.Kinematic;
            _enemyGO.transform.position = Vector3.zero;
            _enemy = _enemyGO.AddComponent<EnemyMediator2D>();

            _awakeMethod = typeof(EnemyMediator2D).GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _fixedUpdateMethod = typeof(EnemyMediator2D).GetMethod("FixedUpdate",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _awakeMethod.Invoke(_enemy, null);
        }

        [TearDown]
        public void Teardown()
        {
            ServiceLocator.ClearAll();
            foreach (var node in _pathNodes)
                if (node != null)
                    Object.DestroyImmediate(node);
            _pathNodes.Clear();
            if (_enemyGO != null)
                Object.DestroyImmediate(_enemyGO);
        }

        private void InvokeFixedUpdate() => _fixedUpdateMethod.Invoke(_enemy, null);

        private PointToPath CreateChain(Vector3 firstPos, Vector3 secondPos)
        {
            var first = new GameObject("PathPoint1").AddComponent<PointToPath>();
            first.transform.position = firstPos;
            var second = new GameObject("PathPoint2").AddComponent<PointToPath>();
            second.transform.position = secondPos;
            first.SetNext(second);
            _pathNodes.Add(first.gameObject);
            _pathNodes.Add(second.gameObject);
            return first;
        }

        private static float Step(float moveSpeed) => moveSpeed * Time.fixedDeltaTime;

        // === Movement (FixedUpdate → MoveTowards) ===

        [Test]
        public void FixedUpdate_MovesTowardConfiguredPathPoint()
        {
            var firstNode = CreateChain(new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f));
            _enemy.Configure(firstNode);

            InvokeFixedUpdate();

            float step = Step(DefaultMoveSpeed);
            Assert.AreEqual(step, _enemyGO.transform.position.x, 0.001f,
                $"Enemy should move {step} units toward the path point in one FixedUpdate");
            Assert.AreEqual(0f, _enemyGO.transform.position.y, 0.001f,
                "Enemy should not move in Y when the path point is at Y=0");
        }

        [Test]
        public void FixedUpdate_MovesFasterWithHigherMoveSpeed()
        {
            var so = new SerializedObject(_enemy);
            var speedProp = so.FindProperty("moveSpeed");
            speedProp.floatValue = 4f;
            so.ApplyModifiedProperties();

            var firstNode = CreateChain(new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f));
            _enemy.Configure(firstNode);

            InvokeFixedUpdate();

            float step = Step(4f);
            Assert.AreEqual(step, _enemyGO.transform.position.x, 0.001f,
                $"Enemy with moveSpeed=4 should move {step} units in one FixedUpdate");
        }

        [Test]
        public void FixedUpdate_NotArrived_KeepsFollowingCurrentPathPoint()
        {
            // Node 2 is at a different Y so we can distinguish which node is targeted.
            var firstNode = CreateChain(new Vector3(5f, 0f, 0f), new Vector3(5f, 10f, 0f));
            _enemy.Configure(firstNode);

            InvokeFixedUpdate();

            Assert.AreEqual(Step(DefaultMoveSpeed), _enemyGO.transform.position.x, 0.001f,
                "Enemy should keep moving toward node 1 (X axis) when not arrived yet");
            Assert.AreEqual(0f, _enemyGO.transform.position.y, 0.001f,
                "Enemy should NOT move toward node 2 (Y axis) before reaching node 1");
        }

        [Test]
        public void FixedUpdate_Arrived_AdvancesToNextPathPoint()
        {
            var firstNode = CreateChain(new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f));
            _enemyGO.transform.position = new Vector3(4.95f, 0f, 0f); // within arriveDistance (0.1)
            _enemy.Configure(firstNode);

            InvokeFixedUpdate(); // arrives at node 1 → advances to node 2
            InvokeFixedUpdate(); // now moving toward node 2 (X=10)

            Assert.Greater(_enemyGO.transform.position.x, 5f,
                "Enemy should have advanced past node 1 and be moving toward node 2");
            Assert.AreEqual(4.95f + 2f * Step(DefaultMoveSpeed), _enemyGO.transform.position.x, 0.001f,
                "Position after arrival+one step should be 4.99 + 0.04 = 5.03 (toward node 2 at X=10)");
        }

        // === TakeDamage ===

        [Test]
        public void TakeDamage_Lethal_FiresDiedEvent()
        {
            bool diedFired = false;
            _enemy.Died += e => diedFired = true;

            // Destroy() logs an error in edit mode; expecting it proves the path executed.
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            _enemy.TakeDamage(3f); // maxHealth = 3

            Assert.IsTrue(diedFired,
                "Died event should fire after lethal TakeDamage");
        }

        [Test]
        public void TakeDamage_Lethal_AddsRewardToGameLoop()
        {
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            _enemy.TakeDamage(3f); // maxHealth = 3, lethal hit

            Assert.AreEqual(10f, _fakeGameLoop.Money, 0.001f,
                "GameLoop Money should increase by default reward (10) after lethal TakeDamage");
        }

        [Test]
        public void TakeDamage_Lethal_AddsCustomReward()
        {
            var so = new SerializedObject(_enemy);
            var rewardProp = so.FindProperty("reward");
            rewardProp.floatValue = 25f;
            so.ApplyModifiedProperties();

            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            _enemy.TakeDamage(3f);

            Assert.AreEqual(25f, _fakeGameLoop.Money, 0.001f,
                "GameLoop Money should increase by the serialized reward (25) after lethal TakeDamage");
        }

        [Test]
        public void TakeDamage_NonLethal_DoesNotFireDiedOrAddReward()
        {
            bool diedFired = false;
            _enemy.Died += e => diedFired = true;

            _enemy.TakeDamage(1f); // health goes 3 → 2, not lethal

            Assert.IsFalse(diedFired,
                "Died event should NOT fire on non-lethal TakeDamage");
            Assert.AreEqual(0f, _fakeGameLoop.Money, 0.001f,
                "GameLoop Money should remain 0 when TakeDamage is not lethal");
        }

        [Test]
        public void DamageAndReward_ExposeConfiguredDefaults()
        {
            Assert.AreEqual(1f, _enemy.Damage, 0.001f,
                "Default Damage should be 1");
            Assert.AreEqual(10f, _enemy.Reward, 0.001f,
                "Default Reward should be 10");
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
            public void AddMoney(float amount) => Money += amount;
            public bool SpendMoney(float amount)
            {
                if (Money < amount) return false;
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
