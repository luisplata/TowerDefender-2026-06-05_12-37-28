using NUnit.Framework;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode test for StartGameUseCase (Application layer).
    /// Proves the use-case orchestrates the ISceneNavigation port:
    /// Execute() → port.StartGame() exactly once. Pure orchestration, no Unity dependency.
    /// </summary>
    public class StartGameUseCaseTests
    {
        [Test]
        public void Execute_WithFakeNavigation_CallsPortStartGameOnce()
        {
            var navigation = new FakeSceneNavigation();
            var useCase = new StartGameUseCase(navigation);

            useCase.Execute();

            Assert.That(navigation.StartGameCallCount, Is.EqualTo(1));
        }

        private sealed class FakeSceneNavigation : ISceneNavigation
        {
            public int StartGameCallCount { get; private set; }

            public void StartGame()
            {
                StartGameCallCount++;
            }

            public void GoToMainMenu() { }
        }
    }
}
