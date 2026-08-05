using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Driving port for runtime map queries (P2): answers whether a grid cell is
    /// on the persisted valley path and converts world points to grid cells via
    /// the inverse terrain scale. Engine-free (Domain asmdef
    /// noEngineReferences:true — zero UnityEngine types).
    /// </summary>
    public interface IMapQuery
    {
        /// <summary>True when the given grid cell is on the generated path (incl. spawn/castle).</summary>
        bool IsPathCell(GridCoord cell);

        /// <summary>
        /// Maps a world point to a grid cell: grid = floor(world / TerrainScale),
        /// clamped to map bounds so out-of-bounds points never throw (P2).
        /// </summary>
        GridCoord WorldToGrid(float worldX, float worldY);

        /// <summary>Raw bounds check BEFORE clamping — false for out-of-bounds points (P3).</summary>
        bool IsInBounds(float worldX, float worldY);

        /// <summary>World units per grid cell, from the persisted map config (used for snapping).</summary>
        float TerrainScale { get; }
    }
}
