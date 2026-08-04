using NUnit.Framework;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.UnityAdapters;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for FastNoiseMapGenerator (Infrastructure layer).
    /// Verifies noise generation, spawn/castle placement, and A* valley walk.
    /// </summary>
    public class FastNoiseMapGeneratorTests
    {
        private const int DefaultWidth = 64;
        private const int DefaultHeight = 64;
        private const int DefaultSeed = 42;

        [Test]
        public void Generate_WithDefaultConfig_ReturnsMapDataWithCorrectDimensions()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, DefaultWidth, DefaultHeight);

            var result = generator.Generate(config);

            Assert.That(result, Is.Not.Null, "MapData should not be null");
            Assert.That(result.Heights.GetLength(0), Is.EqualTo(DefaultWidth), "Width dimension mismatch");
            Assert.That(result.Heights.GetLength(1), Is.EqualTo(DefaultHeight), "Height dimension mismatch");
        }

        [Test]
        public void Generate_WithDefaultConfig_AllHeightsInZeroToOneRange()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, DefaultWidth, DefaultHeight);

            var result = generator.Generate(config);

            for (int x = 0; x < DefaultWidth; x++)
            for (int z = 0; z < DefaultHeight; z++)
            {
                float h = result.Heights[x, z];
                Assert.That(h, Is.InRange(0f, 1f),
                    $"Height at ({x},{z}) = {h} is outside [0,1] range");
            }
        }

        [Test]
        public void Generate_CastlePositionIsNearCenter()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, DefaultWidth, DefaultHeight);
            int centerX = DefaultWidth / 2;
            int centerY = DefaultHeight / 2;
            int maxDist = 5; // within 5 cells of center

            var result = generator.Generate(config);

            int dx = System.Math.Abs(result.CastlePosition.X - centerX);
            int dy = System.Math.Abs(result.CastlePosition.Y - centerY);
            Assert.That(dx, Is.LessThanOrEqualTo(maxDist),
                $"Castle X={result.CastlePosition.X} too far from center X={centerX}");
            Assert.That(dy, Is.LessThanOrEqualTo(maxDist),
                $"Castle Y={result.CastlePosition.Y} too far from center Y={centerY}");
        }

        [Test]
        public void Generate_SpawnPositionIsOnEdge()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, DefaultWidth, DefaultHeight);

            var result = generator.Generate(config);

            int x = result.SpawnPosition.X;
            int y = result.SpawnPosition.Y;
            bool onEdge = x == 0 || x == DefaultWidth - 1 || y == 0 || y == DefaultHeight - 1;
            Assert.That(onEdge, Is.True,
                $"Spawn at ({x},{y}) is not on the grid edge");
        }

        [Test]
        public void Generate_PathConnectsSpawnToCastle()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, DefaultWidth, DefaultHeight);

            var result = generator.Generate(config);

            Assert.That(result.Path, Is.Not.Null, "Path should not be null");
            Assert.That(result.Path.Count, Is.GreaterThan(0), "Path should have at least one node");

            var first = result.Path[0];
            var last = result.Path[^1];

            Assert.That(first.X, Is.EqualTo(result.SpawnPosition.X),
                $"Path first node X={first.X} should match Spawn X={result.SpawnPosition.X}");
            Assert.That(first.Y, Is.EqualTo(result.SpawnPosition.Y),
                $"Path first node Y={first.Y} should match Spawn Y={result.SpawnPosition.Y}");

            Assert.That(last.X, Is.EqualTo(result.CastlePosition.X),
                $"Path last node X={last.X} should match Castle X={result.CastlePosition.X}");
            Assert.That(last.Y, Is.EqualTo(result.CastlePosition.Y),
                $"Path last node Y={last.Y} should match Castle Y={result.CastlePosition.Y}");
        }

        [Test]
        public void Generate_SameSeed_ProducesIdenticalHeights()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, DefaultWidth, DefaultHeight);

            var result1 = generator.Generate(config);
            var result2 = generator.Generate(config);

            Assert.That(result1.Heights, Is.Not.Null);
            Assert.That(result2.Heights, Is.Not.Null);
            for (int x = 0; x < DefaultWidth; x++)
            for (int z = 0; z < DefaultHeight; z++)
            {
                Assert.That(result1.Heights[x, z], Is.EqualTo(result2.Heights[x, z]),
                    $"Height mismatch at ({x},{z}) for same seed");
            }
        }

        [Test]
        public void Generate_DifferentSeed_ProducesDifferentHeights()
        {
            var generator = CreateGenerator();
            var configA = new MapConfig(1, DefaultWidth, DefaultHeight);
            var configB = new MapConfig(2, DefaultWidth, DefaultHeight);

            var resultA = generator.Generate(configA);
            var resultB = generator.Generate(configB);

            bool allEqual = true;
            for (int x = 0; x < DefaultWidth && allEqual; x++)
            for (int z = 0; z < DefaultHeight && allEqual; z++)
            {
                if (System.Math.Abs(resultA.Heights[x, z] - resultB.Heights[x, z]) > 0.0001f)
                    allEqual = false;
            }

            Assert.That(allEqual, Is.False, "Different seeds should produce different heightmaps");
        }

        [Test]
        public void Generate_AllCellsHaveWalkablePath_AtLeastOneValleyPathExists()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, DefaultWidth, DefaultHeight);

            var result = generator.Generate(config);

            // Path should have at least sqrt(w*h) nodes (a non-trivial path)
            int minPathLength = (int)System.Math.Sqrt(DefaultWidth * DefaultHeight);
            Assert.That(result.Path.Count, Is.GreaterThanOrEqualTo(minPathLength),
                $"Path length {result.Path.Count} is too short (minimum {minPathLength})");
        }

        [Test]
        public void Generate_ConfigurableGridSize_ReturnsCorrectDimensions()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, 32, 16);

            var result = generator.Generate(config);

            Assert.That(result.Heights.GetLength(0), Is.EqualTo(32));
            Assert.That(result.Heights.GetLength(1), Is.EqualTo(16));
        }

        [Test]
        public void Generate_CentersWorldCoordinates()
        {
            var generator = CreateGenerator();
            var config = new MapConfig(DefaultSeed, DefaultWidth, DefaultHeight);
            float scale = config.TerrainScale;

            var result = generator.Generate(config);

            // Path nodes must point to the CENTER of their cell, not its corner.
            Assert.That(result.Path, Is.Not.Empty, "Path should have at least one node");
            foreach (var node in result.Path)
            {
                Assert.That(node.WorldX, Is.EqualTo((node.X + 0.5f) * scale).Within(0.001f),
                    $"Path node ({node.X},{node.Y}) WorldX should be the center of its cell");
                Assert.That(node.WorldZ, Is.EqualTo((node.Y + 0.5f) * scale).Within(0.001f),
                    $"Path node ({node.X},{node.Y}) WorldZ should be the center of its cell");
            }

            Assert.That(result.CastlePosition.WorldX, Is.EqualTo((result.CastlePosition.X + 0.5f) * scale).Within(0.001f),
                "Castle WorldX should be the center of its cell");
            Assert.That(result.CastlePosition.WorldZ, Is.EqualTo((result.CastlePosition.Y + 0.5f) * scale).Within(0.001f),
                "Castle WorldZ should be the center of its cell");

            Assert.That(result.SpawnPosition.WorldX, Is.EqualTo((result.SpawnPosition.X + 0.5f) * scale).Within(0.001f),
                "Spawn WorldX should be the center of its cell");
            Assert.That(result.SpawnPosition.WorldZ, Is.EqualTo((result.SpawnPosition.Y + 0.5f) * scale).Within(0.001f),
                "Spawn WorldZ should be the center of its cell");
        }

        [Test]
        public void Generate_CentersWorldCoordinates_DifferentSeedAndScale()
        {
            // Triangulation: a different seed (different path shape) and a
            // non-default TerrainScale must still center every node.
            var generator = CreateGenerator();
            var config = new MapConfig(7, 48, 48, terrainScale: 3f);
            float scale = config.TerrainScale;

            var result = generator.Generate(config);

            Assert.That(result.Path, Is.Not.Empty, "Path should have at least one node");
            foreach (var node in result.Path)
            {
                Assert.That(node.WorldX, Is.EqualTo((node.X + 0.5f) * scale).Within(0.001f),
                    $"Path node ({node.X},{node.Y}) WorldX should be the center of its cell");
                Assert.That(node.WorldZ, Is.EqualTo((node.Y + 0.5f) * scale).Within(0.001f),
                    $"Path node ({node.X},{node.Y}) WorldZ should be the center of its cell");
            }

            Assert.That(result.CastlePosition.WorldX, Is.EqualTo((result.CastlePosition.X + 0.5f) * scale).Within(0.001f),
                "Castle WorldX should be the center of its cell");
            Assert.That(result.SpawnPosition.WorldX, Is.EqualTo((result.SpawnPosition.X + 0.5f) * scale).Within(0.001f),
                "Spawn WorldX should be the center of its cell");
        }

        private static IMapGenerator CreateGenerator()
        {
            return new FastNoiseMapGenerator();
        }
    }
}
