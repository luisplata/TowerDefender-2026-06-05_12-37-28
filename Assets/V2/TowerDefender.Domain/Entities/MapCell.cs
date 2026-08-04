using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Domain.Entities
{
    /// <summary>
    /// A single cell in the map grid with height, biome classification,
    /// and walkability derived from its biome.
    /// </summary>
    public readonly struct MapCell
    {
        public float Height { get; }
        public BiomeType Biome { get; }
        public bool IsWalkable { get; }

        public MapCell(float height)
        {
            Height = height;
            Biome = ClassifyBiome(height);
            IsWalkable = Biome is BiomeType.Sand or BiomeType.Grassland or BiomeType.Forest;
        }

        private static BiomeType ClassifyBiome(float height)
        {
            if (height < 0.16f) return BiomeType.DeepWater;
            if (height < 0.25f) return BiomeType.ShallowWater;
            if (height < 0.35f) return BiomeType.Sand;
            if (height < 0.55f) return BiomeType.Grassland;
            if (height < 0.70f) return BiomeType.Forest;
            if (height < 0.84f) return BiomeType.Mountain;
            return BiomeType.Peak;
        }
    }
}
