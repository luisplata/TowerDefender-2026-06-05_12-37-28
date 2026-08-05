using TowerDefender.Domain.Ports;

namespace TowerDefender.Tests
{
    /// <summary>
    /// Deterministic ITimeService double (spec R3/R5). DeltaTime is set
    /// manually per tick; TimeScale records the loop's writes so tests can
    /// assert the single timeScale authority (the loop is the only mutator).
    /// </summary>
    public sealed class FakeTimeService : ITimeService
    {
        public float DeltaTime { get; set; }
        public float TimeScale { get; set; }
    }
}
