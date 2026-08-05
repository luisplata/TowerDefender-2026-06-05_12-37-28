using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Legacy;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests
{
    /// <summary>
    /// PR 1c 3.1 — Mediator migration tests (R6/R7). The migrated 2D mediators
    /// (CastilloMediator2D / EnemyMediator2D / SpawnEnemies2D, now in the V2
    /// Infrastructure asmdef) must reach the loop through IGameLoop — never via
    /// ServiceLocator — and SpawnEnemies2D.Stop() must be idempotent (R6).
    /// [Inject] is driven manually via the public Inject() method (D3: safe,
    /// the loop is only touched in death/spawn events, not Awake).
    /// </summary>
    public class Mediator2DMigrationTests
    {
        private const string LegacyFolder = "V2/TowerDefender.Infrastructure/Legacy";
        private readonly List<GameObject> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created)
                if (go != null)
                    Object.DestroyImmediate(go);
            _created.Clear();
            DestroyAllTestMediators();
        }

        /// <summary>
        /// EditMode tests share the editor scene. Production Instantiate() calls
        /// inside the spawner create untracked clones — destroy every mediator
        /// instance to keep the scene clean between tests (Game.unity only
        /// instantiates entities at runtime, so none of these exist in EditMode
        /// outside tests).
        /// </summary>
        private static void DestroyAllTestMediators()
        {
            DestroyAll<EnemyMediator2D>();
            DestroyAll<CastilloMediator2D>();
            DestroyAll<SpawnEnemies2D>();
            DestroyAll<PathNode2D>();
        }

        private static void DestroyAll<T>() where T : Component
        {
            var all = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var instance in all)
                if (instance != null)
                    Object.DestroyImmediate(instance.gameObject);
        }

        // === R7: castle death reaches the loop ===

        [Test]
        public void Castle_LethalDamage_NotifiesLoop()
        {
            var go = NewGo("Castillo2DTest");
            var castillo = go.AddComponent<CastilloMediator2D>();
            var fakeLoop = new FakeGameLoop();
            castillo.Inject(fakeLoop);
            InvokeAwake(castillo); // health = maxHealth (10)

            castillo.TakeDamage(10f);

            Assert.That(fakeLoop.CastleDestroyedCount, Is.EqualTo(1),
                "CastilloMediator2D death must call IGameLoop.NotifyCastleDestroyed (R7/R4)");
            Assert.That(fakeLoop.LastReward, Is.Null,
                "Castle death must NOT be reported as an enemy kill");
        }

        [Test]
        public void Castle_NonLethalDamage_DoesNotNotifyLoop()
        {
            var go = NewGo("Castillo2DTest");
            var castillo = go.AddComponent<CastilloMediator2D>();
            var fakeLoop = new FakeGameLoop();
            castillo.Inject(fakeLoop);
            InvokeAwake(castillo);

            castillo.TakeDamage(3f); // 10 → 7, not dead

            Assert.That(fakeLoop.CastleDestroyedCount, Is.Zero,
                "Non-lethal castle damage must not trigger NotifyCastleDestroyed");
            Assert.That(castillo.CurrentHealth, Is.EqualTo(7f).Within(0.001f));
        }

        [Test]
        public void Castle_HealthIsExposed_AfterAwake()
        {
            var go = NewGo("Castillo2DTest");
            var castillo = go.AddComponent<CastilloMediator2D>();
            InvokeAwake(castillo);

            Assert.That(castillo.CurrentHealth, Is.EqualTo(castillo.MaxHealth),
                "Awake must initialize current health to max health");
        }

        // === R7: enemy death reaches the loop with reward ===

        [Test]
        public void Enemy_LethalDamage_NotifiesLoopWithReward()
        {
            var (go, enemy) = CreateEnemy();
            var fakeLoop = new FakeGameLoop();
            enemy.Inject(fakeLoop);

            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            enemy.TakeDamage(3f); // maxHealth = 3 → lethal

            Assert.That(fakeLoop.NotifyEnemyKilledCalls, Is.EqualTo(1),
                "Enemy death must call IGameLoop.NotifyEnemyKilled (R7)");
            Assert.That(fakeLoop.LastReward, Is.EqualTo(10f),
                "NotifyEnemyKilled must carry the serialized reward (default 10)");
        }

        [Test]
        public void Enemy_CustomReward_IsPassedToLoop()
        {
            var (go, enemy) = CreateEnemy();
            var fakeLoop = new FakeGameLoop();
            enemy.Inject(fakeLoop);
            SetSerializedField(enemy, "reward", 25f);

            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            enemy.TakeDamage(3f);

            Assert.That(fakeLoop.LastReward, Is.EqualTo(25f),
                "NotifyEnemyKilled must carry the custom serialized reward (25)");
        }

        [Test]
        public void Enemy_NonLethalDamage_DoesNotNotifyLoop()
        {
            var (go, enemy) = CreateEnemy();
            var fakeLoop = new FakeGameLoop();
            enemy.Inject(fakeLoop);

            enemy.TakeDamage(1f); // 3 → 2, not lethal

            Assert.That(fakeLoop.NotifyEnemyKilledCalls, Is.Zero,
                "Non-lethal enemy damage must not call NotifyEnemyKilled");
        }

        [Test]
        public void Enemy_Death_FiresDiedEvent()
        {
            var (go, enemy) = CreateEnemy();
            var fakeLoop = new FakeGameLoop();
            enemy.Inject(fakeLoop);
            bool died = false;
            enemy.Died += _ => died = true;

            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            enemy.TakeDamage(3f);

            Assert.That(died, Is.True, "Died event must fire on lethal damage");
        }

        // === R6: SpawnEnemies2D.Stop() idempotent ===

        [Test]
        public void Spawner_AfterStop_DoesNotSpawnNewEnemies()
        {
            var spawner = CreateWiredSpawner();
            spawner.Stop();

            int before = CountEnemies();
            InvokeSpawnEnemy(spawner);
            int after = CountEnemies();

            Assert.That(after, Is.EqualTo(before),
                "After Stop(), SpawnEnemy must not instantiate any new enemy (R6)");
        }

        [Test]
        public void Spawner_WithoutStop_SpawnsEnemy() // triangulation: proves the wiring works
        {
            var spawner = CreateWiredSpawner();

            int before = CountEnemies();
            InvokeSpawnEnemy(spawner);
            int after = CountEnemies();

            Assert.That(after, Is.EqualTo(before + 1),
                "Without Stop(), SpawnEnemy must instantiate exactly one new enemy");
        }

        [Test]
        public void Spawner_Stop_IsIdempotent()
        {
            var spawner = CreateWiredSpawner();

            spawner.Stop();
            spawner.Stop(); // second call must be a no-op, not throw

            int before = CountEnemies();
            InvokeSpawnEnemy(spawner);
            int after = CountEnemies();

            Assert.That(after, Is.EqualTo(before),
                "Repeated Stop() must stay idempotent — no enemy may spawn");
        }

        private static int CountEnemies() =>
            Object.FindObjectsByType<EnemyMediator2D>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

        // === grep guards: migrated mediators must not reference legacy singletons ===

        [Test]
        public void MigratedMediators_DoNotReferenceServiceLocator()
        {
            foreach (var file in MediatorFiles)
            {
                var source = File.ReadAllText(file);
                Assert.That(source, Does.Not.Contain("ServiceLocator"),
                    $"{Path.GetFileName(file)} must not reference ServiceLocator (R7)");
            }
        }

        [Test]
        public void MigratedMediators_DoNotMutateTimeScale()
        {
            foreach (var file in MediatorFiles)
            {
                var source = File.ReadAllText(file);
                Assert.That(source, Does.Not.Contain("Time.timeScale"),
                    $"{Path.GetFileName(file)} must not mutate Time.timeScale (R5 — the loop is the single authority)");
            }
        }

        private static string[] MediatorFiles => new[]
        {
            Path.Combine(UnityEngine.Application.dataPath, LegacyFolder, "CastilloMediator2D.cs"),
            Path.Combine(UnityEngine.Application.dataPath, LegacyFolder, "EnemyMediator2D.cs"),
            Path.Combine(UnityEngine.Application.dataPath, LegacyFolder, "SpawnEnemies2D.cs"),
        };

        // === helpers ===

        private GameObject NewGo(string name)
        {
            var go = new GameObject(name);
            _created.Add(go);
            return go;
        }

        private (GameObject go, EnemyMediator2D enemy) CreateEnemy()
        {
            var go = NewGo("TestEnemy2D");
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var enemy = go.AddComponent<EnemyMediator2D>();
            InvokeAwake(enemy); // _currentHealth = maxHealth (3)
            return (go, enemy);
        }

        private SpawnEnemies2D CreateWiredSpawner()
        {
            var spawnerGo = NewGo("Spawn2DTest");
            var spawner = spawnerGo.AddComponent<SpawnEnemies2D>();

            var enemyPrefabGo = NewGo("Enemy2DPrefabStandIn");
            enemyPrefabGo.transform.position = new Vector3(100f, 100f, 100f);
            var rb = enemyPrefabGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var enemyPrefab = enemyPrefabGo.AddComponent<EnemyMediator2D>();

            var pathGo = NewGo("PathNode");
            var pathNode = pathGo.AddComponent<PathNode2D>();

            SetSerializedField(spawner, "enemyPrefab", enemyPrefab);
            SetSerializedField(spawner, "pointToPath", pathNode);
            return spawner;
        }

        private static void InvokeAwake(object instance)
        {
            instance.GetType().GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(instance, null);
        }

        private static void SetSerializedField(object instance, string fieldName, object value)
        {
            var field = instance.GetType().GetField(fieldName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(field, Is.Not.Null, $"Serialized field '{fieldName}' must exist");
            field.SetValue(instance, value);
        }

        private static void InvokeSpawnEnemy(SpawnEnemies2D spawner)
        {
            var method = typeof(SpawnEnemies2D).GetMethod("SpawnEnemy",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(method, Is.Not.Null, "SpawnEnemy must exist");
            method.Invoke(spawner, null);
        }

        private sealed class FakeGameLoop : IGameLoop
        {
            public int CastleDestroyedCount { get; private set; }
            public int NotifyEnemyKilledCalls { get; private set; }
            public float? LastReward { get; private set; }

            public void NotifyConfigurationComplete() { }
            public void NotifyCastleDestroyed() => CastleDestroyedCount++;
            public void NotifyEnemyKilled(float reward)
            {
                NotifyEnemyKilledCalls++;
                LastReward = reward;
            }
            public void ExitToMenu() { }
        }
    }
}
