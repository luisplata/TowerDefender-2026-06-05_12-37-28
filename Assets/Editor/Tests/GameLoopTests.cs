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
    public class GameLoopTests
    {
        private GameObject _go;
        private GameLoop _gameLoop;
        private MethodInfo _awakeMethod;

        [SetUp]
        public void Setup()
        {
            ServiceLocator.ClearAll();

            _go = new GameObject("TestGameLoop");
            _gameLoop = _go.AddComponent<GameLoop>();

            // Set initialMoney via SerializedObject
            var so = new SerializedObject(_gameLoop);
            var initialMoneyProp = so.FindProperty("initialMoney");
            initialMoneyProp.floatValue = 100f;
            so.ApplyModifiedProperties();

            // Cache and invoke Awake (not called automatically in Edit Mode tests)
            _awakeMethod = typeof(GameLoop).GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _awakeMethod.Invoke(_gameLoop, null);
        }

        [TearDown]
        public void Teardown()
        {
            ServiceLocator.ClearAll();
            if (_go != null)
                Object.DestroyImmediate(_go);
        }

        [Test]
        public void Awake_SetsInitialMoney()
        {
            Assert.AreEqual(100f, _gameLoop.Money, 0.001f,
                "Money should be set to initialMoney (100) after Awake");
        }

        [Test]
        public void Awake_RegistersSelfInServiceLocator()
        {
            var retrieved = ServiceLocator.Get<IGameLoop>();
            Assert.AreSame(_gameLoop, retrieved,
                "GameLoop should register itself as IGameLoop in ServiceLocator during Awake");
        }

        [Test]
        public void AddMoney_IncreasesBalance()
        {
            _gameLoop.AddMoney(50f);

            Assert.AreEqual(150f, _gameLoop.Money, 0.001f,
                "Money should increase by 50 (100 + 50 = 150)");
        }

        [Test]
        public void SpendMoney_WithSufficientFunds_ReturnsTrueAndDeducts()
        {
            bool result = _gameLoop.SpendMoney(60f);

            Assert.IsTrue(result, "SpendMoney(60) should return true when Money is 100");
            Assert.AreEqual(40f, _gameLoop.Money, 0.001f,
                "Money should decrease by 60 after successful spend (100 - 60 = 40)");
        }

        [Test]
        public void SpendMoney_WithInsufficientFunds_ReturnsFalseAndDoesNotDeduct()
        {
            // Spend down to 30 first
            _gameLoop.SpendMoney(70f);
            Assert.AreEqual(30f, _gameLoop.Money, 0.001f,
                "Setup: after SpendMoney(70), Money should be 30");

            // Now try spending 50 with only 30 available
            bool result = _gameLoop.SpendMoney(50f);

            Assert.IsFalse(result, "SpendMoney(50) should return false when Money is 30");
            Assert.AreEqual(30f, _gameLoop.Money, 0.001f,
                "Money should remain unchanged after failed spend attempt");
        }

        [Test]
        public void SpendMoney_ExactBalance_Succeeds()
        {
            bool result = _gameLoop.SpendMoney(100f);

            Assert.IsTrue(result, "SpendMoney(100) should return true when Money is exactly 100");
            Assert.AreEqual(0f, _gameLoop.Money, 0.001f,
                "Money should be 0 after spending exact balance");
        }

        [Test]
        public void SpendMoney_NeverGoesNegative()
        {
            bool result = _gameLoop.SpendMoney(999f);

            Assert.IsFalse(result, "SpendMoney(999) should return false when Money is only 100");
            Assert.AreEqual(100f, _gameLoop.Money, 0.001f,
                "Money should remain at 100 when spend fails");
        }

        [Test]
        public void OnDestroy_ClearsServiceLocatorRegistration()
        {
            // OnDestroy is private — invoke via reflection
            var onDestroyMethod = typeof(GameLoop).GetMethod("OnDestroy",
                BindingFlags.NonPublic | BindingFlags.Instance);

            if (onDestroyMethod != null)
                onDestroyMethod.Invoke(_gameLoop, null);

            LogAssert.Expect(LogType.Error, "Service of type Scritps.IGameLoop is not registered.");

            var retrieved = ServiceLocator.Get<IGameLoop>();
            Assert.IsNull(retrieved,
                "IGameLoop should be null in ServiceLocator after GameLoop.OnDestroy");
        }

        [Test]
        public void SetGameOver_MarksIsGameOver()
        {
            _gameLoop.SetGameOver();

            Assert.IsTrue(_gameLoop.IsGameOver,
                "IsGameOver should be true after SetGameOver()");
        }

        [Test]
        public void AddMoney_AfterGameOver_DoesNothing()
        {
            _gameLoop.SetGameOver();
            _gameLoop.AddMoney(50f);

            Assert.AreEqual(100f, _gameLoop.Money, 0.001f,
                "Money should not change when AddMoney is called after game over");
        }

        [Test]
        public void SpendMoney_AfterGameOver_ReturnsFalse()
        {
            _gameLoop.SetGameOver();
            bool result = _gameLoop.SpendMoney(10f);

            Assert.IsFalse(result, "SpendMoney should return false after game over");
            Assert.AreEqual(100f, _gameLoop.Money, 0.001f,
                "Money should not change when SpendMoney is called after game over");
        }

        // === MoneyChanged Event Tests ===

        [Test]
        public void AddMoney_FiresMoneyChanged()
        {
            float firedValue = 0f;
            bool eventFired = false;
            _gameLoop.MoneyChanged += (val) => { firedValue = val; eventFired = true; };

            _gameLoop.AddMoney(50f);

            Assert.IsTrue(eventFired, "MoneyChanged should fire when AddMoney is called");
            Assert.AreEqual(150f, firedValue, 0.001f,
                "MoneyChanged should fire with new balance (100 + 50 = 150)");
        }

        [Test]
        public void SpendMoney_FiresMoneyChanged()
        {
            float firedValue = 0f;
            bool eventFired = false;
            _gameLoop.MoneyChanged += (val) => { firedValue = val; eventFired = true; };

            _gameLoop.SpendMoney(40f);

            Assert.IsTrue(eventFired, "MoneyChanged should fire when SpendMoney succeeds");
            Assert.AreEqual(60f, firedValue, 0.001f,
                "MoneyChanged should fire with new balance (100 - 40 = 60)");
        }

        [Test]
        public void SpendMoney_WithInsufficientFunds_DoesNotFireMoneyChanged()
        {
            bool eventFired = false;
            _gameLoop.MoneyChanged += (val) => eventFired = true;

            _gameLoop.SpendMoney(999f);

            Assert.IsFalse(eventFired,
                "MoneyChanged should NOT fire when SpendMoney fails due to insufficient funds");
        }

        [Test]
        public void AddMoney_AfterGameOver_DoesNotFireMoneyChanged()
        {
            _gameLoop.SetGameOver();

            bool eventFired = false;
            _gameLoop.MoneyChanged += (val) => eventFired = true;

            _gameLoop.AddMoney(50f);

            Assert.IsFalse(eventFired,
                "MoneyChanged should NOT fire when AddMoney is called after game over");
        }

        // === Wave Progress Tests ===

        [Test]
        public void UpdateWave_SetsCurrentAndTotalWaves()
        {
            _gameLoop.UpdateWave(2, 5);

            Assert.AreEqual(2, _gameLoop.CurrentWave, "CurrentWave should be 2 after UpdateWave(2, 5)");
            Assert.AreEqual(5, _gameLoop.TotalWaves, "TotalWaves should be 5 after UpdateWave(2, 5)");
        }

        [Test]
        public void UpdateWave_FiresWaveChanged()
        {
            int firedCurrent = 0;
            int firedTotal = 0;
            bool eventFired = false;
            _gameLoop.WaveChanged += (c, t) => { firedCurrent = c; firedTotal = t; eventFired = true; };

            _gameLoop.UpdateWave(1, 10);

            Assert.IsTrue(eventFired, "WaveChanged should fire when UpdateWave is called");
            Assert.AreEqual(1, firedCurrent, "WaveChanged should fire with current wave 1");
            Assert.AreEqual(10, firedTotal, "WaveChanged should fire with total waves 10");
        }
    }
}
