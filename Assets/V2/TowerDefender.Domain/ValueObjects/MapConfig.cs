namespace TowerDefender.Domain.ValueObjects
{
    /// <summary>
    /// Configuration for procedural map generation.
    /// All parameters have safe defaults except seed, width, and height
    /// which are required.
    /// </summary>
    public sealed class MapConfig
    {
        public int Seed { get; }
        public int Width { get; }
        public int Height { get; }
        public float NoiseScale { get; }
        public int Octaves { get; }
        public float Persistence { get; }
        public float Lacunarity { get; }
        public float TerrainScale { get; }

        public MapConfig(
            int seed,
            int width,
            int height,
            float noiseScale = 0.05f,
            int octaves = 4,
            float persistence = 0.5f,
            float lacunarity = 2f,
            float terrainScale = 2f)
        {
            Seed = seed;
            Width = width;
            Height = height;
            NoiseScale = noiseScale;
            Octaves = octaves;
            Persistence = persistence;
            Lacunarity = lacunarity;
            TerrainScale = terrainScale;
        }
    }
}
