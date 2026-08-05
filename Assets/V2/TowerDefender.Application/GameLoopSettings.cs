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
    }
}
