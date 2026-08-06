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
        /// <summary>
        /// E1 (5.2): true when funds suffice — deducts cost and fires MoneyChanged;
        /// false (Money unchanged, no event) when cost &lt; 0 or the balance is short.
        /// Money never goes negative.
        /// </summary>
        bool TrySpendMoney(float cost);
    }
}
