using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.Config;
using TowerDefender.Infrastructure.DI;
using TowerDefender.Infrastructure.Legacy;
using TowerDefender.Infrastructure.Tower2D;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests.PlayMode
{
    /// <summary>
    /// Spawn-injection hotfix E2E (root cause verified by playtest): 
    /// SpawnEnemies2D.SpawnEnemy() never called VContainer injection, so every
    /// real-spawned EnemyMediator2D had _gameLoop == null and NotifyEnemyKilled
    /// was a silent no-op — tower kills never reached the money ledger. These
    /// tests exercise the REAL spawn path (real Enemy2D prefab through the real
    /// scene spawner) and prove the chain lands: spawned enemy injected → tower
    /// bullet kill → Money increases. The existing TowerE2ETests built enemies
    /// with AddComponent + manual InjectGameObject, masking this gap. The second
    /// test guards the null-resolver branch (approval): a spawner without a
    /// resolver must not crash, must spawn, and must leave the enemy un-injected
    /// (no reward on kill).
    /// </summary>
    public class SpawnInjectionE2ETests
    {
        private const string GameSceneName = "Game";
        private const string MenuSceneName = "MainMenu";
        private const float TowerCost = 10f;
        private const float StartMoney = 50f; // GameLoopSettings default (economy hotfix)
        private const float TowerRange = 10f; // chokepoint: covers the spawn point broadly
        private const float WinTimeSeconds = 30f; // ≫ chain time — the loop must stay Running
        private const float TimeoutSeconds = 20f;
        private const int GridSize = 64; // FastNoiseMapGenerator config (seed 42)

        [UnityTest]
        public IEnumerator RealSpawner_SpawnsInjectedEnemy_TowerKillAddsMoney() // hotfix E2E (both mission checks)
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var container = ctx.Scope.Container;
            var gameState = container.Resolve<IGameState>();
            var mapQuery = container.Resolve<IMapQuery>();
            var validator = container.Resolve<PlacementValidator>();
            var service = container.Resolve<TowerPlacementService>();
            var renderer = container.Resolve<Unity2DMapRenderer>();

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");
            yield return WaitUntilTrue(() => renderer.Spawner != null, TimeoutSeconds);
            Assert.IsNotNull(renderer.Spawner, "the renderer must expose the runtime spawner");

            // Faster deterministic natural spawns (the coroutine reads this each iteration).
            SetField(renderer.Spawner, "timeStepToSpawn", 0.5f);

            // Remove any enemy that spawned during setup so the battlefield is clean.
            foreach (var enemy in Object.FindObjectsByType<EnemyMediator2D>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.Destroy(enemy.gameObject);
            yield return null; // flush destroys

            // 1. ROOT-CAUSE SEAM — a REAL-spawned enemy (real prefab through the real
            //    SpawnEnemies2D.SpawnEnemy) must carry an injected IGameLoop. Pre-fix
            //    this field is null (the bug) — the RED this hotfix turns green.
            EnemyMediator2D spawned = null;
            yield return WaitUntilTrue(() => (spawned = GetAnyEnemy()) != null, TimeoutSeconds);
            Assert.IsNotNull(spawned, "the real spawner must spawn enemies through SpawnEnemy()");
            Assert.IsNotNull(GetField<object>(spawned, "_gameLoop"),
                "a real-spawned enemy must have IGameLoop injected (spawn-injection hotfix)");

            // 2. CHOKEPOINT TOWER — place at a non-path cell near the spawn point so
            //    every streamed enemy is killed by a BULLET (real tower → bullet → kill).
            var spot = FindTowerSpot(mapQuery, validator, renderer.Spawner.transform.position, TowerRange);
            bool placed = service.PlaceAt(spot);
            Assert.IsTrue(placed, "a funded valid placement must succeed (E2)");
            Assert.AreEqual(StartMoney - TowerCost, gameState.Money,
                "placing the cost-10 tower must spend 10 of the starting balance (E2)");
            Assert.IsNotNull(Object.FindFirstObjectByType<TowerMediator2D>(),
                "the placed tower must be in the scene");

            // 3. END-TO-END — real spawner → enemy dies by bullet → reward reaches the
            //    ledger. Two kills prove the chain (40 → 50 → 60); pre-fix the money
            //    stays at 40 forever (silent no-op) and this assert fails.
            yield return WaitUntilTrue(
                () => gameState.Money >= StartMoney + TowerCost, TimeoutSeconds);
            Assert.IsTrue(gameState.Money >= StartMoney + TowerCost,
                "kills of real-spawned enemies must reach the money ledger (≥2 × 10)");
            Assert.AreEqual(GameState.Running, gameState.CurrentState,
                "the chain must complete while the loop is still Running");
        }

        [UnityTest]
        public IEnumerator Spawner_WithoutResolver_DoesNotCrash_AndEnemyStaysUninjected() // null-guard approval (triangulation)
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var container = ctx.Scope.Container;
            var gameState = container.Resolve<IGameState>();
            var renderer = container.Resolve<Unity2DMapRenderer>();

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            yield return WaitUntilTrue(() => renderer.Spawner != null, TimeoutSeconds);
            renderer.Spawner.Stop(); // isolate: no natural enemies during this test

            foreach (var enemy in Object.FindObjectsByType<EnemyMediator2D>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.Destroy(enemy.gameObject);
            yield return null; // flush destroys

            // A raw spawner with NO resolver (bypasses the renderer's InjectGameObject)
            // but with the REAL prefab + the real first path point: the null-guard must
            // not crash and must leave the enemy un-injected (no reward on kill).
            var rawPos = new Vector2(5f, 5f);
            var rawGo = new GameObject("RawSpawner");
            rawGo.transform.position = rawPos;
            var rawSpawner = rawGo.AddComponent<SpawnEnemies2D>();
            SetField(rawSpawner, "enemyPrefab", GetField<EnemyMediator2D>(renderer.Spawner, "enemyPrefab"));
            rawSpawner.SetFirstPathPoint(GetField<PathNode2D>(renderer.Spawner, "pointToPath"));

            InvokeSpawnEnemy(rawSpawner); // same real SpawnEnemy() code path
            rawSpawner.Stop(); // its own coroutine starts next frame — blocked by Stop()

            var enemies = Object.FindObjectsByType<EnemyMediator2D>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, enemies.Length, "the raw spawner must spawn exactly one enemy");
            var rawEnemy = enemies[0];
            Assert.Less(Vector2.Distance(rawEnemy.transform.position, rawPos), 0.5f,
                "the raw spawner must spawn at its own position");
            Assert.IsNull(GetField<object>(rawEnemy, "_gameLoop"),
                "a spawner without a resolver must leave the enemy un-injected (null-guard)");

            // Behavioral guard: killing the un-injected enemy must NOT touch the ledger.
            Assert.AreEqual(StartMoney, gameState.Money, "baseline: no reward before the kill");
            rawEnemy.TakeDamage(rawEnemy.CurrentHealth + 1f); // lethal → Died → no-op NotifyEnemyKilled
            yield return null; // flush the deferred Destroy
            Assert.AreEqual(StartMoney, gameState.Money,
                "an un-injected enemy must not add money (NotifyEnemyKilled no-op)");

            Object.Destroy(rawGo);
        }

        [TearDown]
        public void TearDown()
        {
            // Clean static state + global speed; return to a neutral scene.
            TestGameLifetimeScope.NavigationOverride = null;
            TestGameLifetimeScope.WinTimeSecondsOverride = null;
            TestGameLifetimeScope.StartMoneyOverride = null;
            TestGameLifetimeScope.TowerConfigOverride = null;
            TestGameLifetimeScope.Tower2DPrefabOverride = null;
            Time.timeScale = 1f;
            SceneManager.LoadScene(MenuSceneName);
        }

        // === helpers ===

        private static IEnumerator SetupSceneWithTestScope(TestScopeContext context)
        {
            SceneManager.LoadScene(GameSceneName);
            yield return null;
            yield return null;

            var originalScope = Object.FindFirstObjectByType<GameLifetimeScope>();
            Assert.IsNotNull(originalScope, "GameLifetimeScope missing in Game scene");

            // Static overrides BEFORE AddComponent — they are read during Awake().
            var towerConfig = ScriptableObject.CreateInstance<TowerConfig>();
            towerConfig.Cost = TowerCost;
            towerConfig.Range = TowerRange;  // chokepoint coverage around the spawn point
            towerConfig.Damage = 10f;        // one bullet kills the maxHealth-3 enemy
            towerConfig.FireRate = 5f;       // 0.2s cooldown — catches the 0.5s enemy stream
            towerConfig.ProjectileSpeed = 12f;

            var fake = new FakeSceneNavigation();
            TestGameLifetimeScope.NavigationOverride = fake;
            TestGameLifetimeScope.WinTimeSecondsOverride = WinTimeSeconds;
            TestGameLifetimeScope.StartMoneyOverride = StartMoney;
            TestGameLifetimeScope.TowerConfigOverride = towerConfig;
            TestGameLifetimeScope.Tower2DPrefabOverride = (GameObject)typeof(GameLifetimeScope)
                .GetField("tower2DPrefab", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(originalScope);
            Assert.IsNotNull(TestGameLifetimeScope.Tower2DPrefabOverride,
                "Game.unity must serialize the Tower2D prefab on GameLifetimeScope");
            var testScope = originalScope.gameObject.AddComponent<TestGameLifetimeScope>();
            Object.Destroy(originalScope);

            yield return null; // one frame for VContainer to build the test scope

            context.Scope = testScope;
            context.Fake = fake;
        }

        /// <summary>First non-path in-bounds cell whose snapped center is safely inside the tower range.</summary>
        private static Vector2 FindTowerSpot(IMapQuery map, PlacementValidator validator, Vector2 enemyPos, float range)
        {
            float scale = map.TerrainScale;
            for (var x = 0; x < GridSize; x++)
            for (var y = 0; y < GridSize; y++)
            {
                var center = new Vector2((x + 0.5f) * scale, (y + 0.5f) * scale);
                if (!validator.CanPlace(center.x, center.y)) continue;
                if (Vector2.Distance(center, enemyPos) > range * 0.9f) continue;
                return center;
            }
            throw new InvalidOperationException("no placeable in-range cell found near the spawn point");
        }

        private static EnemyMediator2D GetAnyEnemy()
        {
            var all = Object.FindObjectsByType<EnemyMediator2D>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            return all.Length > 0 ? all[0] : null;
        }

        // Documented test seams: the mission requires asserting the private
        // _gameLoop field (root cause) and triggering the private SpawnEnemy()
        // deterministically (the coroutine is timing-based).
        private static T GetField<T>(object target, string fieldName) =>
            (T)target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);

        private static void SetField(object target, string fieldName, object value) =>
            target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private static void InvokeSpawnEnemy(SpawnEnemies2D spawner) =>
            typeof(SpawnEnemies2D).GetMethod("SpawnEnemy", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(spawner, null);

        private static IEnumerator WaitUntilTrue(Func<bool> condition, float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        }

        private sealed class TestScopeContext
        {
            public TestGameLifetimeScope Scope;
            public FakeSceneNavigation Fake;
        }
    }
}
