namespace TowerDefender.Application
{
    /// <summary>
    /// Parametric survival-timer configuration (R3). WinTimeSeconds is the
    /// seam tests override; default 60f per task resolution (Q2). Wired from
    /// GameLifetimeScope in PR 1b.
    /// </summary>
    public sealed class GameLoopSettings
    {
        public float WinTimeSeconds = 60f;

        /// <summary>
        /// Starting money balance for a fresh game (economy hotfix). The tower
        /// economy deadlocked because the game booted with 0 and towers cost 10
        /// with money earned only by tower kills — impossible to place the first
        /// tower. Default 50 so the player can afford the first towers.
        /// </summary>
        public float StartMoney = 50f;
    }
}
