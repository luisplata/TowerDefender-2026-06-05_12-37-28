using System;
using NUnit.Framework;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Presenters;
using UnityEngine;
using UnityEngine.UIElements;

namespace TowerDefender.Tests
{
    /// <summary>
    /// PR 1b 2.3 + PR 2 4.3 — GameEndPresenter: start gating (R2: reveal UI on
    /// Running) and the result overlay (U1: WIN/LOSE text + victory/defeat class;
    /// U3: MenuButton → IGameLoop.ExitToMenu). Tree-order stacking (U2) is
    /// asserted in the PlayMode E2E — EditMode builds elements manually.
    /// </summary>
    public class GameEndPresenterTests
    {
        private const string ScreenContainerName = "screen-container";
        private const string OverlayName = "result-overlay";
        private const string ResultLabelName = "ResultLabel";
        private const string MenuButtonName = "MenuButton";
        private const string HiddenClass = "hidden";
        private const string VictoryClass = "victory";
        private const string DefeatClass = "defeat";

        private UIDocument _uiDocument;
        private FakeGameState _gameState;
        private FakeGameLoop _gameLoop;
        private VisualElement _screenContainer;
        private VisualElement _overlay;
        private Label _resultLabel;
        private Button _menuButton;

        [SetUp]
        public void SetUp()
        {
            var uiGo = new GameObject("PresenterTestUI");
            _uiDocument = uiGo.AddComponent<UIDocument>();

            // Game.uxml contract: screen-container born hidden; result-overlay is a
            // LATER sibling (U2) also born hidden, holding ResultLabel + MenuButton.
            _screenContainer = new VisualElement { name = ScreenContainerName };
            _screenContainer.AddToClassList(HiddenClass);
            _uiDocument.rootVisualElement.Add(_screenContainer);

            _overlay = new VisualElement { name = OverlayName };
            _overlay.AddToClassList(HiddenClass);
            _resultLabel = new Label { name = ResultLabelName };
            _menuButton = new Button { name = MenuButtonName, text = "Main Menu" };
            _overlay.Add(_resultLabel);
            _overlay.Add(_menuButton);
            _uiDocument.rootVisualElement.Add(_overlay);

            _gameState = new FakeGameState { CurrentState = GameState.Loading };
            _gameLoop = new FakeGameLoop();
        }

        [TearDown]
        public void TearDown()
        {
            if (_uiDocument != null) UnityEngine.Object.DestroyImmediate(_uiDocument.gameObject);
        }

        private GameEndPresenter CreatePresenter() => new(_gameState, _gameLoop, _uiDocument);

        [Test]
        public void WhileLoading_KeepsContainerHidden() // R2: hidden during Loading
        {
            var presenter = CreatePresenter();
            Assert.That(_screenContainer.ClassListContains(HiddenClass), Is.True);
        }

        [Test]
        public void OnStateChanged_RevealsOnRunning_StaysRevealedOnWon() // R2 + U2 base
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_screenContainer.ClassListContains(HiddenClass), Is.False);

            _gameState.RaiseStateChanged(GameState.Won);
            Assert.That(_screenContainer.ClassListContains(HiddenClass), Is.False,
                "Once Running, the container stays visible on terminal states (U2 overlay)");
        }

        [TestCase(GameState.Won, "WIN", VictoryClass)]
        [TestCase(GameState.Lost, "LOSE", DefeatClass)]
        public void OnTerminalState_ShowsOverlay_WithResultTextAndClass(GameState state, string expectedText, string expectedClass) // U1
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);

            _gameState.RaiseStateChanged(state);

            Assert.That(_overlay.ClassListContains(HiddenClass), Is.False,
                "U1: overlay must be visible on a terminal state");
            Assert.That(_resultLabel.text, Is.EqualTo(expectedText),
                "U1: ResultLabel must show the result text");
            Assert.That(_overlay.ClassListContains(expectedClass), Is.True,
                "U1: overlay must carry the result styling class");
        }

        [Test]
        public void WhileRunning_OverlayStaysHidden_NoResultClasses() // U1: hidden in play
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);

            Assert.That(_overlay.ClassListContains(HiddenClass), Is.True,
                "U1: overlay must be hidden while Running");
            Assert.That(_overlay.ClassListContains(VictoryClass), Is.False);
            Assert.That(_overlay.ClassListContains(DefeatClass), Is.False);
        }

        [Test]
        public void MenuButton_Click_InvokesExitToMenu() // U3: button → loop
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Won); // overlay + button active

            Click(_menuButton);

            Assert.That(_gameLoop.ExitToMenuCalls, Is.EqualTo(1),
                "U3: clicking MenuButton must call the loop's ExitToMenu exactly once");
        }

        [Test]
        public void Dispose_UnsubscribesStateChanges_AndUnhooksMenuButton() // dispose hygiene
        {
            var presenter = CreatePresenter();
            presenter.Dispose();

            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_screenContainer.ClassListContains(HiddenClass), Is.True,
                "After Dispose the presenter must no longer react to state changes");

            _gameState.RaiseStateChanged(GameState.Won);
            Click(_menuButton);
            Assert.That(_gameLoop.ExitToMenuCalls, Is.Zero,
                "After Dispose the MenuButton handler must be unhooked (no stale navigation)");
        }

        private sealed class FakeGameState : IGameState
        {
            public GameState CurrentState { get; set; }
            public float Money { get; set; }
            public float RemainingTime { get; set; }
            public event Action<GameState> StateChanged;
            public event Action<float> MoneyChanged;
            public event Action<float> TimeChanged;
            public void RaiseStateChanged(GameState state) { CurrentState = state; StateChanged?.Invoke(state); }
        }

        private sealed class FakeGameLoop : IGameLoop
        {
            public int ExitToMenuCalls { get; private set; }
            public void NotifyConfigurationComplete() { }
            public void NotifyCastleDestroyed() { }
            public void NotifyEnemyKilled(float reward) { }
            public void ExitToMenu() => ExitToMenuCalls++;
            public bool TrySpendMoney(float cost) => false; // presenter never spends (E1 compile constraint)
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
    }
}
