using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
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

        [SetUp]
        public void Setup()
        {
            _scriptsAssembly = typeof(PointToTower).Assembly;
            _towerMediatorType = _scriptsAssembly.GetType("Scritps.TowerMediator");
            _pointerEventsType = _scriptsAssembly.GetType("Scritps.PointerInteractionEvents");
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
    }
}
