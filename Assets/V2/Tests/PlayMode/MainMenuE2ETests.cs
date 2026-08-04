using System.Collections;
using NUnit.Framework;
using TowerDefender.Infrastructure.DI;
using TowerDefender.Infrastructure.Views;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests.PlayMode
{
    /// <summary>
    /// End-to-end integration test for the V2 MainMenu scene. Loads the REAL
    /// scene, swaps the production LifetimeScope for a TestMainMenuLifetimeScope
    /// that injects FakeSceneNavigation, clicks the REAL StartButton and asserts
    /// the full chain (view → presenter → use-case → scene-navigation) fires.
    /// Deterministic: never loads SampleScene; no time-based waits.
    /// </summary>
    public class MainMenuE2ETests
    {
        private const string MainMenuSceneName = "MainMenu";
        private const string StartButtonName = "StartButton";

        [UnityTest]
        public IEnumerator StartButton_TriggersStartGameChain_ThroughInjectedDouble()
        {
            // Load the REAL entry scene (registered in build settings index 0).
            SceneManager.LoadScene(MainMenuSceneName);
            yield return null;
            yield return null;

            // Find the production scope and replace with test scope
            var originalScope = Object.FindFirstObjectByType<MainMenuLifetimeScope>();
            Assert.IsNotNull(originalScope, "MainMenuLifetimeScope missing in scene");

            var fake = new FakeSceneNavigation();

            // Set static override BEFORE AddComponent so it's available during Awake()
            TestMainMenuLifetimeScope.NavigationOverride = fake;
            var testScope = originalScope.gameObject.AddComponent<TestMainMenuLifetimeScope>();
            Object.Destroy(originalScope);

            // Wait a frame for VContainer to build the test scope
            yield return null;

            var view = testScope.GetComponent<MainMenuView>();
            Assert.IsNotNull(view, "MainMenuView missing on MainMenuUI GameObject");

            var uiDocument = view.GetComponent<UIDocument>();
            Assert.IsNotNull(uiDocument, "UIDocument missing on MainMenuView");

            var startButton = uiDocument.rootVisualElement.Q<Button>(StartButtonName);
            Assert.IsNotNull(startButton, $"StartButton '{StartButtonName}' not found in UXML");

            Click(startButton);

            Assert.AreEqual(1, fake.StartGameCalls,
                "StartGame must be requested exactly once through the real chain");
        }

        [UnityTest]
        public IEnumerator StartButton_NotClicked_DoesNotTriggerStartGame()
        {
            SceneManager.LoadScene(MainMenuSceneName);
            yield return null;
            yield return null;

            var originalScope = Object.FindFirstObjectByType<MainMenuLifetimeScope>();
            Assert.IsNotNull(originalScope);

            var fake = new FakeSceneNavigation();

            TestMainMenuLifetimeScope.NavigationOverride = fake;
            var testScope = originalScope.gameObject.AddComponent<TestMainMenuLifetimeScope>();
            Object.Destroy(originalScope);

            yield return null;

            Assert.AreEqual(0, fake.StartGameCalls,
                "StartGame must NOT be requested before the user clicks Start");
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up static state
            TestMainMenuLifetimeScope.NavigationOverride = null;
            // Leave a clean state: reset timeScale and return to the menu scene.
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainMenuSceneName);
        }

        /// <summary>
        /// Simulates a click on a UI Toolkit Button by directly invoking the
        /// Clickable's 'clicked' handlers. This is equivalent to what happens
        /// after a real pointer-down → pointer-up sequence, but avoids the
        /// fragility of pointer capture simulation in tests.
        /// </summary>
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
    }
}
