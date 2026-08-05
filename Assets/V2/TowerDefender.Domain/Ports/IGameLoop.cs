namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Write port (hexagon): driven by mediators and the bootstrapper to
    /// drive the loop. Pure contract — no UnityEngine references.
    /// </summary>
    public interface IGameLoop
    {
        void NotifyConfigurationComplete(); // Loading → Running (R1)
        void NotifyCastleDestroyed();       // Running → Lost (R4)
        void NotifyEnemyKilled(float reward);
        void ExitToMenu();                  // U3: timeScale restore (R5) + GoToMainMenu
    }
}
