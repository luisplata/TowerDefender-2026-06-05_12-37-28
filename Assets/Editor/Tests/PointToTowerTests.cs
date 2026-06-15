using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor;
using Scritps;
using Object = UnityEngine.Object;

namespace Editor.Tests
{
    public class PointToTowerTests
    {
        private Assembly _scriptsAssembly;
        private Type _towerMediatorType;
        private Type _pointerEventsType;
        private FakeGameLoop _fakeGameLoop;

        [SetUp]
        public void Setup()
        {
            _scriptsAssembly = typeof(PointToTower).Assembly;
            _towerMediatorType = _scriptsAssembly.GetType("Scritps.TowerMediator");
            _pointerEventsType = _scriptsAssembly.GetType("Scritps.PointerInteractionEvents");
            _fakeGameLoop = new FakeGameLoop();
            ServiceLocator.ClearAll();
        }

        [TearDown]
        public void Teardown()
        {
            ServiceLocator.ClearAll();
        }

        private (GameObject pointToTowerGO, GameObject towerPrefab, Component towerMediatorComponent)
            CreatePointToTowerEnvironment(bool assignPrefab)
        {
            var towerPrefab = new GameObject("TestTowerPrefab");
            var towerMediatorComponent = towerPrefab.AddComponent(_towerMediatorType);

            var pointToTowerGO = new GameObject("TestPointToTower");
            pointToTowerGO.AddComponent<BoxCollider>();
            pointToTowerGO.AddComponent(_pointerEventsType);
            var pointToTower = pointToTowerGO.AddComponent<PointToTower>();

            if (assignPrefab)
            {
                var serializedObject = new SerializedObject(pointToTower);
                var towerMediatorProperty = serializedObject.FindProperty("towerMediator");
                towerMediatorProperty.objectReferenceValue = towerMediatorComponent;
                serializedObject.ApplyModifiedProperties();
            }

            // Awake() is not called automatically in Edit Mode tests
            var awakeMethod = typeof(PointToTower).GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            awakeMethod.Invoke(pointToTower, null);

            return (pointToTowerGO, towerPrefab, towerMediatorComponent);
        }

        private static void InvokeNotifyTowerClicked(PointToTower pointToTower)
        {
            var notifyTowerClicked = typeof(PointToTower).GetMethod("NotifyTowerClicked",
                BindingFlags.NonPublic | BindingFlags.Instance);
            notifyTowerClicked.Invoke(pointToTower, null);
        }

        [Test]
        public void NotifyTowerClicked_WithAssignedPrefab_InstantiatesTower()
        {
            _fakeGameLoop.Money = 500f;
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            var (pointToTowerGO, _, _) = CreatePointToTowerEnvironment(assignPrefab: true);
            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();

            int beforeCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;

            InvokeNotifyTowerClicked(pointToTower);

            int afterCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;
            Assert.AreEqual(beforeCount + 1, afterCount,
                "A TowerMediator should be instantiated after clicking a PointToTower with assigned prefab");
        }

        [Test]
        public void NotifyTowerClicked_WithAssignedPrefab_DisablesPointerEvents()
        {
            _fakeGameLoop.Money = 500f;
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            var (pointToTowerGO, _, _) = CreatePointToTowerEnvironment(assignPrefab: true);
            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();
            var ptrEvents = pointToTowerGO.GetComponent(_pointerEventsType) as Behaviour;

            InvokeNotifyTowerClicked(pointToTower);

            Assert.IsNotNull(ptrEvents, "PointerInteractionEvents component should exist");
            Assert.IsFalse(ptrEvents.enabled,
                "PointerInteractionEvents should be disabled after tower placement");
        }

        [Test]
        public void NotifyTowerClicked_WithAssignedPrefab_InstantiatesAtDefaultPosition()
        {
            _fakeGameLoop.Money = 500f;
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            var (pointToTowerGO, towerPrefab, _) = CreatePointToTowerEnvironment(assignPrefab: true);
            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();

            InvokeNotifyTowerClicked(pointToTower);

            var allTowers = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None);
            var instantiated = allTowers
                .Cast<MonoBehaviour>()
                .FirstOrDefault(t => t.gameObject != towerPrefab);

            Assert.IsNotNull(instantiated, "A TowerMediator should have been instantiated");
            Assert.AreEqual(Vector3.zero, instantiated.transform.position,
                "Tower should be instantiated at PointToTower's world position");
            Assert.AreEqual(Quaternion.identity, instantiated.transform.rotation,
                "Tower should be instantiated with Quaternion.identity rotation");
        }

        [Test]
        public void NotifyTowerClicked_WithNullPrefab_DoesNotInstantiate()
        {
            var (pointToTowerGO, _, _) = CreatePointToTowerEnvironment(assignPrefab: false);
            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();
            var ptrEvents = pointToTowerGO.GetComponent(_pointerEventsType) as Behaviour;

            int beforeCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;

            InvokeNotifyTowerClicked(pointToTower);

            int afterCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;
            Assert.AreEqual(beforeCount, afterCount,
                "No TowerMediator should be instantiated when towerMediator is null");
            Assert.IsNotNull(ptrEvents);
            Assert.IsTrue(ptrEvents.enabled,
                "PointerInteractionEvents should remain enabled when no tower was placed");
        }

