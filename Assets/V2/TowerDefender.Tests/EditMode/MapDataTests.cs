using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for MapData entity and PathNode struct.
    /// </summary>
    public class MapDataTests
    {
        private static MapConfig DefaultConfig => new(seed: 0, width: 64, height: 64);

        [Test]
        public void Constructor_Heights_CorrectDimensions()
        {
            var heights = new float[3, 4];
            var path = new List<PathNode>
            {
                new(0, 0, 0f, 0f, 0f),
                new(1, 1, 2f, 2f, 1f)
            };
            var castle = new PathNode(32, 32, 64f, 64f, 10f);
            var spawn = new PathNode(0, 32, 0f, 64f, 5f);

            var data = new MapData(DefaultConfig, heights, path, castle, spawn);

            Assert.That(data.Heights.GetLength(0), Is.EqualTo(3));
            Assert.That(data.Heights.GetLength(1), Is.EqualTo(4));
        }

        [Test]
        public void Constructor_Path_ContainsExactNodes()
        {
            var heights = new float[1, 1];
            var path = new List<PathNode>
            {
                new(0, 0, 0f, 0f, 0f),
                new(1, 1, 2f, 2f, 1f),
                new(2, 2, 4f, 4f, 2f)
            };
            var castle = path[^1];
            var spawn = path[0];

            var data = new MapData(DefaultConfig, heights, path, castle, spawn);

            Assert.That(data.Path.Count, Is.EqualTo(3));
            Assert.That(data.Path[0].X, Is.EqualTo(0));
            Assert.That(data.Path[1].X, Is.EqualTo(1));
            Assert.That(data.Path[2].X, Is.EqualTo(2));
        }

        [Test]
        public void Constructor_CastlePosition_Stored()
        {
            var heights = new float[1, 1];
            var path = new List<PathNode>();
            var castle = new PathNode(31, 31, 62f, 62f, 5f);
            var spawn = new PathNode(0, 31, 0f, 62f, 2f);

            var data = new MapData(DefaultConfig, heights, path, castle, spawn);

            Assert.That(data.CastlePosition.X, Is.EqualTo(31));
            Assert.That(data.CastlePosition.Y, Is.EqualTo(31));
            Assert.That(data.CastlePosition.WorldX, Is.EqualTo(62f));
            Assert.That(data.CastlePosition.WorldZ, Is.EqualTo(62f));
        }

        [Test]
        public void Constructor_SpawnPosition_Stored()
        {
            var heights = new float[1, 1];
            var path = new List<PathNode>();
            var castle = new PathNode(31, 31, 62f, 62f, 5f);
            var spawn = new PathNode(0, 31, 0f, 62f, 2f);

            var data = new MapData(DefaultConfig, heights, path, castle, spawn);

            Assert.That(data.SpawnPosition.X, Is.EqualTo(0));
            Assert.That(data.SpawnPosition.Y, Is.EqualTo(31));
        }

        [Test]
        public void Constructor_Config_Stored()
        {
            var heights = new float[1, 1];
            var path = new List<PathNode>();
            var castle = new PathNode(0, 0, 0f, 0f, 0f);
            var spawn = new PathNode(0, 0, 0f, 0f, 0f);

            var data = new MapData(DefaultConfig, heights, path, castle, spawn);

            Assert.That(data.Config.Seed, Is.EqualTo(0));
            Assert.That(data.Config.Width, Is.EqualTo(64));
        }

        // ── PathNode tests ────────────────────────────────────────────────────

        [Test]
        public void PathNode_Constructor_AssignsFields()
        {
            var node = new PathNode(x: 5, y: 10, worldX: 15f, worldZ: 20f, worldY: 3f);

            Assert.That(node.X, Is.EqualTo(5));
            Assert.That(node.Y, Is.EqualTo(10));
            Assert.That(node.WorldX, Is.EqualTo(15f));
            Assert.That(node.WorldZ, Is.EqualTo(20f));
            Assert.That(node.WorldY, Is.EqualTo(3f));
        }

        [Test]
        public void PathNode_Equals_SameValues_AreEqual()
        {
            var a = new PathNode(3, 7, 6f, 14f, 2f);
            var b = new PathNode(3, 7, 6f, 14f, 2f);

            Assert.That(a.Equals(b), Is.True);
        }

        [Test]
        public void PathNode_Equals_DifferentValues_AreNotEqual()
        {
            var a = new PathNode(3, 7, 6f, 14f, 2f);
            var b = new PathNode(4, 7, 8f, 14f, 2f);

            Assert.That(a.Equals(b), Is.False);
        }
    }
}
