using System.Collections.Generic;
using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.Tower2D;
using UnityEngine;
using VContainer;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for slice 3, P4/P6: TowerPlacementService.PlaceAt (design
    /// D7). Deterministic: the state is a fake IGameState, the map is a scripted
    /// FakeMapQuery (TerrainScale 2), and the resolver is a REAL VContainer
    /// container so InjectGameObject runs for real on the plain test prefab.
    /// Placement is FREE in this PR — TrySpendMoney is inserted in PR 5 (seam).
    /// </summary>
    public class TowerPlacementServiceTests
    {
        private const float TerrainScale = 2f;

        private readonly List<GameObject> _created = new();
        private FakeGameState _state;
        private FakeMapQuery _map;
        private PlacementValidator _validator;
        private GameObject _prefab;
        private IObjectResolver _resolver;
        private TowerPlacementService _service;

        [SetUp]
        public void SetUp()
        {
            DestroyAllTowerClones(); // scene hygiene — other EditMode tests share the editor scene
            _state = new FakeGameState { CurrentState = GameState.Running };
            _map = new FakeMapQuery();
            _validator = new PlacementValidator(_map);
            _prefab = new GameObject("TestTowerPrefab");
            _created.Add(_prefab);

            var builder = new ContainerBuilder();
            builder.Register<IGameState>(_ => _state, Lifetime.Singleton);
            builder.Register<IMapQuery>(_ => _map, Lifetime.Singleton);
            builder.Register<PlacementValidator>(_ => _validator, Lifetime.Singleton);
            _resolver = builder.Build();

            _service = new TowerPlacementService(_state, _validator, _map, _resolver, _prefab);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created)
                if (go != null) Object.DestroyImmediate(go);
            _created.Clear();
            DestroyAllTowerClones();
        }

        [Test]
        public void PlaceAt_NonPathCell_InstantiatesTowerAtCellCenter() // P4
        {
            bool placed = _service.PlaceAt(new Vector2(0.5f, 0.5f)); // cell (0,0)

            Assert.That(placed, Is.True);
            Assert.That(_service.LastPlaced, Is.Not.Null);
            Assert.That(_service.LastPlaced.transform.position, Is.EqualTo(CellCenter(0, 0)),
                "P4: the tower must be instantiated at the snapped cell center");
        }

        [Test]
        public void PlaceAt_OffCenterWorldPoint_SnapsToCellCenter() // P4 triangulation
        {
            bool placed = _service.PlaceAt(new Vector2(2.1f, 2.1f)); // cell (1,1)

            Assert.That(placed, Is.True);
            Assert.That(_service.LastPlaced.transform.position, Is.EqualTo(CellCenter(1, 1)),
                "an off-center world point must snap to its cell center");
        }

        [Test]
        public void PlaceAt_PathCell_InstantiatesNothing() // P4: path cell rejected
        {
            bool placed = _service.PlaceAt(new Vector2(10.5f, 10.5f)); // cell (5,5) is path

            Assert.That(placed, Is.False);
            Assert.That(_service.LastPlaced, Is.Null);
            Assert.That(CountTowerInstances(), Is.Zero,
                "no tower may be instantiated on a path cell");
        }

        [Test]
        public void PlaceAt_OutOfBounds_InstantiatesNothing() // P3 rule via the service chain
        {
            bool placed = _service.PlaceAt(new Vector2(-0.5f, 10f));

            Assert.That(placed, Is.False);
            Assert.That(_service.LastPlaced, Is.Null);
            Assert.That(CountTowerInstances(), Is.Zero);
        }

        [TestCase(GameState.Loading)]
        [TestCase(GameState.Won)]
        [TestCase(GameState.Lost)]
        public void PlaceAt_StateNotRunning_InstantiatesNothing(GameState state) // P6
        {
            _state.CurrentState = state;

            bool placed = _service.PlaceAt(new Vector2(0.5f, 0.5f));

            Assert.That(placed, Is.False, $"in {state} placement must be rejected");
            Assert.That(_service.LastPlaced, Is.Null);
            Assert.That(CountTowerInstances(), Is.Zero);
        }

        // === helpers ===

        private static Vector3 CellCenter(int gridX, int gridY) =>
            new((gridX + 0.5f) * TerrainScale, (gridY + 0.5f) * TerrainScale, 0f);

        private int CountTowerInstances()
        {
            int count = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (go.name.StartsWith("TestTowerPrefab(Clone)"))
                    count++;
            return count;
        }

        private static void DestroyAllTowerClones()
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (go.name.StartsWith("TestTowerPrefab(Clone)"))
                    Object.DestroyImmediate(go);
        }

        private sealed class FakeGameState : IGameState
        {
            public GameState CurrentState { get; set; }
            public float Money { get; set; }
            public event System.Action<GameState> StateChanged;
            public event System.Action<float> MoneyChanged;
        }

        /// <summary>Scripted IMapQuery: cell (5,5) is the path; scale 2 (design D7).</summary>
        private sealed class FakeMapQuery : IMapQuery
        {
            public float TerrainScale => TowerPlacementServiceTests.TerrainScale;

            public bool IsPathCell(GridCoord cell) => cell.X == 5 && cell.Y == 5;

            public GridCoord WorldToGrid(float worldX, float worldY) =>
                new((int)(worldX / TerrainScale), (int)(worldY / TerrainScale));

            public bool IsInBounds(float worldX, float worldY) => worldX >= 0f && worldY >= 0f;
        }
    }
}
