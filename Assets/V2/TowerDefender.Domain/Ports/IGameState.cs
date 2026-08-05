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
        event Action<GameState> StateChanged;
        event Action<float> MoneyChanged;
    }
}
