using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Scritps;
using Object = UnityEngine.Object;

namespace Editor.Tests
{
    public class EnemyMediatorTests
    {
        private GameObject _enemyGO;
        private EnemyMediator _enemy;
        private MethodInfo _awakeMethod;
        private FakeGameLoop _fakeGameLoop;

        [SetUp]
        public void Setup()
        {
            ServiceLocator.ClearAll();

            // Register fake game loop
            _fakeGameLoop = new FakeGameLoop();
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            _enemyGO = new GameObject("TestEnemy");
            var rigidbody = _enemyGO.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            _enemy = _enemyGO.AddComponent<EnemyMediator>();

            // Set reward to 25 via SerializedObject
            var so = new SerializedObject(_enemy);
            var rewardProp = so.FindProperty("reward");
            rewardProp.floatValue = 25f;
            so.ApplyModifiedProperties();

            // Call Awake manually
            _awakeMethod = typeof(EnemyMediator).GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _awakeMethod.Invoke(_enemy, null);
        }

        [TearDown]
        public void Teardown()
        {
            ServiceLocator.ClearAll();
            if (_enemyGO != null)
                Object.DestroyImmediate(_enemyGO);
        }

        [Test]
        public void TakeDamage_Lethal_AddsRewardToGameLoop()
        {
            _enemy.TakeDamage(3f); // maxHealth = 3, lethal hit

            Assert.AreEqual(25f, _fakeGameLoop.Money, 0.001f,
                "GameLoop Money should increase by enemy reward (25) after lethal TakeDamage");
        }

        [Test]
        public void TakeDamage_NonLethal_DoesNotAddReward()
        {
            _enemy.TakeDamage(1f); // Not lethal, health goes from 3 to 2

            Assert.AreEqual(0f, _fakeGameLoop.Money, 0.001f,
                "GameLoop Money should remain 0 when TakeDamage is not lethal");
        }

        [Test]
        public void TakeDamage_Lethal_FiresDiedEvent()
        {
            bool eventFired = false;
            _enemy.Died += (e) => eventFired = true;

            _enemy.TakeDamage(3f);

            Assert.IsTrue(eventFired,
                "Died event should fire after lethal TakeDamage");
        }

        [Test]
        public void Reward_HasDefaultValueOfTen()
        {
            // Create a fresh EnemyMediator without customizing reward
            var freshGO = new GameObject("FreshEnemy");
            var rigidbody = freshGO.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            var freshEnemy = freshGO.AddComponent<EnemyMediator>();

            var so = new SerializedObject(freshEnemy);
            var rewardProp = so.FindProperty("reward");

            Assert.AreEqual(10f, rewardProp.floatValue, 0.001f,
                "Default reward value should be 10");

            Object.DestroyImmediate(freshGO);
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
