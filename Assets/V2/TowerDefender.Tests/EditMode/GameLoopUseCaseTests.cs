using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for the pure game-loop core (PR 1a).
    /// Covers R1 (state machine Loading→Running→Won/Lost), R3 (parametric
    /// survival timer), R4 (LOSE on castle HP 0), R5 (single timeScale
    /// authority) and money accumulation — all with a deterministic
    /// FakeTimeService, no scene and no real-time waits.
    /// </summary>
    public class GameLoopUseCaseTests
    {
        private const float WinTime = 60f;
        private FakeTimeService _time;
        private FakeSceneNavigation _navigation;
        private GameLoopUseCase _loop;

        [SetUp]
        public void SetUp()
        {
            _time = new FakeTimeService { DeltaTime = 0f };
            _navigation = new FakeSceneNavigation();
            _loop = new GameLoopUseCase(new GameLoopSettings { WinTimeSeconds = WinTime }, _time, _navigation);
        }

        [Test]
        public void Boot_ExposesLoadingState() // R1: fresh loop starts Loading
        {
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Loading));
        }

        [Test]
        public void ConfigurationComplete_TransitionsToRunning_AndRestoresTimeScale() // R1 + R5
        {
            _time.TimeScale = 0f; // simulate a previous pause the loop must override
            var lastState = GameState.Loading;
            _loop.StateChanged += state => lastState = state;

            _loop.NotifyConfigurationComplete();

            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Running));
            Assert.That(lastState, Is.EqualTo(GameState.Running));
            Assert.That(_time.TimeScale, Is.EqualTo(1f));
        }

        [Test]
        public void Tick_WithElapsedBelowWinTime_StaysRunning() // R3: X < N → Running
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 1f;
            for (var i = 0; i < 59; i++) _loop.Tick();

            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Running));
        }

        [Test]
        public void Tick_WhenElapsedReachesWinTime_TransitionsToWon_AndPauses() // R3: N → Won + R5
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 1f;
            for (var i = 0; i < 60; i++) _loop.Tick();

            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Won));
            Assert.That(_time.TimeScale, Is.EqualTo(0f));
        }

        [Test]
        public void CastleDestroyed_BeforeWinTime_TransitionsToLost_NotWon() // R4
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 1f;
            for (var i = 0; i < 10; i++) _loop.Tick(); // t=10 < 60

            _loop.NotifyCastleDestroyed();

            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Lost));
            Assert.That(_time.TimeScale, Is.EqualTo(0f));
        }

        [Test]
        public void Tick_WhileLoading_DoesNotAdvanceSurvivalTimer() // R3 triangulation: timer gated to Running
        {
            _time.DeltaTime = 1f;
            for (var i = 0; i < 59; i++) _loop.Tick(); // Loading ticks must not count

            _loop.NotifyConfigurationComplete();
            _loop.Tick(); // only 1s of Running elapsed

            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Running));
        }

        [Test]
        public void EnemyKilled_AccumulatesReward_AndEmitsMoneyChanged() // money
        {
            var lastMoney = -1f;
            _loop.MoneyChanged += value => lastMoney = value;

            _loop.NotifyEnemyKilled(25f);
            _loop.NotifyEnemyKilled(35f);

            Assert.That(_loop.Money, Is.EqualTo(60f));
            Assert.That(lastMoney, Is.EqualTo(60f));
        }

        [Test]
        public void TerminalState_IgnoresFurtherTransitions() // state machine lock (triangulation)
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 1f;
            for (var i = 0; i < 60; i++) _loop.Tick(); // Won

            _loop.NotifyCastleDestroyed();
            _loop.Tick();

            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Won));
        }

        [Test]
        public void ExitToMenu_RestoresTimeScale_AndNavigatesToMainMenu() // U3 (4.4): WIN path
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 1f;
            for (var i = 0; i < 60; i++) _loop.Tick(); // Won → timeScale 0
            Assert.That(_time.TimeScale, Is.EqualTo(0f), "terminal state must be paused before ExitToMenu (U3)");

            _loop.ExitToMenu();

            Assert.That(_time.TimeScale, Is.EqualTo(1f),
                "ExitToMenu must restore normal speed through the loop's timeScale authority (R5/U3)");
            Assert.That(_navigation.GoToMainMenuCalls, Is.EqualTo(1),
                "ExitToMenu must navigate to the main menu exactly once (U3)");
        }

        [Test]
        public void ExitToMenu_FromLost_AlsoRestoresAndNavigates() // U3 triangulation: LOST path
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 1f;
            for (var i = 0; i < 10; i++) _loop.Tick();
            _loop.NotifyCastleDestroyed(); // Lost → timeScale 0
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Lost));

            _loop.ExitToMenu();

            Assert.That(_time.TimeScale, Is.EqualTo(1f), "ExitToMenu must restore speed from Lost too (U3)");
            Assert.That(_navigation.GoToMainMenuCalls, Is.EqualTo(1), "ExitToMenu must navigate from Lost too (U3)");
        }
    }
}
