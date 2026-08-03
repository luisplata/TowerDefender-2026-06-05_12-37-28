using TowerDefender.Domain.UseCases;

namespace TowerDefender.Application.UseCases
{
    /// <summary>
    /// Application service that binds the menu Start action to the use-case:
    /// HandleStartRequested() → IStartGame.Execute(). Consumed by future
    /// game-state slices (GameStateMachine dir already scaffolded).
    /// </summary>
    public sealed class StartGameFlow
    {
        private readonly IStartGame _startGame;

        public StartGameFlow(IStartGame startGame) => _startGame = startGame;

        public void HandleStartRequested() => _startGame.Execute();
    }
}
