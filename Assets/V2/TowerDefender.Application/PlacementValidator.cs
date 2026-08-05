using TowerDefender.Domain.Ports;

namespace TowerDefender.Application
{
    /// <summary>
    /// Pure placement rule (P3): a world point is placeable only when it maps
    /// to an in-bounds grid cell that is NOT on the valley path (path cells
    /// include spawn and castle). No Unity types (Application).
    /// </summary>
    public sealed class PlacementValidator
    {
        private readonly IMapQuery _mapQuery;

        public PlacementValidator(IMapQuery mapQuery)
        {
            _mapQuery = mapQuery;
        }

        public bool CanPlace(float worldX, float worldY)
        {
            if (!_mapQuery.IsInBounds(worldX, worldY)) return false;
            return !_mapQuery.IsPathCell(_mapQuery.WorldToGrid(worldX, worldY));
        }
    }
}
