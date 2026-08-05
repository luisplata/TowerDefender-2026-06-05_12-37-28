using TowerDefender.Domain.Ports;
using TowerDefender.Domain.UseCases;
using TowerDefender.Domain.ValueObjects;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.GameLoop
{
    /// <summary>
    /// Single IStartable entry point for Game (2.2, D7): replaces MapGenerationStarter —
    /// generates the map, THEN notifies configuration complete (Loading → Running, R2).
    /// Public Start() (implicit interface impl) for EditMode testability.
    /// </summary>
    public sealed class GameBootstrapper : IStartable
    {
        private readonly IGenerateMap _generateMap;
        private readonly IGameLoop _gameLoop;

        public GameBootstrapper(IGenerateMap generateMap, IGameLoop gameLoop)
        {
            _generateMap = generateMap;
            _gameLoop = gameLoop;
        }

        public void Start()
        {
            var config = new MapConfig(
                seed: 42,
                width: 64,
                height: 64,
                noiseScale: 0.05f,
                octaves: 4,
                persistence: 0.5f,
                lacunarity: 2f,
                terrainScale: 2f
            );
            _generateMap.Execute(config);
            _gameLoop.NotifyConfigurationComplete();
        }
    }
}
