using System;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.UnityAdapters;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.GameLoop
{
    /// <summary>
    /// ITickable hook (2.2, D1): delegates Tick() to the use-case (R3) and stops
    /// enemy spawning when the loop reaches Won (3.5, D6/R6) via the renderer's
    /// runtime Spawner instance. Public Tick() for EditMode testability.
    /// </summary>
    public sealed class GameLoopService : ITickable, IDisposable
    {
        private readonly GameLoopUseCase _useCase;
        private readonly IGameState _gameState;
        private readonly Unity2DMapRenderer _renderer;

        public GameLoopService(GameLoopUseCase useCase, IGameState gameState, Unity2DMapRenderer renderer)
        {
            _useCase = useCase;
            _gameState = gameState;
            _renderer = renderer;
            _gameState.StateChanged += OnStateChanged;
        }

        public void Tick() => _useCase.Tick();

        public void Dispose() => _gameState.StateChanged -= OnStateChanged;

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Won) _renderer.Spawner?.Stop(); // R6 — halt spawning on WIN
        }
    }
}
