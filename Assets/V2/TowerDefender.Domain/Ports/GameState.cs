namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Game-loop states (R1). Loading is pre-configuration; Running is
    /// playable; Won/Lost are terminal (the loop locks further transitions).
    /// </summary>
    public enum GameState
    {
        Loading,
        Running,
        Won,
        Lost
    }
}