        [Test]
        public void PointToTower_HasTowerMediatorSerializedField()
        {
            var go = new GameObject("Test");
            var pointToTower = go.AddComponent<PointToTower>();

            var so = new SerializedObject(pointToTower);
            var prop = so.FindProperty("towerMediator");

            Assert.IsNotNull(prop,
                "towerMediator serialized property must exist — field name must be exactly 'towerMediator'");
            Assert.AreEqual(SerializedPropertyType.ObjectReference, prop.propertyType,
                "towerMediator field must be an ObjectReference (MonoBehaviour) type");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void NotifyTowerClicked_WithSufficientMoney_InstantiatesTower()
        {
            // Arrange
            _fakeGameLoop.Money = 200f;
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            var (pointToTowerGO, towerPrefab, towerMediatorComponent) = CreatePointToTowerEnvironment(assignPrefab: true);

            // Set cost to 80 on tower prefab
            var towerSo = new SerializedObject(towerMediatorComponent);
            var costProp = towerSo.FindProperty("cost");
            costProp.floatValue = 80f;
            towerSo.ApplyModifiedProperties();

            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();
            int beforeCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;

            // Act
            InvokeNotifyTowerClicked(pointToTower);

            // Assert
            int afterCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;
            Assert.AreEqual(beforeCount + 1, afterCount,
                "Tower should be instantiated when there is sufficient money (200 >= 80)");
            Assert.AreEqual(120f, _fakeGameLoop.Money, 0.001f,
                "Money should decrease by cost (200 - 80 = 120) after building tower");
        }

        [Test]
        public void NotifyTowerClicked_WithSufficientMoney_DisablesPointerEvents()
        {
            // Arrange
            _fakeGameLoop.Money = 200f;
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            var (pointToTowerGO, _, towerMediatorComponent) = CreatePointToTowerEnvironment(assignPrefab: true);

            var towerSo = new SerializedObject(towerMediatorComponent);
            var costProp = towerSo.FindProperty("cost");
            costProp.floatValue = 80f;
            towerSo.ApplyModifiedProperties();

            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();
            var ptrEvents = pointToTowerGO.GetComponent(_pointerEventsType) as Behaviour;

            // Act
            InvokeNotifyTowerClicked(pointToTower);

            // Assert
            Assert.IsNotNull(ptrEvents);
            Assert.IsFalse(ptrEvents.enabled,
                "PointerInteractionEvents should be disabled after tower is placed with sufficient money");
        }

        [Test]
        public void NotifyTowerClicked_WithInsufficientMoney_DoesNotInstantiate()
        {
            // Arrange
            _fakeGameLoop.Money = 50f;
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            var (pointToTowerGO, towerPrefab, towerMediatorComponent) = CreatePointToTowerEnvironment(assignPrefab: true);

            // Set cost to 100 — more than available money (50)
            var towerSo = new SerializedObject(towerMediatorComponent);
            var costProp = towerSo.FindProperty("cost");
            costProp.floatValue = 100f;
            towerSo.ApplyModifiedProperties();

            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();
            int beforeCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;

            // Act
            InvokeNotifyTowerClicked(pointToTower);

            // Assert
            int afterCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;
            Assert.AreEqual(beforeCount, afterCount,
                "Tower should NOT be instantiated when money (50) is less than cost (100)");
            Assert.AreEqual(50f, _fakeGameLoop.Money, 0.001f,
                "Money should remain unchanged when build fails due to insufficient funds");
        }

        [Test]
        public void NotifyTowerClicked_WithInsufficientMoney_KeepsPointerEnabled()
        {
            // Arrange
            _fakeGameLoop.Money = 50f;
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            var (pointToTowerGO, _, towerMediatorComponent) = CreatePointToTowerEnvironment(assignPrefab: true);

            var towerSo = new SerializedObject(towerMediatorComponent);
            var costProp = towerSo.FindProperty("cost");
            costProp.floatValue = 100f;
            towerSo.ApplyModifiedProperties();

            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();
            var ptrEvents = pointToTowerGO.GetComponent(_pointerEventsType) as Behaviour;

            // Act
            InvokeNotifyTowerClicked(pointToTower);

            // Assert
            Assert.IsNotNull(ptrEvents);
            Assert.IsTrue(ptrEvents.enabled,
                "PointerInteractionEvents should remain enabled when build fails due to insufficient money");
        }

        [Test]
        public void NotifyTowerClicked_WithNoGameLoopRegistered_DoesNotInstantiate()
        {
            // Arrange — NOT registering any IGameLoop
            var (pointToTowerGO, _, towerMediatorComponent) = CreatePointToTowerEnvironment(assignPrefab: true);

            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();
            int beforeCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;

            // Act
            LogAssert.Expect(LogType.Error, "Service of type Scritps.IGameLoop is not registered.");
            InvokeNotifyTowerClicked(pointToTower);

            // Assert
            int afterCount = Object.FindObjectsByType(_towerMediatorType, FindObjectsSortMode.None).Length;
            Assert.AreEqual(beforeCount, afterCount,
                "Tower should NOT be instantiated when no IGameLoop is registered");
        }

        [Test]
        public void NotifyTowerClicked_WithNoGameLoopRegistered_KeepsPointerEnabled()
        {
            // Arrange — NOT registering any IGameLoop
            var (pointToTowerGO, _, towerMediatorComponent) = CreatePointToTowerEnvironment(assignPrefab: true);

            var pointToTower = pointToTowerGO.GetComponent<PointToTower>();
            var ptrEvents = pointToTowerGO.GetComponent(_pointerEventsType) as Behaviour;

            // Act
            LogAssert.Expect(LogType.Error, "Service of type Scritps.IGameLoop is not registered.");
            InvokeNotifyTowerClicked(pointToTower);

            // Assert
            Assert.IsNotNull(ptrEvents);
            Assert.IsTrue(ptrEvents.enabled,
                "PointerInteractionEvents should remain enabled when no IGameLoop is registered");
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
