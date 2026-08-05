namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Clock port (R3/R5): the loop advances via DeltaTime and is the ONLY
    /// component that writes TimeScale (single timeScale authority). The
    /// Unity adapter lands in PR 1b; tests use FakeTimeService.
    /// </summary>
    public interface ITimeService
    {
        float DeltaTime { get; }
        float TimeScale { get; set; }
    }
}
