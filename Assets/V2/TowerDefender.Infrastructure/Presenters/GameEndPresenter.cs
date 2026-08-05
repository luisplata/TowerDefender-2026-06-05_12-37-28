using System;
using TowerDefender.Domain.Ports;
using UnityEngine.UIElements;

namespace TowerDefender.Infrastructure.Presenters
{
    /// <summary>
    /// Single IGameState subscriber for the Game UI (D4/D7). Start gating (R2):
    /// screen-container born "hidden" (Game.uxml); revealed once state leaves
    /// Loading. Result overlay (PR 2, U1/U2/U3): born "hidden", shown on
    /// Won/Lost with WIN/LOSE text + victory/defeat class; MenuButton →
    /// IGameLoop.ExitToMenu (the loop restores timeScale and navigates, R5).
    ///
    /// The UIDocument root is NOT available during the scope build (Awake) —
    /// UIDocument.OnEnable runs after. Elements are resolved lazily on the first
    /// state change (which fires at PlayerLoopTiming.Startup, first frame), so
    /// building the presenter in a VContainer build callback is safe.
    /// </summary>
    public sealed class GameEndPresenter : IDisposable
    {
        private const string ScreenContainerName = "screen-container";
        private const string OverlayName = "result-overlay";
        private const string ResultLabelName = "ResultLabel";
        private const string MenuButtonName = "MenuButton";
        private const string HiddenClass = "hidden";
        private const string VictoryClass = "victory";
        private const string DefeatClass = "defeat";
        private const string WinText = "WIN";
        private const string LoseText = "LOSE";

        private readonly IGameState _gameState;
        private readonly IGameLoop _gameLoop;
        private readonly UIDocument _uiDocument;

        private VisualElement _screenContainer;
        private VisualElement _overlay;
        private Label _resultLabel;
        private Button _menuButton;
        private bool _wired;

        public GameEndPresenter(IGameState gameState, IGameLoop gameLoop, UIDocument uiDocument)
        {
            _gameState = gameState;
            _gameLoop = gameLoop;
            _uiDocument = uiDocument;
            Apply(gameState.CurrentState);
            _gameState.StateChanged += OnStateChanged;
        }

        public void Dispose()
        {
            _gameState.StateChanged -= OnStateChanged;
            if (_menuButton != null) _menuButton.clicked -= OnMenuClicked;
        }

        private void OnStateChanged(GameState state) => Apply(state);

        private void Apply(GameState state)
        {
            if (!EnsureElements()) return; // root not ready yet (scope build) — retried on next state change
            ApplyGating(state);
            ApplyOverlay(state);
        }

        /// <summary>Resolves the UXML elements once the UIDocument root is available.</summary>
        private bool EnsureElements()
        {
            if (_wired) return true;
            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            if (root == null) return false;

            _screenContainer = root.Q<VisualElement>(ScreenContainerName);
            _overlay = root.Q<VisualElement>(OverlayName);
            _resultLabel = _overlay?.Q<Label>(ResultLabelName);
            _menuButton = _overlay?.Q<Button>(MenuButtonName);
            if (_menuButton != null) _menuButton.clicked += OnMenuClicked;
            _wired = true;
            return true;
        }

        private void OnMenuClicked() => _gameLoop.ExitToMenu(); // U3 — loop is the timeScale authority

        private void ApplyGating(GameState state)
        {
            if (_screenContainer == null) return;
            if (state != GameState.Loading)
                _screenContainer.RemoveFromClassList(HiddenClass);
            else
                _screenContainer.AddToClassList(HiddenClass);
        }

        private void ApplyOverlay(GameState state) // U1: hidden in Loading/Running; WIN/LOSE on terminal
        {
            if (_overlay == null) return;
            if (state == GameState.Won || state == GameState.Lost)
            {
                _overlay.RemoveFromClassList(HiddenClass);
                _overlay.RemoveFromClassList(VictoryClass);
                _overlay.RemoveFromClassList(DefeatClass);
                _overlay.AddToClassList(state == GameState.Won ? VictoryClass : DefeatClass);
                if (_resultLabel != null) _resultLabel.text = state == GameState.Won ? WinText : LoseText;
            }
            else
            {
                _overlay.AddToClassList(HiddenClass);
                _overlay.RemoveFromClassList(VictoryClass);
                _overlay.RemoveFromClassList(DefeatClass);
            }
        }
    }
}
