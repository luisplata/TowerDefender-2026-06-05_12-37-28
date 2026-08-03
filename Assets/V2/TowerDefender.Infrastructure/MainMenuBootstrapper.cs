using TowerDefender.Application.UseCases;
using TowerDefender.Infrastructure.Presenters;
using TowerDefender.Infrastructure.UnityAdapters;
using TowerDefender.Infrastructure.Views;
using UnityEngine;

namespace TowerDefender.Infrastructure
{
    /// <summary>
    /// Composition root for the V2 Main Menu entry scene. Wires the loader → use-case
    /// → presenter chain and sets Time.timeScale = 1 (parity with the legacy menu,
    /// which GameOver leaves at 0). Glue — NOT presenter/view logic.
    /// </summary>
    [RequireComponent(typeof(MainMenuView))]
    public sealed class MainMenuBootstrapper : MonoBehaviour
    {
        private const string SampleSceneName = "SampleScene";
        private MainMenuPresenter _presenter;

        private void OnEnable()
        {
            Time.timeScale = 1f; // parity with legacy menu (GameOver leaves 0); glue, NOT presenter/view
            var startGame = new StartGameUseCase(new UnitySceneLoader(SampleSceneName));
            _presenter = new MainMenuPresenter(GetComponent<MainMenuView>(), startGame);
        }

        private void OnDisable() => _presenter?.Dispose();
    }
}