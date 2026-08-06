using System;
using NUnit.Framework;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Legacy;
using TowerDefender.Infrastructure.Presenters;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine;
using UnityEngine.UIElements;

namespace TowerDefender.Tests
{
    /// <summary>
    /// PR S3a — HudPresenter (H4–H7, D4). Builds the UXML-equivalent tree with
    /// the EXACT label names the S3b Game.uxml will define (MoneyLabel /
    /// TimeLabel / HealthLabel inside hud-root) — tests never touch Game.uxml.
    /// Deps: FakeGameState (IGameState), a REAL Unity2DMapRenderer whose Castillo
    /// seam is set directly (H10 public setter — no map render) and a REAL
    /// CastilloMediator2D on a GameObject (TakeDamage fires HealthChanged; the
    /// presenter reads MaxHealth from the mediator).
    /// </summary>
    public class HudPresenterTests
    {
        private const string MoneyLabelName = "MoneyLabel";
        private const string TimeLabelName = "TimeLabel";
        private const string HealthLabelName = "HealthLabel";

        private UIDocument _uiDocument;
        private FakeGameState _gameState;
        private Unity2DMapRenderer _renderer;
        private CastilloMediator2D _castle;
        private GameObject _castleGo;
        private Label _moneyLabel;
        private Label _timeLabel;
        private Label _healthLabel;

        [SetUp]
        public void SetUp()
        {
            var uiGo = new GameObject("PresenterTestUI");
            _uiDocument = uiGo.AddComponent<UIDocument>();

            // S3b Game.uxml contract (D4): hud-root carries the three labels
            // with these exact names — presenter resolves them via root.Q.
            var hudRoot = new VisualElement { name = "hud-root" };
            _moneyLabel = new Label { name = MoneyLabelName, text = "Gold: 0" };
            _timeLabel = new Label { name = TimeLabelName, text = "Time: 0 s" };
            _healthLabel = new Label { name = HealthLabelName, text = "Health: 0/0" };
            hudRoot.Add(_moneyLabel);
            hudRoot.Add(_timeLabel);
            hudRoot.Add(_healthLabel);
            _uiDocument.rootVisualElement.Add(hudRoot);

            _gameState = new FakeGameState
            {
                CurrentState = GameState.Loading,
                Money = 50f,
                RemainingTime = 60f
            };

            var rendererGo = new GameObject("TestRenderer");
            _renderer = rendererGo.AddComponent<Unity2DMapRenderer>();

            _castleGo = new GameObject("Castillo2D");
            _castle = _castleGo.AddComponent<CastilloMediator2D>();
            // EditMode: Awake does not run automatically outside Play mode, so
            // invoke it explicitly — this is the real mediator's runtime init
            // (CurrentHealth = MaxHealth = 10). Same reflection precedent as the
            // legacy HudControllerTests.
            typeof(CastilloMediator2D).GetMethod("Awake",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_castle, null);
            _renderer.Castillo = _castle; // H10 seam — no map render needed
        }

        [TearDown]
        public void TearDown()
        {
            if (_uiDocument != null) UnityEngine.Object.DestroyImmediate(_uiDocument.gameObject);
            if (_renderer != null) UnityEngine.Object.DestroyImmediate(_renderer.gameObject);
            if (_castleGo != null) UnityEngine.Object.DestroyImmediate(_castleGo);
        }

        private HudPresenter CreatePresenter() => new(_gameState, _renderer, _uiDocument);

        [Test]
        public void OnFirstRunning_ShowsInitialValues() // H4 + H5 + H6 (initial on first Running)
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);

