using System;
using NUnit.Framework;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Presenters;
using UnityEngine;
using UnityEngine.UIElements;

namespace TowerDefender.Tests
{
    /// <summary>PR 1b 2.3 — GameEndPresenter start gating (R2): reveal UI on Running.</summary>
    public class GameEndPresenterTests
    {
        private const string ScreenContainerName = "screen-container";
        private const string HiddenClass = "hidden";
        private UIDocument _uiDocument;
        private FakeGameState _gameState;
        private VisualElement _screenContainer;

        [SetUp]
        public void SetUp()
        {
            var uiGo = new GameObject("PresenterTestUI");
            _uiDocument = uiGo.AddComponent<UIDocument>();
            _screenContainer = new VisualElement { name = ScreenContainerName };
            _screenContainer.AddToClassList(HiddenClass); // Game.uxml contract: born hidden
            _uiDocument.rootVisualElement.Add(_screenContainer);
            _gameState = new FakeGameState { CurrentState = GameState.Loading };
        }

        [TearDown]
        public void TearDown()
        {
            if (_uiDocument != null) UnityEngine.Object.DestroyImmediate(_uiDocument.gameObject);
        }

        [Test]
        public void WhileLoading_KeepsContainerHidden() // R2: hidden during Loading
        {
            var presenter = new GameEndPresenter(_gameState, _uiDocument);
            Assert.That(_screenContainer.ClassListContains(HiddenClass), Is.True);
        }

        [Test]
        public void OnStateChanged_RevealsOnRunning_StaysRevealedOnWon() // R2 + U2 triangulation
        {
            var presenter = new GameEndPresenter(_gameState, _uiDocument);
            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_screenContainer.ClassListContains(HiddenClass), Is.False);

            _gameState.RaiseStateChanged(GameState.Won);
            Assert.That(_screenContainer.ClassListContains(HiddenClass), Is.False,
                "Once Running, the container stays visible on terminal states (U2 overlay)");
        }

        [Test]
        public void Dispose_UnsubscribesFromStateChanges()
        {
            var presenter = new GameEndPresenter(_gameState, _uiDocument);
            presenter.Dispose();
            _gameState.RaiseStateChanged(GameState.Running);
            Assert.That(_screenContainer.ClassListContains(HiddenClass), Is.True);
        }

        private sealed class FakeGameState : IGameState
        {
            public GameState CurrentState { get; set; }
            public float Money { get; set; }
            public event Action<GameState> StateChanged;
            public event Action<float> MoneyChanged;
            public void RaiseStateChanged(GameState state) { CurrentState = state; StateChanged?.Invoke(state); }
        }
    }
}
