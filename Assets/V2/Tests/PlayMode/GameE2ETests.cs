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
using Object = UnityEngine.Object;

namespace TowerDefender.Tests.PlayMode
{
    /// <summary>
    /// End-to-end tests for the Game scene (PR 2, 4.5/4.6). Loads the REAL
    /// Game.unity, swaps the production scope for TestGameLifetimeScope (fake
    /// navigation + short winTime) and asserts the full runtime chain:
    /// R2 UI reveal, U1 WIN/LOSE overlay, U2 topmost stacking, U3 pause +
    /// MenuButton → menu + timeScale restore, R6 real spawner stop, R7 clean console.
    /// </summary>
    public class GameE2ETests
    {
        private const string GameSceneName = "Game";
        private const string MenuSceneName = "MainMenu";
        private const string ScreenContainerName = "screen-container";
        private const string OverlayName = "result-overlay";
        private const string ResultLabelName = "ResultLabel";
        private const string MenuButtonName = "MenuButton";
        private const string HiddenClass = "hidden";
        private const string VictoryClass = "victory";
        private const string DefeatClass = "defeat";
        private const float WinTimeSeconds = 3f;
        private const float TimeoutSeconds = 15f;

        [UnityTest]
        public IEnumerator WinJourney_RunningRevealsUI_ThenWinOverlay_PausesAndStopsSpawner() // R2+U1+U2+U3+R6
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var gameState = ctx.Scope.Container.Resolve<IGameState>();
            var root = ctx.Scope.Container.Resolve<UIDocument>().rootVisualElement;
            var screenContainer = root.Q<VisualElement>(ScreenContainerName);
            var overlay = root.Q<VisualElement>(OverlayName);
            Assert.IsNotNull(screenContainer, "screen-container missing in Game.uxml");
            Assert.IsNotNull(overlay, "result-overlay missing in Game.uxml");

            // R2 — after the test scope builds (bootstrapper → Running) the UI is revealed
            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");
            Assert.IsFalse(screenContainer.ClassListContains(HiddenClass),
                "R2: UI must be visible once the loop is Running");

            // R3 — parametric survival timer (3s) expires → Won at runtime
            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Won, TimeoutSeconds);
            Assert.AreEqual(GameState.Won, gameState.CurrentState, "survival timer must produce Won at runtime");

            // U1 — WIN overlay visible with WIN text + victory class
            Assert.IsFalse(overlay.ClassListContains(HiddenClass), "U1: overlay must be visible on Won");
            var resultLabel = overlay.Q<Label>(ResultLabelName);
            Assert.IsNotNull(resultLabel, "ResultLabel missing in Game.uxml");
            Assert.AreEqual("WIN", resultLabel.text, "U1: ResultLabel must show WIN");
            Assert.IsTrue(overlay.ClassListContains(VictoryClass), "U1: overlay must carry the victory class");

            // U3 — terminal pause through the loop's timeScale authority
            Assert.AreEqual(0f, Time.timeScale, "U3: gameplay must be paused (timeScale 0) on Won");

            // U2 — overlay is the topmost element: later sibling + last child
            Assert.Greater(root.IndexOf(overlay), root.IndexOf(screenContainer),
                "U2: overlay must come after screen-container in the tree (paints on top)");
            Assert.AreEqual(root.childCount - 1, root.IndexOf(overlay),
                "U2: overlay must be the last/topmost child of the UIDocument");

