using TowerDefender.Domain.Ports;

namespace TowerDefender.Tests.PlayMode
{
    /// <summary>
    /// Test double for ISceneNavigation used in the PlayMode E2E harness.
    /// Records that StartGame was requested WITHOUT loading a real scene —
    /// keeps the integration test deterministic and side-effect free.
    /// </summary>
    public sealed class FakeSceneNavigation : ISceneNavigation
    {
        public int StartGameCalls;
        public int GoToMainMenuCalls;

        public void StartGame() => StartGameCalls++;
        public void GoToMainMenu() => GoToMainMenuCalls++;
    }
}