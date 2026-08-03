using TowerDefender.Domain.Ports;
using UnityEngine.SceneManagement;

namespace TowerDefender.Infrastructure.UnityAdapters
{
    /// <summary>
    /// Unity adapter for ISceneNavigation: loads a scene BY NAME via SceneManager.
    /// Infrastructure (adapter) layer — the only place SceneManager is used in this slice.
    /// </summary>
    public sealed class UnitySceneLoader : ISceneNavigation
    {
        private readonly string _sceneName;

        public UnitySceneLoader(string sceneName) => _sceneName = sceneName;

        public void StartGame() => SceneManager.LoadScene(_sceneName); // BY NAME
    }
}