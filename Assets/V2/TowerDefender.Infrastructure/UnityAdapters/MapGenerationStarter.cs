using TowerDefender.Domain.UseCases;
using TowerDefender.Domain.ValueObjects;
using VContainer;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.UnityAdapters
{
    /// <summary>
    /// VContainer entry point that triggers map generation on scene start.
    /// Calls IGenerateMap.Execute() with the configured MapConfig.
    /// </summary>
    public sealed class MapGenerationStarter : IStartable
    {
        private readonly IGenerateMap _generateMap;

        public MapGenerationStarter(IGenerateMap generateMap)
        {
            _generateMap = generateMap;
        }

        void IStartable.Start()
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
        }
    }
}
