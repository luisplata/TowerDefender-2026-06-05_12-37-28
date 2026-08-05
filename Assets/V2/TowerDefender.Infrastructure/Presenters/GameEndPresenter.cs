using System;
using TowerDefender.Domain.Ports;
using UnityEngine.UIElements;

namespace TowerDefender.Infrastructure.Presenters
{
    /// <summary>
    /// Single IGameState subscriber for the Game UI (2.3, D4/D7). Start gating (R2):
    /// screen-container is born with "hidden" (Game.uxml, 2.4); removed once state
    /// leaves Loading. Overlay handling lands in PR 2.
    /// </summary>
    public sealed class GameEndPresenter : IDisposable
    {
        private const string ScreenContainerName = "screen-container";
        private const string HiddenClass = "hidden";

        private readonly IGameState _gameState;
        private readonly VisualElement _screenContainer;

        public GameEndPresenter(IGameState gameState, UIDocument uiDocument)
        {
            _gameState = gameState;
            _screenContainer = uiDocument.rootVisualElement.Q<VisualElement>(ScreenContainerName);
            ApplyGating(gameState.CurrentState);
            _gameState.StateChanged += OnStateChanged;
        }

        public void Dispose() => _gameState.StateChanged -= OnStateChanged;

        private void OnStateChanged(GameState state) => ApplyGating(state);

        private void ApplyGating(GameState state)
        {
            if (_screenContainer == null) return;
            if (state != GameState.Loading)
                _screenContainer.RemoveFromClassList(HiddenClass);
            else
                _screenContainer.AddToClassList(HiddenClass);
        }
    }
}
