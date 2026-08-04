using TowerDefender.Domain.Entities;
using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Driven port for generating MapData from a configuration.
    /// Implemented by Infrastructure (FastNoiseMapGenerator).
    /// </summary>
    public interface IMapGenerator
    {
        MapData Generate(MapConfig config);
    }
}
