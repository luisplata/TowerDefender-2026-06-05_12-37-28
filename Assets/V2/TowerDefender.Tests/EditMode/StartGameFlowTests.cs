using NUnit.Framework;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.UseCases;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode test for StartGameFlow (Application layer).
    /// Proves the flow binds the menu Start action to the use-case:
    /// HandleStartRequested() → IStartGame.Execute() exactly once.
    /// </summary>
    public class StartGameFlowTests
    {
        [Test]
        public void HandleStartRequested_WithFakeUseCase_ExecutesUseCase()
        {
            var startGame = new FakeStartGame();
            var flow = new StartGameFlow(startGame);

            flow.HandleStartRequested();

            Assert.That(startGame.ExecuteCallCount, Is.EqualTo(1));
        }

        private sealed class FakeStartGame : IStartGame
        {
            public int ExecuteCallCount { get; private set; }

            public void Execute()
            {
                ExecuteCallCount++;
            }
        }
    }
}
