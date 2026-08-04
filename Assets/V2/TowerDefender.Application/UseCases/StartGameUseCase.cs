using TowerDefender.Domain.Ports;
using TowerDefender.Domain.UseCases;

namespace TowerDefender.Application.UseCases
{
    /// <summary>
    /// Pure orchestration: StartGameUseCase delegates to the injected
    /// ISceneNavigation port. No Unity dependency (Application asmdef).
    /// </summary>
    public sealed class StartGameUseCase : IStartGame
    {
        private readonly ISceneNavigation _sceneNavigation;

        public StartGameUseCase(ISceneNavigation sceneNavigation) => _sceneNavigation = sceneNavigation;

        public void Execute() => _sceneNavigation.StartGame();
    }
}
