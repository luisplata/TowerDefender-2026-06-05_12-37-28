using System;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Legacy;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine.UIElements;

namespace TowerDefender.Infrastructure.Presenters
{
    /// <summary>
    /// HUD presenter (H4–H7, D4): shows money, remaining time and castle health
    /// in Game.uxml while Running. Replicates the GameEndPresenter pattern —
    /// elements are resolved lazily from the UIDocument root (NOT available
    /// during the scope build; UIDocument.OnEnable runs after), the castle is
    /// resolved lazily at the first Running state from Unity2DMapRenderer.Castillo
    /// (the castle is born after mapgen, so it is not DI-registrable), and every
    /// subscription is released on Dispose. No gating here (D5): the HUD is
    /// revealed/hidden by composition — hud-root lives inside screen-container.
    ///
    /// Fake-null guard (D4): after the castle dies, the Unity reference reads as
    /// "fake null". Subscription state is tracked with the _castleSubscribed flag,
    /// never by comparing the reference to null, so RefreshLabels/Dispose never
    /// touch a destroyed castle (H6: last value stays, no exception).
    /// </summary>
    public sealed class HudPresenter : IDisposable
    {
        private const string MoneyLabelName = "MoneyLabel";
        private const string TimeLabelName = "TimeLabel";
        private const string HealthLabelName = "HealthLabel";

        private readonly IGameState _gameState;
        private readonly Unity2DMapRenderer _renderer;
        private readonly UIDocument _uiDocument;

        private Label _moneyLabel;
        private Label _timeLabel;
        private Label _healthLabel;
        private CastilloMediator2D _castle;
        private bool _wired;
        private bool _castleSubscribed;

        public HudPresenter(IGameState gameState, Unity2DMapRenderer renderer, UIDocument uiDocument)
        {
            _gameState = gameState;
            _renderer = renderer;
            _uiDocument = uiDocument;
            Apply(gameState.CurrentState);
            _gameState.StateChanged += OnStateChanged;
            _gameState.MoneyChanged += OnMoneyChanged;
            _gameState.TimeChanged += OnTimeChanged;
        }

        public void Dispose()
        {
            _gameState.StateChanged -= OnStateChanged;
            _gameState.MoneyChanged -= OnMoneyChanged;
            _gameState.TimeChanged -= OnTimeChanged;
            if (_castleSubscribed && _castle != null) // fake-null safe: a destroyed castle is never touched
                _castle.HealthChanged -= OnHealthChanged;
        }

        private void OnStateChanged(GameState state) => Apply(state);

        private void Apply(GameState state)
        {
            if (!EnsureElements()) return; // root not ready yet (scope build) — retried on next state change
            if (state == GameState.Running) EnsureCastle(); // D4: castle exists only after mapgen
            RefreshLabels();
        }

        /// <summary>Resolves the UXML labels once the UIDocument root is available (GameEndPresenter pattern).</summary>
        private bool EnsureElements()
        {
            if (_wired) return true;
            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            if (root == null) return false;

            _moneyLabel = root.Q<Label>(MoneyLabelName);
            _timeLabel = root.Q<Label>(TimeLabelName);
            _healthLabel = root.Q<Label>(HealthLabelName);
            _wired = true;
            return true;
        }

        /// <summary>
        /// Subscribes to the castle's HealthChanged once, on the first Running
        /// (the castle is placed by mapgen before Running fires). Guarded by
        /// _castleSubscribed — never by a null reference check — because a
        /// destroyed castle reads as fake null and must not be re-resolved (D4).
        /// </summary>
        private void EnsureCastle()
        {
            if (_castleSubscribed) return;
            var castle = _renderer != null ? _renderer.Castillo : null;
            if (castle == null) return; // not placed yet — retried on a later Running
            _castle = castle;
            _castle.HealthChanged += OnHealthChanged;
            _castleSubscribed = true;
        }

        private void RefreshLabels()
        {
            if (_moneyLabel != null) _moneyLabel.text = $"Gold: {_gameState.Money:F0}"; // H4
            if (_timeLabel != null) _timeLabel.text = $"Time: {Math.Ceiling(_gameState.RemainingTime):F0} s"; // H5 — Ceiling
            if (_healthLabel != null && _castle != null) // H6 — destroyed castle: last value stays
                _healthLabel.text = $"Health: {_castle.CurrentHealth:F0}/{_castle.MaxHealth:F0}";
        }

        private void OnMoneyChanged(float money)
        {
            if (_moneyLabel != null) _moneyLabel.text = $"Gold: {money:F0}"; // H4
        }

        private void OnTimeChanged(float ceiling)
        {
            if (_timeLabel != null) _timeLabel.text = $"Time: {ceiling:F0} s"; // H5 — value is already the whole-second ceiling
        }

        private void OnHealthChanged(float currentHealth)
        {
            if (_healthLabel == null || _castle == null) return; // fake-null guard (H6)
            _healthLabel.text = $"Health: {currentHealth:F0}/{_castle.MaxHealth:F0}"; // H6
        }
    }
}
