using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.GameLoop;

namespace TowerDefender.Tests
{
    /// <summary>PR 1b 2.2 — GameLoopService (ITickable) delegates Tick to the use-case (R3).</summary>
    public class GameLoopServiceTests
    {
        private const float WinTime = 2f;
        private FakeTimeService _time;
        private GameLoopUseCase _loop;

        [SetUp]
        public void SetUp()
        {
            _time = new FakeTimeService { DeltaTime = 1f };
            _loop = new GameLoopUseCase(new GameLoopSettings { WinTimeSeconds = WinTime }, _time);
        }

        [Test]
        public void Tick_AdvancesTimer_StaysRunningThenWon() // X<N → Running; N → Won
        {
            _loop.NotifyConfigurationComplete();
            var service = new GameLoopService(_loop);
            service.Tick(); // t = 1s < 2s
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Running));
            service.Tick(); // t = 2s >= WinTime
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Won), "Tick must delegate to the use-case timer");
        }

        [Test]
        public void Tick_WhileLoading_DoesNotAdvanceSurvivalTimer() // triangulation: gated to Running
        {
            var service = new GameLoopService(_loop);
            service.Tick();
            service.Tick();
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Loading), "Timer is gated to Running");
        }
    }
}
