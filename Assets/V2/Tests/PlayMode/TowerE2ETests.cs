using System;
using System.Collections;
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
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests.PlayMode
{
    /// <summary>
    /// Slice 5 PlayMode E2E (spec E2, design D9): the complete tower economy
    /// chain against the REAL Game.unity runtime — a fresh scope starts funded
    /// (StartMoney 50, economy hotfix) → earn (kill → +10) → spend (PlaceAt →
    /// cost 10) → place → tower fires → bullet homes → enemy dies → money
    /// returns. Also: insufficient funds block placement, path cells spend
    /// nothing, and terminal states reject placement (P6). Deterministic: the
    /// test stops the real spawner and clears walking enemies so the only actors
    /// are the ones the test owns; enemies are created stationary (Configure(null))
    /// in tower range; TowerConfigOverride shortens the chain (damage 10 = one
    /// bullet kills the maxHealth-3 enemy). Long winTime (30s) so the chain
    /// completes while the loop is still Running.
    /// </summary>
    public class TowerE2ETests
    {
        private const string GameSceneName = "Game";
        private const string MenuSceneName = "MainMenu";
        private const float TowerCost = 10f;
        private const float StartMoney = 50f; // GameLoopSettings default (economy hotfix)
        private const float TowerRange = 5f;
        private const float WinTimeSeconds = 30f; // ≫ chain time (~2s) — the loop must stay Running
        private const float TimeoutSeconds = 20f;
        private const int GridSize = 64; // FastNoiseMapGenerator config (seed 42)

        [UnityTest]
        public IEnumerator FullChain_EarnSpendPlace_FireKill_ReturnsMoney() // E2 (5.4): the whole journey
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var container = ctx.Scope.Container;
            var gameState = container.Resolve<IGameState>();
            var mapQuery = container.Resolve<IMapQuery>();
            var validator = container.Resolve<PlacementValidator>();
            var service = container.Resolve<TowerPlacementService>();
            var resolver = container.Resolve<IObjectResolver>();

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");
            yield return ClearWorldEnemies(container); // stop spawner + remove any walking enemy

            // 0. START FUNDED — the economy hotfix: a fresh real scope boots with
            // the configured StartMoney (50), so the first tower is affordable
            // (the deadlock fix this E2E protects).
            Assert.AreEqual(StartMoney, gameState.Money,
                "a fresh real scope must start funded with StartMoney (50)");

            // 1. EARN — a lethal hit on a wired enemy reports the reward to the real loop
            var earner = CreateStationaryEnemy(resolver, new Vector2(1f, 1f));
            earner.TakeDamage(earner.CurrentHealth + 1f); // lethal → Died → NotifyEnemyKilled(10)
            yield return WaitUntilTrue(() => gameState.Money >= StartMoney + TowerCost, TimeoutSeconds);
            Assert.AreEqual(StartMoney + TowerCost, gameState.Money,
                "a kill must add the 10 reward on top of the starting balance");

            // 2. SPEND + PLACE — the cost-10 tower on a valid in-range cell drains
            //    Money back to the starting balance
            var target = CreateStationaryEnemy(resolver, new Vector2(20f, 20f)); // in tower range
            var spot = FindTowerSpot(mapQuery, validator, target.transform.position, TowerRange);
            bool placed = service.PlaceAt(spot);
            Assert.IsTrue(placed, "a funded valid placement must succeed (E2)");
            Assert.AreEqual(StartMoney, gameState.Money,
                "placing the cost-10 tower must spend 10 of the starting balance (E2)");
            Assert.IsNotNull(Object.FindFirstObjectByType<TowerMediator2D>(),
                "the placed tower must be in the scene");

            // 3. FULL CHAIN — the tower fires a bullet that homes to the enemy, kills it,
            //    and the reward returns to the ledger (earn → spend → place → fire → kill → money).
            //    Wait on BOTH the money AND the target's destruction: the +10 reward
            //    lands synchronously during the bullet's Update, but the enemy's
            //    Destroy() is deferred to end of frame — asserting on the money alone
            //    would race the destroy flush (target still alive that frame).
            yield return WaitUntilTrue(
                () => gameState.Money >= StartMoney + TowerCost && target == null, TimeoutSeconds);
            Assert.AreEqual(StartMoney + TowerCost, gameState.Money,
                "the tower kill must complete the chain and return the 10 reward");
            Assert.IsTrue(target == null, "the tower's bullet must destroy the in-range enemy");
        }

        [UnityTest]
        public IEnumerator PlaceAt_InsufficientFunds_BlocksPlacement_AndLeavesMoneyIntact() // E2 (5.4)
        {
            var ctx = new TestScopeContext();
            // Pin StartMoney to 0 for THIS test: the default 50 would fund the
            // cost-10 tower, making the insufficient-funds path unreachable. The
            // 0 baseline is exactly what the pre-hotfix game shipped with.
            yield return SetupSceneWithTestScope(ctx, startMoney: 0f);
            var container = ctx.Scope.Container;
            var gameState = container.Resolve<IGameState>();
            var mapQuery = container.Resolve<IMapQuery>();
            var validator = container.Resolve<PlacementValidator>();
            var service = container.Resolve<TowerPlacementService>();

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");
            yield return ClearWorldEnemies(container);

            Assert.AreEqual(0f, gameState.Money, "the StartMoney=0 override must produce a zero balance");
            var spot = FindTowerSpot(mapQuery, validator, new Vector2(20f, 20f), TowerRange);

            bool placed = service.PlaceAt(spot);

            Assert.IsFalse(placed, "E2: with zero funds the cost-10 tower must be rejected");
            Assert.AreEqual(0f, gameState.Money, "E2: Money must stay unchanged on rejection");
            Assert.IsNull(Object.FindFirstObjectByType<TowerMediator2D>(),
                "E2: no tower may be instantiated without funds");
        }

        [UnityTest]
        public IEnumerator PlaceAt_PathCellNoSpend_AndTerminalStateRejects() // E2 + P6 (5.4)
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var container = ctx.Scope.Container;
            var gameState = container.Resolve<IGameState>();
            var mapQuery = container.Resolve<IMapQuery>();
            var validator = container.Resolve<PlacementValidator>();
            var service = container.Resolve<TowerPlacementService>();

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");
            yield return ClearWorldEnemies(container);

            // The starting balance (50) already funds a cost-10 spend — proving
            // that an invalid placement spends nothing of the starting money.
            Assert.AreEqual(StartMoney, gameState.Money,
                "the fresh scope must start funded (StartMoney 50)");

            // E2 — a path cell is rejected AFTER validation, so nothing is spent
            var pathCenter = FindPathCellCenter(mapQuery);
            bool placedOnPath = service.PlaceAt(pathCenter);
            Assert.IsFalse(placedOnPath, "E2: path cells must be rejected by the validator");
            Assert.AreEqual(StartMoney, gameState.Money, "E2: an invalid placement must spend nothing");
            Assert.IsNull(Object.FindFirstObjectByType<TowerMediator2D>(),
                "E2: no tower may be instantiated on a path cell");

            // P6 — a terminal state (Lost) rejects placement even with funds; the
            // state gate short-circuits before validation/spend (overlay precedent U2)
            var castle = Object.FindFirstObjectByType<CastilloMediator2D>();
            Assert.IsNotNull(castle, "the castle must exist after map generation");
            LogAssert.Expect(LogType.Log, "[CastilloMediator2D] Game Over"); // R7 known death log
            castle.TakeDamage(castle.MaxHealth);
            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Lost, TimeoutSeconds);
            Assert.AreEqual(GameState.Lost, gameState.CurrentState, "castle HP 0 must produce Lost");

            var validSpot = FindTowerSpot(mapQuery, validator, new Vector2(20f, 20f), TowerRange);
            bool placedAtTerminal = service.PlaceAt(validSpot);
            Assert.IsFalse(placedAtTerminal, "P6: terminal states must reject placement");
            Assert.AreEqual(StartMoney, gameState.Money, "P6: the state gate must run before any spend");
            Assert.IsNull(Object.FindFirstObjectByType<TowerMediator2D>(),
                "P6: no tower may be placed in a terminal state");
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

        private static IEnumerator SetupSceneWithTestScope(TestScopeContext context, float? startMoney = null)
        {
            SceneManager.LoadScene(GameSceneName);
            yield return null;
            yield return null;

            var originalScope = Object.FindFirstObjectByType<GameLifetimeScope>();
            Assert.IsNotNull(originalScope, "GameLifetimeScope missing in Game scene");

            // Static overrides BEFORE AddComponent — they are read during Awake().
            var towerConfig = ScriptableObject.CreateInstance<TowerConfig>();
            towerConfig.Cost = TowerCost;
            towerConfig.Range = TowerRange;
            towerConfig.Damage = 10f; // one bullet kills the maxHealth-3 enemy (fast deterministic chain)
            towerConfig.FireRate = 1f;
            towerConfig.ProjectileSpeed = 8f;

            var fake = new FakeSceneNavigation();
            TestGameLifetimeScope.NavigationOverride = fake;
            TestGameLifetimeScope.WinTimeSecondsOverride = WinTimeSeconds;
            TestGameLifetimeScope.StartMoneyOverride = startMoney; // null → default 50
            TestGameLifetimeScope.TowerConfigOverride = towerConfig;
            // The production scope's serialized Tower2D prefab: a test scope is
            // AddComponent'd, so its own serialized fields are empty — supply the
            // real prefab via the static override (read BEFORE AddComponent, as
            // the overrides are consumed during Awake → Configure).
            TestGameLifetimeScope.Tower2DPrefabOverride = (GameObject)typeof(GameLifetimeScope)
                .GetField("tower2DPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(originalScope);
            Assert.IsNotNull(TestGameLifetimeScope.Tower2DPrefabOverride,
                "Game.unity must serialize the Tower2D prefab on GameLifetimeScope");
            var testScope = originalScope.gameObject.AddComponent<TestGameLifetimeScope>();
            Object.Destroy(originalScope);

            yield return null; // one frame for VContainer to build the test scope

            context.Scope = testScope;
            context.Fake = fake;
        }

        /// <summary>
        /// Stops the real spawner (R6) and destroys any already-walking enemy so
        /// the test owns the battlefield: no extra kills can pollute the money
        /// assertions (determinism).
        /// </summary>
        private static IEnumerator ClearWorldEnemies(IObjectResolver container)
        {
            var renderer = container.Resolve<Unity2DMapRenderer>();
            yield return WaitUntilTrue(() => renderer.Spawner != null, TimeoutSeconds);
            Assert.IsNotNull(renderer.Spawner, "the renderer must expose the runtime spawner");
            renderer.Spawner.Stop(); // R6 — no further enemies spawn

            foreach (var enemy in Object.FindObjectsByType<EnemyMediator2D>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.Destroy(enemy.gameObject);
            yield return null; // let the destroys flush
        }

        /// <summary>
        /// Wired enemy mediator (real IGameLoop via InjectGameObject so kills reach
        /// Money) at a fixed position, stationary (Configure(null) — no path walking).
        /// </summary>
        private static EnemyMediator2D CreateStationaryEnemy(IObjectResolver resolver, Vector2 position)
        {
            var enemyGo = new GameObject("E2EEnemy");
            enemyGo.transform.position = position;
            var enemy = enemyGo.AddComponent<EnemyMediator2D>(); // RequireComponent adds Rigidbody2D; Awake runs
            enemyGo.AddComponent<CircleCollider2D>().radius = 0.15f; // needed by OverlapCircleAll (T2)
            resolver.InjectGameObject(enemyGo); // R7 — the real IGameLoop
            enemy.Configure(null); // stationary in tower range
            return enemy;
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
            throw new InvalidOperationException("no placeable in-range cell found near the enemy position");
        }

        /// <summary>World center of the first path cell (the generated map always has one).</summary>
        private static Vector2 FindPathCellCenter(IMapQuery map)
        {
            float scale = map.TerrainScale;
            for (var x = 0; x < GridSize; x++)
            for (var y = 0; y < GridSize; y++)
                if (map.IsPathCell(new GridCoord(x, y)))
                    return new Vector2((x + 0.5f) * scale, (y + 0.5f) * scale);
            throw new InvalidOperationException("the generated map has no path cells");
        }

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
