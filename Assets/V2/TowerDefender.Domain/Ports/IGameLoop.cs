namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Write port (hexagon): driven by mediators and the bootstrapper to
    /// drive the loop. Pure contract — no UnityEngine references.
    /// ExitToMenu() lands with PR 2 / U3 (needs ISceneNavigation.GoToMainMenu).
    /// </summary>
    public interface IGameLoop
    {
        void NotifyConfigurationComplete(); // Loading → Running (R1)
        void NotifyCastleDestroyed();       // Running → Lost (R4)
        void NotifyEnemyKilled(float reward);
    }
}
