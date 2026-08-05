using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Config;
using TowerDefender.Infrastructure.DI;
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
        public static TowerConfig TowerConfigOverride { get; set; }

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
            if (WinTimeSecondsOverride.HasValue)
            {
                builder.RegisterInstance(new GameLoopSettings { WinTimeSeconds = WinTimeSecondsOverride.Value });
            }
            else
            {
                base.ConfigureGameLoopSettings(builder);
            }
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
    }
}
