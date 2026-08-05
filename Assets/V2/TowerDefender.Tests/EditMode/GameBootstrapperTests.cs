using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.UseCases;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.GameLoop;

namespace TowerDefender.Tests
{
    /// <summary>PR 1b 2.2+2.6 — GameBootstrapper (IStartable): mapgen → NotifyConfigurationComplete.</summary>
    public class GameBootstrapperTests
    {
        private FakeTimeService _time;
        private FakeSceneNavigation _navigation;
        private GameLoopUseCase _loop;
        private RecordingMapGenerator _mapGen;

        [SetUp]
        public void SetUp()
        {
            _time = new FakeTimeService { DeltaTime = 0f };
            _navigation = new FakeSceneNavigation();
            _loop = new GameLoopUseCase(new GameLoopSettings { WinTimeSeconds = 60f }, _time, _navigation);
            _mapGen = new RecordingMapGenerator(_loop);
        }

        [Test]
        public void Start_GeneratesMap_ThenTransitionsToRunning() // 2.6 orchestration
        {
            var bootstrapper = new GameBootstrapper(_mapGen, _loop);
            bootstrapper.Start();

            Assert.That(_mapGen.ExecuteCount, Is.EqualTo(1), "Bootstrapper must trigger map generation once");
            Assert.That(_mapGen.LastConfig, Is.Not.Null, "Map generation must receive a MapConfig");
            Assert.That(_mapGen.LastConfig.Seed, Is.EqualTo(42));
            Assert.That(_mapGen.LastConfig.Width, Is.EqualTo(64), "Bootstrapper owns the tuned 64x64 config");
            Assert.That(_mapGen.LastConfig.Height, Is.EqualTo(64));
            Assert.That(_mapGen.SawStateDuringExecute, Is.EqualTo(GameState.Loading),
                "Map generation must run while the loop is still Loading (before config-complete)");
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Running),
                "After mapgen the loop must transition Loading → Running (R2 gating released)");
        }

        /// <summary>Recording fake — proves config passthrough, call count, and ordering.</summary>
        private sealed class RecordingMapGenerator : IGenerateMap
        {
            private readonly IGameState _stateProbe;
            public RecordingMapGenerator(IGameState stateProbe) => _stateProbe = stateProbe;
            public int ExecuteCount { get; private set; }
            public MapConfig LastConfig { get; private set; }
            public GameState SawStateDuringExecute { get; private set; }

            public void Execute(MapConfig config)
            {
                ExecuteCount++;
                LastConfig = config;
                SawStateDuringExecute = _stateProbe.CurrentState;
            }
        }
    }
}
