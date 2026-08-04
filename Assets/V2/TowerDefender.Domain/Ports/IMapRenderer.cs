using TowerDefender.Domain.Entities;

namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Driven port for rendering MapData into the scene.
    /// Implemented by Infrastructure (UnityTerrainRenderer).
    /// </summary>
    public interface IMapRenderer
    {
        void Render(MapData data);
    }
}
