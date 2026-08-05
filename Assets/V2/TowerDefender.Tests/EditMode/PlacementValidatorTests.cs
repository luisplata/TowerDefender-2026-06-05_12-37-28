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
    /// EditMode tests for slice 1: PlacementValidator (P3) — rejects path cells
    /// (incl. spawn and castle, which are path cells), rejects out-of-bounds
    /// world points, and accepts non-path in-bounds cells. Uses the REAL
    /// FastNoiseMapGenerator (seed 42) plus a FakeMapQuery to triangulate the
    /// validator's own logic decoupled from map generation.
    /// </summary>
    public class PlacementValidatorTests
    {
        private const int MapSeed = 42;
        private const int MapWidth = 64;
        private const int MapHeight = 64;
        private static readonly MapConfig DefaultConfig = new(MapSeed, MapWidth, MapHeight);

        private GenerateMapUseCase _useCase;
        private MapQuery _query;
        private PlacementValidator _validator;

        [SetUp]
        public void SetUp()
        {
            _useCase = new GenerateMapUseCase(new FastNoiseMapGenerator(), new NoOpRenderer());
            _query = new MapQuery(_useCase);
            _validator = new PlacementValidator(_query);
        }

        [Test]
        public void CanPlace_OnPathCell_Rejected() // P3: path cell -> rejected
        {
            _useCase.Execute(DefaultConfig);
            var node = _useCase.LastGenerated.Path[^1];

            Assert.That(_validator.CanPlace(CenterX(node.X), CenterY(node.Y)), Is.False);
        }

        [Test]
        public void CanPlace_OnSpawnCell_Rejected() // P3: spawn is a path cell -> rejected
        {
            _useCase.Execute(DefaultConfig);
            var spawn = _useCase.LastGenerated.SpawnPosition;

            Assert.That(_validator.CanPlace(CenterX(spawn.X), CenterY(spawn.Y)), Is.False);
        }

        [Test]
        public void CanPlace_OnCastleCell_Rejected() // P3: castle is a path cell -> rejected
        {
            _useCase.Execute(DefaultConfig);
            var castle = _useCase.LastGenerated.CastlePosition;

            Assert.That(_validator.CanPlace(CenterX(castle.X), CenterY(castle.Y)), Is.False);
        }

        [Test]
        public void CanPlace_OnNonPathCell_Accepted() // P3: non-path in-bounds -> accepted
        {
            _useCase.Execute(DefaultConfig);
            var cell = FindNonPathCell(_useCase.LastGenerated);

            Assert.That(_validator.CanPlace(CenterX(cell.X), CenterY(cell.Y)), Is.True);
        }

        [Test]
        public void CanPlace_OutOfBounds_Rejected() // P3: OOB world point -> rejected
        {
            _useCase.Execute(DefaultConfig);

            Assert.That(_validator.CanPlace(-1f, 10f), Is.False, "negative world x must be rejected");
            Assert.That(_validator.CanPlace(10f, -1f), Is.False, "negative world y must be rejected");
            Assert.That(_validator.CanPlace(1000f, 10f), Is.False, "world x beyond the grid must be rejected");
        }

        [Test]
        public void CanPlace_WithFakeMapQuery_RejectsPathAndAcceptsNonPath() // triangulation: validator logic decoupled
        {
            var validator = new PlacementValidator(new FakeMapQuery());

            Assert.That(validator.CanPlace(1f, 1f), Is.False, "world (1,1) maps to fake path cell (0,0)");
            Assert.That(validator.CanPlace(5f, 5f), Is.True, "world (5,5) maps to non-path cell (2,2)");
        }

        private static float CenterX(int gridX) => (gridX + 0.5f) * 2f; // TerrainScale 2 (MapConfig default)
        private static float CenterY(int gridY) => (gridY + 0.5f) * 2f;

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

        /// <summary>
        /// Scripted IMapQuery double: cell (0,0) is a path cell; everything maps
        /// to grid coordinates inside bounds. Isolates the validator rule
        /// (in-bounds && !path) from real map generation.
        /// </summary>
        private sealed class FakeMapQuery : IMapQuery
        {
            public float TerrainScale => 2f;

            public bool IsPathCell(GridCoord cell) => cell.X == 0 && cell.Y == 0;

            public GridCoord WorldToGrid(float worldX, float worldY) =>
                new((int)(worldX / 2f), (int)(worldY / 2f));

            public bool IsInBounds(float worldX, float worldY) => true;
        }
    }
}
