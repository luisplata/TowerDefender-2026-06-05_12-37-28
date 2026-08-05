using TowerDefender.Domain.Ports;

namespace TowerDefender.Tests
{
    /// <summary>
    /// Deterministic ISceneNavigation double for EditMode tests: records
    /// navigation requests without loading real scenes.
    /// </summary>
    public sealed class FakeSceneNavigation : ISceneNavigation
    {
        public int StartGameCalls { get; private set; }
        public int GoToMainMenuCalls { get; private set; }

        public void StartGame() => StartGameCalls++;
        public void GoToMainMenu() => GoToMainMenuCalls++;
    }
}
