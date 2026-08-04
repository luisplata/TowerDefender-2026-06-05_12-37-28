using System;
using TowerDefender.Domain.UseCases;
using VContainer;

namespace TowerDefender.Infrastructure.Presenters
{
    /// <summary>
    /// Glue between the menu view and the IStartGame use-case. Subscribes to the
    /// view's StartedClicked and forwards to the use-case. Dispose() unsubscribes.
    /// Pure logic — no SceneManager, no timeScale (spec: only the Bootstrapper sets timeScale).
    /// </summary>
    public sealed class MainMenuPresenter
    {
        private readonly IMainMenuView _view;
        private readonly IStartGame _startGame;

        [Inject]
        public MainMenuPresenter(IMainMenuView view, IStartGame startGame)
        {
            _view = view;
            _startGame = startGame;
            _view.StartedClicked += OnStartedClicked; // subscribe in ctor (spec: "subscribes to view")
        }

        public void Dispose() => _view.StartedClicked -= OnStartedClicked;

        private void OnStartedClicked() => _startGame.Execute(); // no SceneManager/timeScale here
    }
}