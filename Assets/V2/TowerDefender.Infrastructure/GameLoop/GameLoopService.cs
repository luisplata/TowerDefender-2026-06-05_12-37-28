using TowerDefender.Application.UseCases;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.GameLoop
{
    /// <summary>ITickable hook (2.2, D1): delegates Tick() to the use-case (R3). Public for testability.</summary>
    public sealed class GameLoopService : ITickable
    {
        private readonly GameLoopUseCase _useCase;

        public GameLoopService(GameLoopUseCase useCase) => _useCase = useCase;

        public void Tick() => _useCase.Tick();
    }
}
