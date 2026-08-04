using NUnit.Framework;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for MapCell struct and BiomeType enum classification.
    /// </summary>
    public class MapCellTests
    {
        // ── Biome classification from height ──────────────────────────────────

        [Test]
        public void Biome_Height0_ReturnsDeepWater()
        {
            var cell = new MapCell(height: 0f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.DeepWater));
            Assert.That(cell.Height, Is.EqualTo(0f));
        }

        [Test]
        public void Biome_HeightBelow0p16_ReturnsDeepWater()
        {
            var cell = new MapCell(height: 0.15f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.DeepWater));
        }

        [Test]
        public void Biome_Height0p16_ReturnsShallowWater()
        {
            var cell = new MapCell(height: 0.16f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.ShallowWater));
        }

        [Test]
        public void Biome_Height0p24_ReturnsShallowWater()
        {
            var cell = new MapCell(height: 0.24f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.ShallowWater));
        }

        [Test]
        public void Biome_Height0p25_ReturnsSand()
        {
            var cell = new MapCell(height: 0.25f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Sand));
        }

        [Test]
        public void Biome_Height0p34_ReturnsSand()
        {
            var cell = new MapCell(height: 0.34f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Sand));
        }

        [Test]
        public void Biome_Height0p35_ReturnsGrassland()
        {
            var cell = new MapCell(height: 0.35f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Grassland));
        }

        [Test]
        public void Biome_Height0p54_ReturnsGrassland()
        {
            var cell = new MapCell(height: 0.54f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Grassland));
        }

        [Test]
        public void Biome_Height0p55_ReturnsForest()
        {
            var cell = new MapCell(height: 0.55f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Forest));
        }

        [Test]
        public void Biome_Height0p69_ReturnsForest()
        {
            var cell = new MapCell(height: 0.69f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Forest));
        }

        [Test]
        public void Biome_Height0p70_ReturnsMountain()
        {
            var cell = new MapCell(height: 0.70f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Mountain));
        }

        [Test]
        public void Biome_Height0p83_ReturnsMountain()
        {
            var cell = new MapCell(height: 0.83f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Mountain));
        }

        [Test]
        public void Biome_Height0p84_ReturnsPeak()
        {
            var cell = new MapCell(height: 0.84f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Peak));
        }

        [Test]
        public void Biome_Height1p0_ReturnsPeak()
        {
            var cell = new MapCell(height: 1f);
            Assert.That(cell.Biome, Is.EqualTo(BiomeType.Peak));
        }

        // ── Walkable cells ────────────────────────────────────────────────────

        [Test]
        public void IsWalkable_DeepWater_ReturnsFalse()
        {
            var cell = new MapCell(0.1f);
            Assert.That(cell.IsWalkable, Is.False);
        }

        [Test]
        public void IsWalkable_ShallowWater_ReturnsFalse()
        {
            var cell = new MapCell(0.2f);
            Assert.That(cell.IsWalkable, Is.False);
        }

        [Test]
        public void IsWalkable_Sand_ReturnsTrue()
        {
            var cell = new MapCell(0.3f);
            Assert.That(cell.IsWalkable, Is.True);
        }

        [Test]
        public void IsWalkable_Grassland_ReturnsTrue()
        {
            var cell = new MapCell(0.4f);
            Assert.That(cell.IsWalkable, Is.True);
        }

        [Test]
        public void IsWalkable_Forest_ReturnsTrue()
        {
            var cell = new MapCell(0.6f);
            Assert.That(cell.IsWalkable, Is.True);
        }

        [Test]
        public void IsWalkable_Mountain_ReturnsFalse()
        {
            var cell = new MapCell(0.75f);
            Assert.That(cell.IsWalkable, Is.False);
        }

        [Test]
        public void IsWalkable_Peak_ReturnsFalse()
        {
            var cell = new MapCell(0.9f);
            Assert.That(cell.IsWalkable, Is.False);
        }
    }
}
