using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Config;
using TowerDefender.Infrastructure.DI;
using UnityEngine;
using VContainer;

namespace TowerDefender.Tests.PlayMode
{
    /// <summary>
    /// Game scope used by the PlayMode E2E (PR 2, 4.5): swaps ISceneNavigation
    /// for a fake and shortens the survival timer (Q2) so a WIN can be reached
    /// in-test. Static overrides must be set BEFORE AddComponent — they are read
    /// during Awake() → Configure().
    /// </summary>
    public sealed class TestGameLifetimeScope : GameLifetimeScope
    {
        public static ISceneNavigation NavigationOverride { get; set; }
        public static float? WinTimeSecondsOverride { get; set; }
        public static float? StartMoneyOverride { get; set; }
        public static TowerConfig TowerConfigOverride { get; set; }
        public static GameObject Tower2DPrefabOverride { get; set; }

        protected override void ConfigureSceneNavigation(IContainerBuilder builder)
        {
            if (NavigationOverride != null)
            {
                builder.Register<ISceneNavigation>(_ => NavigationOverride, Lifetime.Singleton);
            }
            else
            {
                base.ConfigureSceneNavigation(builder);
            }
        }

        protected override void ConfigureGameLoopSettings(IContainerBuilder builder)
        {
            // WinTimeSeconds defaults to 60 (base) unless overridden; StartMoney
            // keeps the GameLoopSettings default (50) unless a test pins it (the
            // insufficient-funds E2E needs a 0 baseline).
            var settings = new GameLoopSettings { WinTimeSeconds = WinTimeSecondsOverride ?? 60f };
            if (StartMoneyOverride.HasValue) settings.StartMoney = StartMoneyOverride.Value;
            builder.RegisterInstance(settings);
        }

        protected override void ConfigureTowerConfig(IContainerBuilder builder)
        {
            if (TowerConfigOverride != null)
            {
                builder.RegisterInstance(TowerConfigOverride);
            }
            else
            {
                base.ConfigureTowerConfig(builder);
            }
        }

        // A test scope is AddComponent'd onto the scene scope, so its serialized
        // fields are empty — the E2E supplies the real Tower2D prefab statically
        // (read from the production scope before AddComponent).
        protected override GameObject ResolveTowerPrefab() =>
            Tower2DPrefabOverride != null ? Tower2DPrefabOverride : base.ResolveTowerPrefab();
    }
}
