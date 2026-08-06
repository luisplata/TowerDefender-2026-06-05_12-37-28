using System;
using System.Collections;
using NUnit.Framework;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.DI;
using TowerDefender.Infrastructure.Legacy;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests.PlayMode
{
    /// <summary>
    /// PR S4 PlayMode E2E (spec H9, design D5/D6): the HUD against the REAL
    /// Game.unity runtime — labels driven by the real presenter chain (HudPresenter
    /// subscribed to the real GameLoopUseCase + the real CastilloMediator2D via
    /// Unity2DMapRenderer.Castillo). Asserts the initial values ("Gold: 50",
    /// "Time: 60 s" with the default WinTime, "Health: 10/10"), the money label
    /// rising by +10 after a real kill, and the health label dropping after a
    /// non-lethal castle.TakeDamage(2). Also the runtime structure: hud-root a
    /// child of screen-container (H1/H2 gating by composition), picking-mode
    /// Ignore (H3) and result-overlay still the last root child (U2 preserved).
    /// Deterministic (TowerE2ETests pattern): ClearWorldEnemies stops the real
    /// spawner and removes any walking enemy so the only actors are the ones the
    /// test owns; enemies are created stationary (Configure(null)) and wired
    /// through InjectGameObject so kills reach the real ledger.
    /// </summary>
    public class HudE2ETests
    {
        private const string GameSceneName = "Game";
        private const string MenuSceneName = "MainMenu";
        private const string ScreenContainerName = "screen-container";
        private const string HudRootName = "hud-root";
        private const string OverlayName = "result-overlay";
        private const string MoneyLabelName = "MoneyLabel";
        private const string TimeLabelName = "TimeLabel";
        private const string HealthLabelName = "HealthLabel";
        private const string HiddenClass = "hidden";
        private const float StartMoney = 50f; // GameLoopSettings default (economy hotfix)
        private const float WinTimeSeconds = 60f; // default survival timer — initial label "Time: 60 s"
        private const float KillReward = 10f; // EnemyMediator2D reward (kills +10)
        private const float CastleDamage = 2f; // non-lethal: 10 → 8
        private const float TimeoutSeconds = 20f;

        [UnityTest]
        public IEnumerator InitialLabels_Running_ShowGoldTimeHealth_AndStructureIntact() // H9 initial + H1/H2/H3/U2
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var container = ctx.Scope.Container;
            var gameState = container.Resolve<IGameState>();
            var root = container.Resolve<UIDocument>().rootVisualElement;

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");

            // H1/H2 — hud-root is a CHILD of screen-container: gating by composition
            // (born hidden with the container, revealed on Running — R2).
            var screenContainer = root.Q<VisualElement>(ScreenContainerName);
            var hudRoot = root.Q<VisualElement>(HudRootName);
            Assert.IsNotNull(screenContainer, "screen-container missing in Game.uxml");
            Assert.IsNotNull(hudRoot, "hud-root missing in Game.uxml");
            Assert.AreEqual(screenContainer, hudRoot.parent,
                "H1/H2: hud-root must be a child of screen-container (gated by composition)");
            Assert.IsFalse(screenContainer.ClassListContains(HiddenClass),
                "R2: the container (and with it the HUD) must be visible once Running");

            // H3 — hud-root must not capture pointer events (placement passes through)
            Assert.AreEqual(PickingMode.Ignore, hudRoot.pickingMode,
                "H3: hud-root must be picking-mode Ignore at runtime");

            // U2 — result-overlay stays the topmost element (terminal overlay above the HUD)
            var overlay = root.Q<VisualElement>(OverlayName);
            Assert.IsNotNull(overlay, "result-overlay missing in Game.uxml");
            Assert.Greater(root.IndexOf(overlay), root.IndexOf(screenContainer),
                "U2: overlay must come after screen-container in the tree (paints on top)");
            Assert.AreEqual(root.childCount - 1, root.IndexOf(overlay),
                "U2: overlay must be the last/topmost child of the UIDocument");

            // H9 — initial label values from the REAL runtime chain (presenter refresh,
            // NOT the UXML defaults "Gold: 0"/"Time: 0 s"/"Health: 0/0").
            Assert.AreEqual($"Gold: {StartMoney:F0}", root.Q<Label>(MoneyLabelName).text,
                "H9: money label must show the configured StartMoney (50)");
            Assert.AreEqual($"Time: {WinTimeSeconds:F0} s", root.Q<Label>(TimeLabelName).text,
                "H9: time label must show Ceiling(RemainingTime) = WinTime (60) at start");
            Assert.AreEqual("Health: 10/10", root.Q<Label>(HealthLabelName).text,
                "H9: health label must show castle MaxHealth/MaxHealth (10/10)");
        }

        [UnityTest]
        public IEnumerator Kill_RealEnemy_UpdatesMoneyLabel_ByTen() // H9 kill → +10
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var container = ctx.Scope.Container;
            var gameState = container.Resolve<IGameState>();
            var root = container.Resolve<UIDocument>().rootVisualElement;
            var moneyLabel = root.Q<Label>(MoneyLabelName);

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");
            yield return ClearWorldEnemies(container);

            Assert.AreEqual($"Gold: {StartMoney:F0}", moneyLabel.text,
                "baseline: the label must show the starting balance before the kill");
            Assert.AreEqual(StartMoney, gameState.Money,
                "baseline: the ledger starts funded (50)");

            // A wired stationary enemy (real IGameLoop via InjectGameObject): a lethal
            // hit reports NotifyEnemyKilled(10) to the real loop → MoneyChanged(60) →
            // HudPresenter updates the label. Pre-S3a this whole chain was impossible.
            var enemy = CreateStationaryEnemy(container.Resolve<IObjectResolver>(), new Vector2(1f, 1f));
            enemy.TakeDamage(enemy.CurrentHealth + 1f); // lethal → Died → reward 10

            yield return WaitUntilTrue(() => moneyLabel.text == $"Gold: {StartMoney + KillReward:F0}", TimeoutSeconds);
            Assert.AreEqual($"Gold: {StartMoney + KillReward:F0}", moneyLabel.text,
                "H9: a kill must raise the money label by the 10 reward (50 → 60)");
            Assert.AreEqual(StartMoney + KillReward, gameState.Money,
                "H9: the ledger must hold 60 and the label must reflect it");
        }

        [UnityTest]
        public IEnumerator CastleTakeDamage_UpdatesHealthLabel_ToEightOfTen() // H9 damage
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var container = ctx.Scope.Container;
            var gameState = container.Resolve<IGameState>();
            var root = container.Resolve<UIDocument>().rootVisualElement;
            var healthLabel = root.Q<Label>(HealthLabelName);

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");
            yield return ClearWorldEnemies(container); // no natural castle hits: deterministic health

            Assert.AreEqual("Health: 10/10", healthLabel.text, "baseline: castle starts at full health");
            var castle = Object.FindFirstObjectByType<CastilloMediator2D>();
            Assert.IsNotNull(castle, "the castle must exist after map generation");
            Assert.AreEqual(10f, castle.MaxHealth, "the real castle must have the configured 10 max health");

            castle.TakeDamage(CastleDamage); // non-lethal: 10 → 8, HealthChanged(8) → label

            yield return WaitUntilTrue(() => healthLabel.text == "Health: 8/10", TimeoutSeconds);
            Assert.AreEqual("Health: 8/10", healthLabel.text,
                "H9: castle.TakeDamage(2) must drop the health label to 8/10");
            Assert.AreEqual(8f, castle.CurrentHealth, "the castle itself must hold 8 after the hit");
            Assert.AreEqual(GameState.Running, gameState.CurrentState,
                "a non-lethal hit must keep the loop Running (no terminal interrupt)");
        }

        [TearDown]
        public void TearDown()
        {
            // Clean static state + global speed; return to a neutral scene.
            TestGameLifetimeScope.NavigationOverride = null;
            TestGameLifetimeScope.WinTimeSecondsOverride = null;
            TestGameLifetimeScope.StartMoneyOverride = null;
            Time.timeScale = 1f;
            SceneManager.LoadScene(MenuSceneName);
        }

        // === helpers (GameE2ETests/TowerE2ETests pattern) ===

        private static IEnumerator SetupSceneWithTestScope(TestScopeContext context)
        {
            SceneManager.LoadScene(GameSceneName);
            yield return null;
            yield return null;

            var originalScope = Object.FindFirstObjectByType<GameLifetimeScope>();
            Assert.IsNotNull(originalScope, "GameLifetimeScope missing in Game scene");

            // Static overrides BEFORE AddComponent — they are read during Awake().
            var fake = new FakeSceneNavigation();
            TestGameLifetimeScope.NavigationOverride = fake;
            TestGameLifetimeScope.WinTimeSecondsOverride = WinTimeSeconds;
            // StartMoneyOverride stays null → the default 50 (economy hotfix).
            var testScope = originalScope.gameObject.AddComponent<TestGameLifetimeScope>();
            Object.Destroy(originalScope);

            yield return null; // one frame for VContainer to build the test scope

            context.Scope = testScope;
            context.Fake = fake;
        }

        /// <summary>
        /// Stops the real spawner (R6) and destroys any already-walking enemy so
        /// the test owns the battlefield: no extra kills or castle hits can pollute
        /// the label assertions (determinism).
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
            var enemyGo = new GameObject("HudE2EEnemy");
            enemyGo.transform.position = position;
            var enemy = enemyGo.AddComponent<EnemyMediator2D>();
            resolver.InjectGameObject(enemyGo); // R7 — the real IGameLoop
            enemy.Configure(null); // stationary — the test owns when it dies
            return enemy;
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
