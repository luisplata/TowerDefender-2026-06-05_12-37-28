using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Scritps;
using Object = UnityEngine.Object;

namespace Editor.Tests
{
    /// <summary>
    /// EditMode tests for SpawnEnemies2D (2D counterpart of legacy SpawnEnemies).
    /// The spawn loop is a coroutine driven by Start() (play-mode timing); these tests
    /// exercise the deterministic core: SetFirstPathPoint + SpawnEnemy instantiate and
    /// configure the enemy so it follows the wired path chain.
    /// </summary>
    public class SpawnEnemies2DTests
    {
        private GameObject _spawnerGO;
        private SpawnEnemies2D _spawner;
        private GameObject _enemyPrefabGO;
        private EnemyMediator2D _enemyPrefab;
        private MethodInfo _spawnEnemyMethod;
        private MethodInfo _fixedUpdateMethod;
        private readonly List<GameObject> _pathNodes = new List<GameObject>();
        private readonly List<GameObject> _spawnedInstances = new List<GameObject>();

        [SetUp]
        public void Setup()
        {
            ServiceLocator.ClearAll();

            _spawnerGO = new GameObject("Spawn2DTest");
            _spawnerGO.transform.position = Vector3.zero;
            _spawner = _spawnerGO.AddComponent<SpawnEnemies2D>();

            // Stand-in "prefab" (a regular scene GameObject, like the legacy renderer tests).
            _enemyPrefabGO = new GameObject("Enemy2DPrefabStandIn");
            _enemyPrefabGO.transform.position = new Vector3(100f, 100f, 100f); // far away
            var rigidbody = _enemyPrefabGO.AddComponent<Rigidbody2D>();
            rigidbody.bodyType = RigidbodyType2D.Kinematic;
            _enemyPrefab = _enemyPrefabGO.AddComponent<EnemyMediator2D>();

            _spawnEnemyMethod = typeof(SpawnEnemies2D).GetMethod("SpawnEnemy",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _fixedUpdateMethod = typeof(EnemyMediator2D).GetMethod("FixedUpdate",
                BindingFlags.NonPublic | BindingFlags.Instance);
        }

        [TearDown]
        public void Teardown()
        {
            ServiceLocator.ClearAll();
            foreach (var node in _pathNodes)
                if (node != null)
                    Object.DestroyImmediate(node);
            _pathNodes.Clear();
            foreach (var instance in _spawnedInstances)
                if (instance != null)
                    Object.DestroyImmediate(instance);
            _spawnedInstances.Clear();
            if (_enemyPrefabGO != null)
                Object.DestroyImmediate(_enemyPrefabGO);
            if (_spawnerGO != null)
                Object.DestroyImmediate(_spawnerGO);
        }

        private void SetSerializedRefs(PointToPath path)
        {
            var so = new SerializedObject(_spawner);
            so.FindProperty("pointToPath").objectReferenceValue = path;
            so.FindProperty("enemyPrefab").objectReferenceValue = _enemyPrefab;
            so.ApplyModifiedProperties();
        }

        private void InvokeSpawnEnemy() => _spawnEnemyMethod.Invoke(_spawner, null);

        private void InvokeEnemyFixedUpdate(EnemyMediator2D enemy)
            => _fixedUpdateMethod.Invoke(enemy, null);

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

        private EnemyMediator2D GetSpawnedInstance()
        {
            var before = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None);
            InvokeSpawnEnemy();
            var after = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None);

            Assert.That(after.Length, Is.EqualTo(before.Length + 1),
                "SpawnEnemy should instantiate exactly one new EnemyMediator2D");

            var instance = after.First(e => !before.Contains(e));
            _spawnedInstances.Add(instance.gameObject);
            return instance;
        }

        [Test]
        public void SetFirstPathPoint_SpawnEnemy_ConfiguresEnemyWithThatPoint()
        {
            var chain = CreateChain(new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f));
            SetSerializedRefs(chain);
            _spawner.SetFirstPathPoint(chain);

            var instance = GetSpawnedInstance();

            // Behavioral proof of Configure(): the spawned enemy moves toward the path point.
            InvokeEnemyFixedUpdate(instance);
            float step = 2f * Time.fixedDeltaTime; // default moveSpeed = 2
            Assert.AreEqual(step, instance.transform.position.x, 0.001f,
                $"Spawned enemy should move {step} units toward the configured path point (X=5)");
        }

        [Test]
        public void SetFirstPathPoint_OverridesPreviousPoint()
        {
            var first = CreateChain(new Vector3(5f, 0f, 0f), new Vector3(5f, 10f, 0f)); // X axis
            var second = CreateChain(new Vector3(5f, 10f, 0f), new Vector3(5f, 20f, 0f)); // Y axis
            SetSerializedRefs(first);
            _spawner.SetFirstPathPoint(first);

            _spawner.SetFirstPathPoint(second); // replaces the earlier point

            var instance = GetSpawnedInstance();

            // The new point is (5,10): movement is DIAGONAL, not pure-Y. If the enemy
            // were still following the old point (5,0) it would move along +X only.
            InvokeEnemyFixedUpdate(instance);
            float step = 2f * Time.fixedDeltaTime; // default moveSpeed = 2
            var expectedDir = new Vector2(5f, 10f).normalized;
            Assert.AreEqual(expectedDir.x * step, instance.transform.position.x, 0.001f,
                "Enemy should move diagonally toward the NEW point (X component)");
            Assert.AreEqual(expectedDir.y * step, instance.transform.position.y, 0.001f,
                "Enemy should move diagonally toward the NEW point (Y component) — proving the old +X point was overridden");
        }

        [Test]
        public void SpawnEnemy_InstantiatesAtSpawnerPosition()
        {
            var chain = CreateChain(new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f));
            SetSerializedRefs(chain);

            var instance = GetSpawnedInstance();

            Assert.AreEqual(_spawnerGO.transform.position, instance.transform.position,
                "Spawned enemy should be instantiated at the spawner's position, not the prefab's");
        }

        [Test]
        public void SpawnEnemy_WithNullPrefab_DoesNothing()
        {
            var chain = CreateChain(new Vector3(5f, 0f, 0f), new Vector3(10f, 0f, 0f));
            var so = new SerializedObject(_spawner);
            so.FindProperty("pointToPath").objectReferenceValue = chain;
            // enemyPrefab left null
            so.ApplyModifiedProperties();

            var before = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None);
            InvokeSpawnEnemy();
            var after = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None);

            Assert.AreEqual(before.Length, after.Length,
                "SpawnEnemy should be a no-op when enemyPrefab is null");
        }

        [Test]
        public void SpawnEnemy_WithNullPathPoint_DoesNothing()
        {
            var so = new SerializedObject(_spawner);
            so.FindProperty("enemyPrefab").objectReferenceValue = _enemyPrefab;
            // pointToPath left null
            so.ApplyModifiedProperties();

            var before = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None);
            InvokeSpawnEnemy();
            var after = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None);

            Assert.AreEqual(before.Length, after.Length,
                "SpawnEnemy should be a no-op when pointToPath is null");
        }
    }
}
