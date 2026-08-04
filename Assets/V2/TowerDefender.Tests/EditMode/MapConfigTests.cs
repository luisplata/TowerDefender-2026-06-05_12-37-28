using NUnit.Framework;
using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for MapConfig value object.
    /// Verifies constructor assigns values correctly and defaults apply.
    /// </summary>
    public class MapConfigTests
    {
        [Test]
        public void Constructor_WithRequiredParams_AssignsValues()
        {
            var config = new MapConfig(seed: 42, width: 32, height: 16);

            Assert.That(config.Seed, Is.EqualTo(42));
            Assert.That(config.Width, Is.EqualTo(32));
            Assert.That(config.Height, Is.EqualTo(16));
        }

        [Test]
        public void Constructor_WithDefaults_AppliesNoiseDefaults()
        {
            var config = new MapConfig(seed: 0, width: 64, height: 64);

            Assert.That(config.NoiseScale, Is.EqualTo(0.05f));
            Assert.That(config.Octaves, Is.EqualTo(4));
            Assert.That(config.Persistence, Is.EqualTo(0.5f));
            Assert.That(config.Lacunarity, Is.EqualTo(2f));
            Assert.That(config.TerrainScale, Is.EqualTo(2f));
        }

        [Test]
        public void Constructor_WithExplicitParams_OverridesDefaults()
        {
            var config = new MapConfig(
                seed: 99, width: 128, height: 128,
                noiseScale: 0.1f, octaves: 6, persistence: 0.6f,
                lacunarity: 2.5f, terrainScale: 5f);

            Assert.That(config.NoiseScale, Is.EqualTo(0.1f));
            Assert.That(config.Octaves, Is.EqualTo(6));
            Assert.That(config.Persistence, Is.EqualTo(0.6f));
            Assert.That(config.Lacunarity, Is.EqualTo(2.5f));
            Assert.That(config.TerrainScale, Is.EqualTo(5f));
        }

        [Test]
        public void Constructor_PropertiesAreReadOnly()
        {
            var config = new MapConfig(seed: 7, width: 16, height: 16);

            // Verify — compile-time enforcement plus runtime check
            Assert.That(config.GetType().GetProperty(nameof(MapConfig.Seed))!.CanWrite, Is.False);
            Assert.That(config.GetType().GetProperty(nameof(MapConfig.Width))!.CanWrite, Is.False);
            Assert.That(config.GetType().GetProperty(nameof(MapConfig.Height))!.CanWrite, Is.False);
        }
    }
}
