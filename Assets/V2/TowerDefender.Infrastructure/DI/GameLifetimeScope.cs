using TowerDefender.Application;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.UseCases;
using TowerDefender.Infrastructure.Config;
using TowerDefender.Infrastructure.GameLoop;
using TowerDefender.Infrastructure.Presenters;
using TowerDefender.Infrastructure.Tower2D;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.DI
{
    public class GameLifetimeScope : LifetimeScope
    {
        private const string GameSceneName = "Game";
        private const string MainMenuSceneName = "MainMenu";

        /// <summary>First V2 ScriptableObject (T1/D4) — Inspector-editable tower parameters.</summary>
        [SerializeField] private TowerConfig towerConfig;

        /// <summary>Tower2D prefab (D7) — instantiated by TowerPlacementService (slice 3).</summary>
        [SerializeField] private GameObject tower2DPrefab;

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

            // Use-case — orchestrates generator + renderer. AsSelf (D2): MapQuery's
            // ctor takes the concrete GenerateMapUseCase to read .LastGenerated (P1);
            // VContainer .As() would replace self-registration, so the concrete type
            // must be registered explicitly (same pattern as GameLoopUseCase below).
            builder.Register<GenerateMapUseCase>(Lifetime.Scoped).AsSelf().As<IGenerateMap>();

            // Map queries (P2) — pure Application IMapQuery served from the
            // persisted map (GenerateMapUseCase.LastGenerated), scoped per scene.
            builder.Register<IMapQuery, MapQuery>(Lifetime.Scoped);

            // Placement rule (P3) — validates world points against the path map.
            builder.Register<PlacementValidator>(Lifetime.Scoped);

            // Time — Unity adapter (R3/R5 single timeScale authority seam)
            builder.Register<ITimeService, UnityTimeService>(Lifetime.Singleton);

            // Settings — parametric survival timer (Q2: 60s default)
            ConfigureGameLoopSettings(builder);

            // Tower configuration (T1/D4) — first V2 ScriptableObject. Registered
            // as an instance so TowerMediator2D [Inject] TowerConfig resolves;
            // overrideable by test subclasses with an in-memory SO.
            ConfigureTowerConfig(builder);

            // Game loop core — concrete use-case registered under both ports AND
            // as itself (AsSelf): GameLoopService's ctor takes the concrete type
            // to delegate Tick() (VContainer .As() replaces self-registration).
            builder.Register<GameLoopUseCase>(Lifetime.Scoped).AsSelf().As<IGameLoop, IGameState>();

            // Tower placement (P4/D7) — validates, spends the TowerConfig cost
            // (E2, slice 5) and instantiates the serialized Tower2D prefab.
            // IGameLoop + TowerConfig resolve from the container (both registered).
            builder.Register<TowerPlacementService>(Lifetime.Scoped)
                .WithParameter("tower2DPrefab", ResolveTowerPrefab());

            // Placement input (P5/D8) — click-catcher on the screen-container.
            // The scene camera must be resolvable for ScreenToWorldPoint. Built
            // via callback (GameEndPresenter precedent); wires lazily once the
            // UIDocument root exists (retried on StateChanged, first frame).
            builder.RegisterComponentInHierarchy<Camera>();
            builder.Register<PlacementClickCatcher>(Lifetime.Scoped);
            builder.RegisterBuildCallback(resolver => resolver.Resolve<PlacementClickCatcher>());

            // Scene navigation (U3) — overrideable by test subclasses (MainMenu pattern)
            ConfigureSceneNavigation(builder);

            // Entry points — Tick hook (GameLoopService) + boot orchestration
            // (GameBootstrapper: mapgen → NotifyConfigurationComplete, R2)
            builder.RegisterEntryPoint<GameLoopService>();
            builder.RegisterEntryPoint<GameBootstrapper>();

            // UI gating (R2) — presenter subscribes to IGameState and reveals
            // the screen-container once the loop reaches Running.
            builder.RegisterComponentInHierarchy<UIDocument>();
            builder.Register<GameEndPresenter>(Lifetime.Scoped);
            builder.RegisterBuildCallback(resolver => resolver.Resolve<GameEndPresenter>());

            // HUD (H4–H7, D4) — subscribes IGameState + the renderer's Castillo
            // seam. ZERO new registrations: IGameState, Unity2DMapRenderer and
            // UIDocument are all registered above (GameEndPresenter precedent).
            builder.Register<HudPresenter>(Lifetime.Scoped);
            builder.RegisterBuildCallback(resolver => resolver.Resolve<HudPresenter>());
        }

        /// <summary>
        /// Configures ISceneNavigation (U3). Override in a test scope subclass
        /// to inject a fake instead of the real UnitySceneLoader (MainMenu pattern).
        /// </summary>
        protected virtual void ConfigureSceneNavigation(IContainerBuilder builder)
        {
            builder.Register<ISceneNavigation>(
                _ => new UnitySceneLoader(GameSceneName, MainMenuSceneName),
                Lifetime.Singleton
            );
        }

        /// <summary>
        /// The Tower2D prefab used by TowerPlacementService (D7). Override in a
        /// test scope subclass to inject the prefab read from the production
        /// scope — a test scope is AddComponent'd onto the scene scope, so its
        /// serialized fields are empty and must be supplied by the test (E2).
        /// </summary>
        protected virtual GameObject ResolveTowerPrefab() => tower2DPrefab;

        /// <summary>
        /// Configures the survival timer (Q2: 60s default). Override in a test
        /// scope subclass to shorten winTimeSeconds so a WIN is reachable in-test.
        /// StartMoney (default 50) funds the first towers — economy hotfix.
        /// </summary>
        protected virtual void ConfigureGameLoopSettings(IContainerBuilder builder)
        {
            builder.RegisterInstance(new GameLoopSettings { WinTimeSeconds = 60f, StartMoney = 50f });
        }

        /// <summary>
        /// Registers the serialized TowerConfig asset (T1/D4). Override in a test
        /// scope subclass to inject an in-memory TowerConfig (cost/range overrides).
        /// The runtime chain (TowerPlacementService + TowerMediator2D) requires a
        /// TowerConfig unconditionally, so an unassigned serialized field falls
        /// back to the user-confirmed defaults instead of breaking the scope build
        /// (E2E caught the latent VContainerException — precedent game-loop PR 2).
        /// </summary>
        protected virtual void ConfigureTowerConfig(IContainerBuilder builder)
        {
            if (towerConfig != null)
            {
                builder.RegisterInstance(towerConfig);
                return;
            }
            var defaults = ScriptableObject.CreateInstance<TowerConfig>();
            defaults.Cost = 10f;
            defaults.Range = 3f;
            defaults.Damage = 1f;
            defaults.FireRate = 1f;
            defaults.ProjectileSpeed = 8f;
            builder.RegisterInstance(defaults);
        }
    }
}
