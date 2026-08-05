using System.Collections.Generic;
using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.UnityAdapters;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for slice 1: LastGenerated persistence (P1) and the
    /// IMapQuery contract (P2) served by MapQuery from the persisted map.
    /// Uses the REAL FastNoiseMapGenerator (seed 42, deterministic invariants)
    /// so the queries run against a genuine generated path — no golden values.
    /// </summary>
    public class MapQueryTests
    {
        private const int MapSeed = 42;
        private const int MapWidth = 64;
        private const int MapHeight = 64;
        private static readonly MapConfig DefaultConfig = new(MapSeed, MapWidth, MapHeight);

        private GenerateMapUseCase _useCase;
        private MapQuery _query;

        [SetUp]
        public void SetUp()
        {
            _useCase = new GenerateMapUseCase(new FastNoiseMapGenerator(), new NoOpRenderer());
            _query = new MapQuery(_useCase);
        }

        [Test]
        public void Execute_Twice_LastGeneratedReflectsLatestGeneration() // P1: Execute x2 -> last
        {
            var first = Generate(seed: 42);
            var firstPathNode = first.Path[0];

            Generate(seed: 7); // second generation must REPLACE the first

            Assert.That(_useCase.LastGenerated, Is.Not.SameAs(first),
                "LastGenerated must point to the newest MapData instance");
            Assert.That(_useCase.LastGenerated.Config.Seed, Is.EqualTo(7),
                "LastGenerated must reflect the latest configuration");
            Assert.That(_useCase.LastGenerated.Path[0].X, Is.Not.EqualTo(firstPathNode.X)
                .Or.Not.EqualTo(firstPathNode.Y),
                "seed 7 must produce a different path than seed 42 (else the assertion is vacuous)");
        }

        [Test]
        public void Execute_PathCellsRemainQueryableAfterRender_WithoutRegeneration() // P1 scenario 1
        {
            var generated = Generate(MapSeed);

            // The renderer discarded the MapData — only LastGenerated persists it.
            foreach (var node in generated.Path)
                Assert.That(_query.IsPathCell(new GridCoord(node.X, node.Y)), Is.True,
                    $"path cell ({node.X},{node.Y}) must be queryable via IsPathCell");
        }

        [Test]
        public void IsPathCell_AtPathNode_ReturnsTrue() // P2: path node -> true
        {
            var generated = Generate(MapSeed);

            var node = generated.Path[generated.Path.Count / 2]; // interior node, not spawn/castle
            Assert.That(_query.IsPathCell(new GridCoord(node.X, node.Y)), Is.True);
        }

        [Test]
        public void IsPathCell_AtNonPathCell_ReturnsFalse() // P2: non-path cell -> false
        {
            var generated = Generate(MapSeed);

            var nonPath = FindNonPathCell(generated);
            Assert.That(_query.IsPathCell(nonPath), Is.False,
                $"cell ({nonPath.X},{nonPath.Y}) is not on the path, so IsPathCell must be false");
        }

        [Test]
        public void WorldToGrid_MapsCellCenterToItsOwnCell() // P2: inverse terrain scale (floor)
        {
            var generated = Generate(MapSeed);
            float scale = generated.Config.TerrainScale;
            var node = generated.Path[0];

            // center of the cell -> must map back to the same cell
            float worldX = (node.X + 0.5f) * scale;
            float worldY = (node.Y + 0.5f) * scale;

            Assert.That(_query.WorldToGrid(worldX, worldY), Is.EqualTo(new GridCoord(node.X, node.Y)));
        }

        [Test]
        public void WorldToGrid_OutOfBounds_ClampsWithoutError() // P2: clamp OOB, no exception
        {
            Generate(MapSeed);

            Assert.That(_query.WorldToGrid(-1000f, -1000f), Is.EqualTo(new GridCoord(0, 0)));
            Assert.That(_query.WorldToGrid(10000f, 10000f),
                Is.EqualTo(new GridCoord(MapWidth - 1, MapHeight - 1)));
        }

        [Test]
        public void IsInBounds_OutsideGrid_ReturnsFalse() // P2/P3: raw bounds check pre-clamp
        {
            var generated = Generate(MapSeed);
            float max = generated.Config.Width * generated.Config.TerrainScale;

            Assert.That(_query.IsInBounds(-0.01f, 0f), Is.False, "negative x is out of bounds");
            Assert.That(_query.IsInBounds(0f, -0.01f), Is.False, "negative y is out of bounds");
            Assert.That(_query.IsInBounds(max, 0f), Is.False, "x at the far edge is out of bounds");
            Assert.That(_query.IsInBounds(0f, max), Is.False, "y at the far edge is out of bounds");
            Assert.That(_query.IsInBounds(10f, 10f), Is.True, "interior point is in bounds");
        }

        private MapData Generate(int seed)
        {
            _useCase.Execute(new MapConfig(seed, MapWidth, MapHeight));
            return _useCase.LastGenerated;
        }

        /// <summary>
        /// Scans the whole grid for the first cell that is NOT a path node.
        /// Throws if the map is fully path (impossible on a 64x64 valley map) —
        /// guarantees the caller never asserts against a vacuous result.
        /// </summary>
        private static GridCoord FindNonPathCell(MapData data)
        {
            var pathCells = new HashSet<(int, int)>();
            foreach (var node in data.Path) pathCells.Add((node.X, node.Y));

            for (int x = 0; x < data.Config.Width; x++)
            for (int y = 0; y < data.Config.Height; y++)
                if (!pathCells.Contains((x, y)))
                    return new GridCoord(x, y);

            throw new AssertionException("Seed-42 map has no non-path cell — test setup is broken");
        }

        /// <summary>IMapRenderer double — the renderer discards MapData (P1 premise).</summary>
        private sealed class NoOpRenderer : IMapRenderer
        {
            public void Render(MapData data) { }
        }
    }
}