            // R6 — the REAL runtime spawner instance is stopped on Won
            var renderer = ctx.Scope.Container.Resolve<Unity2DMapRenderer>();
            yield return WaitUntilTrue(() => renderer.Spawner != null, TimeoutSeconds);
            Assert.IsNotNull(renderer.Spawner, "renderer must expose the runtime Spawner");
            Assert.IsFalse(renderer.Spawner.IsSpawning,
                "R6: the spawner must be stopped after Won (no new enemies spawn)");
        }

        [UnityTest]
        public IEnumerator LoseJourney_CastleDeathShowsLoseOverlay_MenuButtonNavigatesAndRestoresSpeed() // R4+U1+U3
        {
            var ctx = new TestScopeContext();
            yield return SetupSceneWithTestScope(ctx);
            var gameState = ctx.Scope.Container.Resolve<IGameState>();
            var root = ctx.Scope.Container.Resolve<UIDocument>().rootVisualElement;
            var overlay = root.Q<VisualElement>(OverlayName);
            Assert.IsNotNull(overlay, "result-overlay missing in Game.uxml");

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Running, TimeoutSeconds);
            Assert.AreEqual(GameState.Running, gameState.CurrentState, "bootstrapper must reach Running");

            // R4 — castle HP 0 before the timer expires → Lost (R7: absorb the known death log)
            LogAssert.Expect(LogType.Log, "[CastilloMediator2D] Game Over");
            yield return WaitUntilTrue(() => Object.FindFirstObjectByType<CastilloMediator2D>() != null, TimeoutSeconds);
            var castle = Object.FindFirstObjectByType<CastilloMediator2D>();
            Assert.IsNotNull(castle, "Castillo2D must be instantiated by map generation");
            castle.TakeDamage(castle.MaxHealth);

            yield return WaitUntilTrue(() => gameState.CurrentState == GameState.Lost, TimeoutSeconds);
            Assert.AreEqual(GameState.Lost, gameState.CurrentState, "castle HP 0 must produce Lost at runtime");

            // U1 — LOSE overlay visible with LOSE text + defeat class
            Assert.IsFalse(overlay.ClassListContains(HiddenClass), "U1: overlay must be visible on Lost");
            var resultLabel = overlay.Q<Label>(ResultLabelName);
            Assert.IsNotNull(resultLabel, "ResultLabel missing in Game.uxml");
            Assert.AreEqual("LOSE", resultLabel.text, "U1: ResultLabel must show LOSE");
            Assert.IsTrue(overlay.ClassListContains(DefeatClass), "U1: overlay must carry the defeat class");

            // U3 — paused at end
            Assert.AreEqual(0f, Time.timeScale, "U3: gameplay must be paused (timeScale 0) on Lost");

            // U3 — MenuButton → ExitToMenu → fake navigation + timeScale restore (R5)
            var menuButton = overlay.Q<Button>(MenuButtonName);
            Assert.IsNotNull(menuButton, "MenuButton must exist in the overlay");
            Click(menuButton);

            Assert.AreEqual(1, ctx.Fake.GoToMainMenuCalls,
                "U3: MenuButton must navigate to the main menu exactly once");
            Assert.AreEqual(1f, Time.timeScale,
                "U3/R5: ExitToMenu must restore timeScale to 1 through the loop");
        }

        [TearDown]
        public void TearDown()
        {
            // Clean static state + global speed; return to a neutral scene.
            TestGameLifetimeScope.NavigationOverride = null;
            TestGameLifetimeScope.WinTimeSecondsOverride = null;
            Time.timeScale = 1f;
            SceneManager.LoadScene(MenuSceneName);
        }

        /// <summary>Loads Game.unity and swaps the production scope for the test scope.</summary>
        private static IEnumerator SetupSceneWithTestScope(TestScopeContext context)
        {
            SceneManager.LoadScene(GameSceneName);
            yield return null;
            yield return null;

            var originalScope = Object.FindFirstObjectByType<GameLifetimeScope>();
            Assert.IsNotNull(originalScope, "GameLifetimeScope missing in Game scene");

            // Set static overrides BEFORE AddComponent so they are read in Awake()
            var fake = new FakeSceneNavigation();
            TestGameLifetimeScope.NavigationOverride = fake;
            TestGameLifetimeScope.WinTimeSecondsOverride = WinTimeSeconds;
            var testScope = originalScope.gameObject.AddComponent<TestGameLifetimeScope>();
            Object.Destroy(originalScope);

            yield return null; // one frame for VContainer to build the test scope

            context.Scope = testScope;
            context.Fake = fake;
        }

        private static IEnumerator WaitUntilTrue(Func<bool> condition, float timeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        }

        /// <summary>Invokes the Button's 'clicked' handlers directly (pointer-free).</summary>
        private static void Click(Button button)
        {
            var clickable = button.clickable;
            var clickedField = clickable.GetType()
                .GetField("clicked", System.Reflection.BindingFlags.Instance |
                                     System.Reflection.BindingFlags.NonPublic);
            if (clickedField?.GetValue(clickable) is System.Delegate handler)
            {
                handler.DynamicInvoke();
            }
        }

        private sealed class TestScopeContext
        {
            public TestGameLifetimeScope Scope;
            public FakeSceneNavigation Fake;
        }
    }
}
