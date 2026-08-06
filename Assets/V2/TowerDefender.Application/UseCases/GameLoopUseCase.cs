using System;
using TowerDefender.Domain.Ports;

namespace TowerDefender.Application.UseCases
{
    /// <summary>
    /// Pure game-loop core (R1/R3/R4/R5). Owns the state machine, the
    /// survival timer and the money ledger; it is the only component that
    /// writes ITimeService.TimeScale (single timeScale authority). No
    /// UnityEngine dependency — fully testable EditMode with a fake clock.
    /// </summary>
    public sealed class GameLoopUseCase : IGameLoop, IGameState
    {
        private readonly ITimeService _timeService;
        private readonly ISceneNavigation _sceneNavigation;
        private readonly float _winTimeSeconds;
        private float _elapsedSeconds;
        private int _lastCeiling;
        private GameState _state = GameState.Loading;
        private float _money;

        public GameLoopUseCase(
            GameLoopSettings settings,
            ITimeService timeService,
            ISceneNavigation sceneNavigation)
        {
            _winTimeSeconds = settings.WinTimeSeconds;
            _money = settings.StartMoney; // hotfix: parametric starting balance (default 50)
            _timeService = timeService;
            _sceneNavigation = sceneNavigation;
            // D3: seed with the start ceiling (winTime) so the first whole-second
            // decrement (60 → 59) is the first TimeChanged, never a spurious fire(60).
            _lastCeiling = (int)Math.Ceiling(_winTimeSeconds);
        }

        // -- IGameState (read port) --

        public GameState CurrentState => _state;

        public float Money => _money;

        /// <summary>R3 (S1): exact remaining seconds, clamped ≥ 0 via System.Math (no Mathf — Domain is noEngineReferences).</summary>
        public float RemainingTime => Math.Max(0f, _winTimeSeconds - _elapsedSeconds);

        public event Action<GameState> StateChanged;

        public event Action<float> MoneyChanged;

        /// <summary>R3 (S1): carries the NEW whole-second ceiling, only on decrement (D2/D3).</summary>
        public event Action<float> TimeChanged;

        // -- IGameLoop (write port) --

        public void NotifyConfigurationComplete()
        {
            if (_state != GameState.Loading) return;
            EnterState(GameState.Running);
        }

        public void NotifyCastleDestroyed()
        {
            if (_state != GameState.Running) return;
            EnterState(GameState.Lost);
        }

        public void NotifyEnemyKilled(float reward)
        {
            _money += reward;
            MoneyChanged?.Invoke(_money);
        }

        public void ExitToMenu() // U3 (4.1): restore speed, then navigate — loop stays the timeScale authority
        {
            _timeService.TimeScale = 1f; // R5 — only the loop restores the global speed
            _sceneNavigation.GoToMainMenu();
        }

        public bool TrySpendMoney(float cost) // E1 (5.2, D9): spend completes the economy contract
        {
            if (cost < 0f || _money < cost) return false; // invalid or short balance → no-op
            _money -= cost;                                // deduct; never negative (guarded above)
            MoneyChanged?.Invoke(_money);
            return true;
        }

        // -- loop driver (called by GameLoopService.Tick in PR 1b) --

        public void Tick()
        {
            if (_state != GameState.Running) return;
            _elapsedSeconds += _timeService.DeltaTime;
            // D3: the winning tick must NOT fire TimeChanged (no spurious fire(0)) —
            // handle Won BEFORE the ceiling check and exit early.
            if (_elapsedSeconds >= _winTimeSeconds) { EnterState(GameState.Won); return; }
            int ceiling = (int)Math.Ceiling(RemainingTime);
            if (ceiling != _lastCeiling) // D2: fire only on whole-second decrement, value = new ceiling
            {
                _lastCeiling = ceiling;
                TimeChanged?.Invoke(ceiling);
            }
        }

        private void EnterState(GameState next)
        {
            _state = next;
            // Single timeScale authority (R5): Running unpauses, terminal pauses.
            _timeService.TimeScale = next == GameState.Running ? 1f : 0f;
            StateChanged?.Invoke(_state);
        }
    }
}
