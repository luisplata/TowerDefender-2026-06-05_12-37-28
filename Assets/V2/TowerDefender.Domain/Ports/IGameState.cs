using System;

namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Read port (hexagon): exposes loop state and money to presenters and
    /// services. Pure contract — no UnityEngine references (Domain asmdef is
    /// noEngineReferences:true).
    /// </summary>
    public interface IGameState
    {
        GameState CurrentState { get; }
        float Money { get; }
        /// <summary>Seconds left in the survival window (winTime − elapsed, clamped ≥ 0). Exact float — no rounding.</summary>
        float RemainingTime { get; }
        event Action<GameState> StateChanged;
        event Action<float> MoneyChanged;
        /// <summary>
        /// Fired from Tick only when the whole-second Ceiling(RemainingTime)
        /// decrements (D2). Value = the NEW ceiling. Never fires on partial
        /// ticks or after Won/Lost (D3).
        /// </summary>
        event Action<float> TimeChanged;
    }
}