            Assert.That(_moneyLabel.text, Is.EqualTo("Gold: 50"),
                "H4: MoneyLabel shows Money on the first Running");
            Assert.That(_timeLabel.text, Is.EqualTo("Time: 60 s"),
                "H5: TimeLabel shows Ceiling(RemainingTime) on the first Running");
            Assert.That(_healthLabel.text, Is.EqualTo("Health: 10/10"),
                "H6: HealthLabel shows Current/Max on the first Running resolution");
        }

        [Test]
        public void OnMoneyChanged_UpdatesLabel() // H4
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_moneyLabel.text, Is.EqualTo("Gold: 50"), "precondition: initial value");

            _gameState.RaiseMoneyChanged(60f);

            Assert.That(_moneyLabel.text, Is.EqualTo("Gold: 60"),
                "H4: MoneyLabel updates on MoneyChanged");
        }

        [Test]
        public void OnTimeChanged_UpdatesLabel_ToWholeSeconds() // H5
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_timeLabel.text, Is.EqualTo("Time: 60 s"), "precondition: initial value");

            _gameState.RaiseTimeChanged(59f);

            Assert.That(_timeLabel.text, Is.EqualTo("Time: 59 s"),
                "H5: TimeLabel shows the new whole-second ceiling");
        }

        [Test]
        public void OnCastleTakeDamage_UpdatesHealthLabel() // H6 — real CastilloMediator2D
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_healthLabel.text, Is.EqualTo("Health: 10/10"), "precondition: full health");

            _castle.TakeDamage(2f); // real mediator fires HealthChanged(8)

            Assert.That(_healthLabel.text, Is.EqualTo("Health: 8/10"),
                "H6: HealthLabel shows current/max after damage");
        }

        [Test]
        public void CastleDestroyed_LaterStateChange_NoThrow_HealthKeepsLastValue() // H6 fake-null guard
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_healthLabel.text, Is.EqualTo("Health: 10/10"), "precondition: castle resolved");

            UnityEngine.Object.DestroyImmediate(_castleGo); // castle dies → reference is fake null
            _castleGo = null;

            Assert.DoesNotThrow(() => _gameState.RaiseStateChanged(GameState.Running),
                "H6: a state change after castle death must not throw");
            Assert.That(_healthLabel.text, Is.EqualTo("Health: 10/10"),
                "H6: health label keeps the last value when the castle is gone");

            _gameState.RaiseMoneyChanged(60f); // presenter still live for the other labels
            Assert.That(_moneyLabel.text, Is.EqualTo("Gold: 60"),
                "H6: money still updates after castle death");
        }

        [Test]
        public void WithoutCastle_NoThrow_HealthLabelUntouched() // H6 — never-placed castle
        {
            _renderer.Castillo = null;
            var presenter = CreatePresenter();

            Assert.DoesNotThrow(() => _gameState.RaiseStateChanged(GameState.Running),
                "H6: a missing castle must not throw");
            Assert.That(_healthLabel.text, Is.EqualTo("Health: 0/0"),
                "H6: without a castle the label keeps its UXML default");
            Assert.That(_moneyLabel.text, Is.EqualTo("Gold: 50"),
                "H4: the other labels still populate without a castle");
        }

        [Test]
        public void Dispose_ThenEventsFire_NoMutation_NoThrow() // H7
        {
            var presenter = CreatePresenter();
            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_healthLabel.text, Is.EqualTo("Health: 10/10"), "precondition: subscribed");

            presenter.Dispose();

            Assert.DoesNotThrow(() =>
            {
                _gameState.RaiseStateChanged(GameState.Running);
                _gameState.RaiseMoneyChanged(60f);
                _gameState.RaiseTimeChanged(59f);
                _castle.TakeDamage(2f);
            }, "H7: events after Dispose must not throw");

            Assert.That(_moneyLabel.text, Is.EqualTo("Gold: 50"),
                "H7: money label must not mutate after Dispose");
            Assert.That(_timeLabel.text, Is.EqualTo("Time: 60 s"),
                "H7: time label must not mutate after Dispose");
            Assert.That(_healthLabel.text, Is.EqualTo("Health: 10/10"),
                "H7: health label must not mutate after Dispose");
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
            public void RaiseMoneyChanged(float money) { Money = money; MoneyChanged?.Invoke(money); }
            public void RaiseTimeChanged(float ceiling) => TimeChanged?.Invoke(ceiling);
        }
    }
}
