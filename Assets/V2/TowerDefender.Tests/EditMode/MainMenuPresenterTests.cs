using System;
using NUnit.Framework;
using TowerDefender.Domain.UseCases;
using TowerDefender.Infrastructure.Presenters;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode test for MainMenuPresenter (Infrastructure glue layer).
    /// Proves the presenter binds the menu view's StartedClicked event to
    /// the IStartGame use-case, and that Dispose stops forwarding.
    /// Pure glue — no SceneManager, no timeScale.
    /// </summary>
    public class MainMenuPresenterTests
    {
        [Test]
        public void StartClicked_WithFakeViewAndFakeUseCase_ExecutesUseCaseOnce()
        {
            var view = new FakeMainMenuView();
            var startGame = new FakeStartGame();
            var presenter = new MainMenuPresenter(view, startGame);

            view.RaiseStartedClicked();

            Assert.That(startGame.ExecuteCallCount, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_StopsForwardingViewEvents()
        {
            var view = new FakeMainMenuView();
            var startGame = new FakeStartGame();
            var presenter = new MainMenuPresenter(view, startGame);

            presenter.Dispose();
            view.RaiseStartedClicked();

            Assert.That(startGame.ExecuteCallCount, Is.EqualTo(0));
        }

        /// <summary>Fake IMainMenuView that can raise its StartedClicked event on demand.</summary>
        private sealed class FakeMainMenuView : IMainMenuView
        {
            public event Action StartedClicked;

            public void RaiseStartedClicked()
            {
                StartedClicked?.Invoke();
            }
        }

        /// <summary>Fake IStartGame counting Execute calls.</summary>
        private sealed class FakeStartGame : IStartGame
        {
            public int ExecuteCallCount { get; private set; }

            public void Execute()
            {
                ExecuteCallCount++;
            }
        }
    }
}