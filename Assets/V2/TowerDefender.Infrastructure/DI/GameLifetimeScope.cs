using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.UseCases;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.DI
{
    public class GameLifetimeScope : LifetimeScope
    {
        protected override void Awake()
        {
            // A previous Game Over (CastilloMediator2D) or a leftover TimeManager
            // can leave timeScale = 0. Re-entering the scene must always start
            // at normal speed (mirrors MainMenuLifetimeScope).
            Time.timeScale = 1f;
            base.Awake();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            // Generator — singleton because FastNoiseLite is stateless
            builder.Register<IMapGenerator, FastNoiseMapGenerator>(Lifetime.Singleton);

            // Renderer — already on the scene (MapFeatures GameObject)
            builder.RegisterComponentInHierarchy<Unity2DMapRenderer>();
            builder.Register<IMapRenderer>(c => c.Resolve<Unity2DMapRenderer>(), Lifetime.Scoped);

            // Use-case — orchestrates generator + renderer
            builder.Register<IGenerateMap, GenerateMapUseCase>(Lifetime.Scoped);

            // Entry point — triggers map generation on Start()
            builder.RegisterEntryPoint<MapGenerationStarter>();
        }
    }
}
