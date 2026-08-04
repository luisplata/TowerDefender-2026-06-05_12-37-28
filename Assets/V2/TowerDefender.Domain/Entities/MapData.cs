using System.Collections.Generic;
using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Domain.Entities
{
    /// <summary>
    /// Complete generated map data: height grid, valley path, and key positions.
    /// </summary>
    public sealed class MapData
    {
        public MapConfig Config { get; }
        public float[,] Heights { get; }
        public IReadOnlyList<PathNode> Path { get; }
        public PathNode CastlePosition { get; }
        public PathNode SpawnPosition { get; }

        public MapData(
            MapConfig config,
            float[,] heights,
            IReadOnlyList<PathNode> path,
            PathNode castlePosition,
            PathNode spawnPosition)
        {
            Config = config;
            Heights = heights;
            Path = path;
            CastlePosition = castlePosition;
            SpawnPosition = spawnPosition;
        }
    }
}
