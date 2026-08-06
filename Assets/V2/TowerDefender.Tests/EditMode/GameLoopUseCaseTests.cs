using System;
using System.Collections.Generic;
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
    /// authority), money accumulation and the parametric starting balance
    /// (StartMoney hotfix) — all with a deterministic FakeTimeService, no
    /// scene and no real-time waits.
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
            // StartMoney = 0 keeps every ledger/state test on the pre-hotfix
            // zero baseline (their arithmetic is approval-stable); the default
            // StartMoney (50) and its parametricity are covered by the
            // dedicated Boot_* tests below.
            _loop = new GameLoopUseCase(
                new GameLoopSettings { WinTimeSeconds = WinTime, StartMoney = 0f },
                _time, _navigation);
        }

        [Test]
        public void Boot_ExposesLoadingState() // R1: fresh loop starts Loading
        {
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Loading));
        }

        [Test]
        public void Boot_StartsWithDefaultStartMoney_50() // hotfix: economy deadlock fix
        {
            // A fresh loop with DEFAULT settings must report the parametric
            // starting balance (50) BEFORE any kill — this is the deadlock fix:
            // the player can afford the first cost-10 tower immediately.
            var fresh = new GameLoopUseCase(
                new GameLoopSettings { WinTimeSeconds = WinTime },
                new FakeTimeService(),
                new FakeSceneNavigation());

            Assert.That(fresh.Money, Is.EqualTo(50f),
                "a fresh loop must start funded with the default StartMoney (50)");
        }

        [Test]
        public void Boot_StartMoneyIsParametric_NotHardcoded() // triangulation: custom value wins
        {
            var fresh = new GameLoopUseCase(
                new GameLoopSettings { WinTimeSeconds = WinTime, StartMoney = 100f },
                new FakeTimeService(),
                new FakeSceneNavigation());

            Assert.That(fresh.Money, Is.EqualTo(100f),
                "StartMoney must come from settings, not a hardcoded constant");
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

        // -- R3 (S1 hud): RemainingTime + TimeChanged (whole-second ceiling contract) --

        [Test]
        public void RemainingTime_AtStart_EqualsWinTime() // R3: elapsed 0 of 60 → 60
        {
            _loop.NotifyConfigurationComplete();

            Assert.That(_loop.RemainingTime, Is.EqualTo(60f),
                "before any time elapses, RemainingTime must equal winTimeSeconds");
        }

        [Test]
        public void RemainingTime_WithPartialElapsed_ReturnsExactRemainder() // R3: 2.5 → 57.5 (no rounding)
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 2.5f;
            _loop.Tick();

            Assert.That(_loop.RemainingTime, Is.EqualTo(57.5f),
                "RemainingTime must be the exact float remainder (57.5), never rounded to an int");
        }

        [Test]
        public void RemainingTime_WhenElapsedReachesWinTime_ClampsToZero() // R3: elapsed == N → 0
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 1f;
            for (var i = 0; i < 60; i++) _loop.Tick(); // elapsed exactly 60 → Won

            Assert.That(_loop.RemainingTime, Is.EqualTo(0f),
                "at the win boundary RemainingTime must be exactly 0");
        }

        [Test]
        public void RemainingTime_WhenElapsedOvershootsWinTime_ClampsToZero() // R3: elapsed > N → 0 (never negative)
        {
            _loop.NotifyConfigurationComplete();
            _time.DeltaTime = 65f; // single oversized tick overshoots the 60 s window
            _loop.Tick();

            Assert.That(_loop.RemainingTime, Is.EqualTo(0f),
                "RemainingTime must clamp at 0 and never go negative (System.Math.Max)");
        }

        [Test]
        public void TimeChanged_DoesNotFire_UntilWholeSecondCeilingDecrements() // R3: 59.6 partial → silent
        {
            _loop.NotifyConfigurationComplete();
            var firedValues = new List<float>();
            _loop.TimeChanged += v => firedValues.Add(v);

            _time.DeltaTime = 0.4f;
            _loop.Tick(); // RemainingTime 59.6 → Ceiling still 60

            Assert.That(_loop.RemainingTime, Is.EqualTo(59.6f), "sanity: we are mid-second");
            Assert.That(firedValues, Is.Empty,
                "a partial-second tick (ceiling unchanged) must NOT fire TimeChanged");
        }

        [Test]
        public void TimeChanged_FiresOnce_WhenWholeSecondCeilingDecrements() // R3: 59.0 → TimeChanged(59)
        {
            _loop.NotifyConfigurationComplete();
            var firedValues = new List<float>();
            _loop.TimeChanged += v => firedValues.Add(v);

            _time.DeltaTime = 1f;
            _loop.Tick(); // RemainingTime 59.0 → Ceiling 59 (decrement!)

            Assert.That(firedValues, Is.EqualTo(new[] { 59f }),
                "the first whole-second decrement must fire TimeChanged exactly once with the new ceiling (59)");
        }

        [Test]
        public void TimeChanged_FiresOncePerWholeSecond_AcrossSeveralSeconds() // R3 triangulation: 60→59→58→57
        {
            _loop.NotifyConfigurationComplete();
            var firedValues = new List<float>();
            _loop.TimeChanged += v => firedValues.Add(v);

            _time.DeltaTime = 1f;
            for (var i = 0; i < 3; i++) _loop.Tick(); // RemainingTime 59, 58, 57

            Assert.That(firedValues, Is.EqualTo(new[] { 59f, 58f, 57f }),
                "exactly one TimeChanged per whole second, each carrying the new ceiling");
        }

        [Test]
        public void TimeChanged_DoesNotFire_OnTheTickThatWins() // R3 + D3: winning tick is silent, no fire(0)
        {
            _loop.NotifyConfigurationComplete();
            var firedValues = new List<float>();
            _loop.TimeChanged += v => firedValues.Add(v);

            _time.DeltaTime = 1f;
            for (var i = 0; i < 59; i++) _loop.Tick(); // fires 59..1 (one per whole second)
            Assert.That(firedValues, Has.Count.EqualTo(59), "sanity: seconds 60..2 elapsed → 59 events");
            Assert.That(firedValues[0], Is.EqualTo(59f), "sanity: first event is ceiling 59");
            Assert.That(firedValues[^1], Is.EqualTo(1f), "sanity: last event before the win is ceiling 1");

            _loop.Tick(); // 60th tick → RemainingTime 0 → Won WITHOUT firing

            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Won));
            Assert.That(firedValues, Has.Count.EqualTo(59),
                "the tick that transitions to Won must not fire TimeChanged");
            Assert.That(firedValues, Has.No.Member(0f),
                "TimeChanged(0) must never fire — the win tick is handled before the ceiling check (D3)");
        }

        [TestCase(GameState.Won)]
        [TestCase(GameState.Lost)]
        public void TimeChanged_Freeze_InTerminalState(GameState terminal) // R3: freeze after Won/Lost
        {
            _loop.NotifyConfigurationComplete();
            var firedValues = new List<float>();
            _loop.TimeChanged += v => firedValues.Add(v);

            _time.DeltaTime = 1f;
            if (terminal == GameState.Won)
            {
                for (var i = 0; i < 60; i++) _loop.Tick(); // Won at elapsed 60
            }
            else
            {
                for (var i = 0; i < 10; i++) _loop.Tick(); // 10 s elapse
                _loop.NotifyCastleDestroyed();             // Lost
            }
            Assert.That(_loop.CurrentState, Is.EqualTo(terminal));
            var countAtTerminal = firedValues.Count;

            _time.DeltaTime = 5f;
            _loop.Tick(); // further ticks must neither advance nor fire

            Assert.That(firedValues.Count, Is.EqualTo(countAtTerminal),
                $"after {terminal} the timer is frozen: no further TimeChanged events");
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
        public void TrySpendMoney_SufficientFunds_DeductsCost_AndFiresMoneyChanged() // E1 (5.1)
        {
            _loop.NotifyEnemyKilled(20f); // seed the ledger (R7 money path)
            var lastMoney = -1f;
            _loop.MoneyChanged += value => lastMoney = value;

            bool spent = _loop.TrySpendMoney(15f);

            Assert.That(spent, Is.True, "E1: funds suffice -> spend must succeed");
            Assert.That(_loop.Money, Is.EqualTo(5f), "E1: Money must be reduced by the cost (20 - 15)");
            Assert.That(lastMoney, Is.EqualTo(5f), "E1: MoneyChanged must fire with the new balance");
        }

        [Test]
        public void TrySpendMoney_InsufficientFunds_ReturnsFalse_LeavesMoneyAndFiresNoEvent() // E1 (5.1)
        {
            _loop.NotifyEnemyKilled(10f);
            var moneyChangedFired = false;
            _loop.MoneyChanged += _ => moneyChangedFired = true;

            bool spent = _loop.TrySpendMoney(15f);

            Assert.That(spent, Is.False, "E1: funds insufficient -> spend must fail");
            Assert.That(_loop.Money, Is.EqualTo(10f), "E1: Money must stay unchanged on rejection");
            Assert.That(moneyChangedFired, Is.False, "E1: no MoneyChanged on rejection");
        }

        [Test]
        public void TrySpendMoney_ZeroBalance_ReturnsFalse() // E1 (5.1): never negative
        {
            bool spent = _loop.TrySpendMoney(10f);

            Assert.That(spent, Is.False, "E1: zero balance cannot spend");
            Assert.That(_loop.Money, Is.EqualTo(0f), "E1: Money must never go negative");
        }

        [Test]
        public void TrySpendMoney_ExactBalance_SucceedsAndLeavesZero() // E1 triangulation: cost == balance
        {
            _loop.NotifyEnemyKilled(10f);

            bool spent = _loop.TrySpendMoney(10f);

            Assert.That(spent, Is.True, "E1: spending exactly the balance must succeed");
            Assert.That(_loop.Money, Is.EqualTo(0f), "E1: exact spend must leave zero, never negative");
        }

        [Test]
        public void TrySpendMoney_NegativeCost_ReturnsFalse_LeavesMoney() // E1 triangulation: guard cost < 0
        {
            _loop.NotifyEnemyKilled(20f);

            bool spent = _loop.TrySpendMoney(-5f);

            Assert.That(spent, Is.False, "E1: a negative cost is invalid and must be rejected");
            Assert.That(_loop.Money, Is.EqualTo(20f), "E1: invalid cost must not touch the balance");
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
