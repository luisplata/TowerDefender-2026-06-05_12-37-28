using System;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Application
{
    /// <summary>
    /// Pure Application implementation of IMapQuery (P2): serves path queries
    /// and world→grid mapping from the persisted map held by
    /// GenerateMapUseCase.LastGenerated (P1). Reads lazily on every query so a
    /// regeneration is reflected immediately — no Unity types (Application).
    /// </summary>
    public sealed class MapQuery : IMapQuery
    {
        private readonly GenerateMapUseCase _useCase;

        public MapQuery(GenerateMapUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>The persisted snapshot; null until the map has been generated once.</summary>
        private MapData Data => _useCase.LastGenerated;

        public float TerrainScale => Data?.Config.TerrainScale ?? 1f;

        public bool IsPathCell(GridCoord cell)
        {
            var data = Data;
            if (data == null) return false;

            foreach (var node in data.Path)
                if (node.X == cell.X && node.Y == cell.Y)
                    return true;
            return false;
        }

        public GridCoord WorldToGrid(float worldX, float worldY)
        {
            var data = Data;
            if (data == null) return new GridCoord(0, 0);

            int gridX = (int)Math.Floor(worldX / data.Config.TerrainScale);
            int gridY = (int)Math.Floor(worldY / data.Config.TerrainScale);
            gridX = Math.Clamp(gridX, 0, data.Config.Width - 1);
            gridY = Math.Clamp(gridY, 0, data.Config.Height - 1);
            return new GridCoord(gridX, gridY);
        }

        public bool IsInBounds(float worldX, float worldY)
        {
            var data = Data;
            if (data == null) return false;

            float scale = data.Config.TerrainScale;
            return worldX >= 0f && worldX < data.Config.Width * scale
                && worldY >= 0f && worldY < data.Config.Height * scale;
        }
    }
}
