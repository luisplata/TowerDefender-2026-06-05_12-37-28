using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.DI;
using VContainer;

namespace TowerDefender.Tests.PlayMode
{
    public sealed class TestMainMenuLifetimeScope : MainMenuLifetimeScope
    {
        /// <summary>
        /// Static override set by the test BEFORE AddComponent, so
        /// it's available during Awake() → ConfigureSceneNavigation().
        /// Cleared in [TearDown].
        /// </summary>
        public static ISceneNavigation NavigationOverride { get; set; }

        /// <summary>
        /// Override the scene navigation registration entirely — avoids
        /// VContainer conflict errors from registering ISceneNavigation twice.
        /// </summary>
        protected override void ConfigureSceneNavigation(IContainerBuilder builder)
        {
            if (NavigationOverride != null)
            {
                builder.Register<ISceneNavigation>(
                    _ => NavigationOverride,
                    Lifetime.Singleton
                );
            }
            else
            {
                // Fall back to production behavior if override is not set
                base.ConfigureSceneNavigation(builder);
            }
        }
    }
}
