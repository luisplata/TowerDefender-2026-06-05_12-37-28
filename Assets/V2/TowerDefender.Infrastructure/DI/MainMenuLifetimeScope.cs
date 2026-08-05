using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.UseCases;
using TowerDefender.Infrastructure.Presenters;
using TowerDefender.Infrastructure.UnityAdapters;
using TowerDefender.Infrastructure.Views;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.DI
{
    public class MainMenuLifetimeScope : LifetimeScope
    {
        private const string SampleSceneName = "Game";
        private const string MainMenuSceneName = "MainMenu";

        protected override void Awake()
        {
            Time.timeScale = 1f;
            base.Awake();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            // View
            builder.RegisterComponentInHierarchy<MainMenuView>()
                   .AsImplementedInterfaces();

            // Presenter
            builder.Register<MainMenuPresenter>(Lifetime.Scoped);
            builder.RegisterBuildCallback(resolver => resolver.Resolve<MainMenuPresenter>());

            // Use-case chain
            builder.Register<IStartGame, StartGameUseCase>(Lifetime.Scoped);

            // Scene navigation — overrideable by test subclasses
            ConfigureSceneNavigation(builder);

            // Test override hook
            ConfigureTestRegistrations(builder);
        }

        /// <summary>
        /// Configures ISceneNavigation. Override in TestMainMenuLifetimeScope
        /// to inject a fake instead of the real UnitySceneLoader.
        /// </summary>
        protected virtual void ConfigureSceneNavigation(IContainerBuilder builder)
        {
            builder.Register<ISceneNavigation>(
                _ => new UnitySceneLoader(SampleSceneName, MainMenuSceneName),
                Lifetime.Singleton
            );
        }

        protected virtual void ConfigureTestRegistrations(IContainerBuilder builder) { }
    }
}
