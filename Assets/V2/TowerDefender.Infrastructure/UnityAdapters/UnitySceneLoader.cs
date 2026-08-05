using TowerDefender.Domain.Ports;
using UnityEngine.SceneManagement;

namespace TowerDefender.Infrastructure.UnityAdapters
{
    /// <summary>
    /// Unity adapter for ISceneNavigation: loads scenes BY NAME via SceneManager.
    /// Infrastructure (adapter) layer — the only place SceneManager is used in this slice.
    /// Two scene names: the game scene (StartGame) and the main menu (GoToMainMenu, U3).
    /// </summary>
    public sealed class UnitySceneLoader : ISceneNavigation
    {
        private readonly string _gameSceneName;
        private readonly string _mainMenuSceneName;

        public UnitySceneLoader(string gameSceneName, string mainMenuSceneName)
        {
            _gameSceneName = gameSceneName;
            _mainMenuSceneName = mainMenuSceneName;
        }

        public void StartGame() => SceneManager.LoadScene(_gameSceneName);       // BY NAME
        public void GoToMainMenu() => SceneManager.LoadScene(_mainMenuSceneName); // BY NAME (U3)
    }
}
