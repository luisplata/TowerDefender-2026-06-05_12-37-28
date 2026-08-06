using System.Collections.Generic;
using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.Config;
using TowerDefender.Infrastructure.Tower2D;
using UnityEngine;
using VContainer;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for slice 3 + 5, P4/P6/E2: TowerPlacementService.PlaceAt
    /// (design D7). Deterministic: the state is a fake IGameState, the map is a
    /// scripted FakeMapQuery (TerrainScale 2), the loop is a FakeGameLoop with
    /// a real deducting ledger, and the resolver is a REAL VContainer container
    /// so InjectGameObject runs for real on the plain test prefab. PR 5: PlaceAt
    /// spends the TowerConfig cost (E2) between validation and instantiation.
    /// </summary>
    public class TowerPlacementServiceTests
    {
        private const float TerrainScale = 2f;
        private const float TowerCost = 10f;

        private readonly List<GameObject> _created = new();
        private FakeGameState _state;
        private FakeMapQuery _map;
        private PlacementValidator _validator;
        private FakeGameLoop _gameLoop;
        private TowerConfig _towerConfig;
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
            _gameLoop = new FakeGameLoop { Money = TowerCost }; // seed so placement can afford the cost
            _towerConfig = ScriptableObject.CreateInstance<TowerConfig>();
            _towerConfig.Cost = TowerCost;
            _prefab = new GameObject("TestTowerPrefab");
            _created.Add(_prefab);

            var builder = new ContainerBuilder();
            builder.Register<IGameState>(_ => _state, Lifetime.Singleton);
            builder.Register<IMapQuery>(_ => _map, Lifetime.Singleton);
            builder.Register<PlacementValidator>(_ => _validator, Lifetime.Singleton);
            _resolver = builder.Build();

            _service = new TowerPlacementService(_state, _validator, _map, _resolver, _prefab, _gameLoop, _towerConfig);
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

        [Test]
        public void PlaceAt_WithSufficientFunds_SpendsTowerCost() // E2 (5.3): valid placement deducts the cost
        {
            bool placed = _service.PlaceAt(new Vector2(0.5f, 0.5f)); // cell (0,0) valid

            Assert.That(placed, Is.True, "E2: a funded valid placement must succeed");
            Assert.That(_service.LastPlaced, Is.Not.Null, "E2: the tower must be instantiated");
            Assert.That(_gameLoop.Money, Is.EqualTo(0f),
                "E2: placing a cost-10 tower with 10 money must leave 0 (spend after validation)");
        }

        [Test]
        public void PlaceAt_InsufficientFunds_NoTower_AndMoneyIntact() // E2 (5.3): short balance blocks placement
        {
            _gameLoop.Money = 5f; // below the cost-10 tower

            bool placed = _service.PlaceAt(new Vector2(0.5f, 0.5f));

            Assert.That(placed, Is.False, "E2: insufficient funds must reject placement");
            Assert.That(_service.LastPlaced, Is.Null, "E2: no tower may be instantiated without funds");
            Assert.That(CountTowerInstances(), Is.Zero, "E2: no tower clone may exist");
            Assert.That(_gameLoop.Money, Is.EqualTo(5f), "E2: Money must stay unchanged on rejection");
        }

        [Test]
        public void PlaceAt_PathCell_DoesNotSpendMoney() // E2 (5.3): validation runs before the spend
        {
            bool placed = _service.PlaceAt(new Vector2(10.5f, 10.5f)); // cell (5,5) is path

            Assert.That(placed, Is.False, "E2: path cells are rejected by the validator");
            Assert.That(_service.LastPlaced, Is.Null);
            Assert.That(_gameLoop.Money, Is.EqualTo(TowerCost),
                "E2: an invalid placement must spend nothing (spend runs after validation)");
        }

        [Test]
        public void PlaceAt_StateNotRunning_DoesNotSpendMoney() // E2/P6 (5.3): state gate runs before the spend
        {
            _state.CurrentState = GameState.Won;

            bool placed = _service.PlaceAt(new Vector2(0.5f, 0.5f));

            Assert.That(placed, Is.False, "P6: terminal states reject placement");
            Assert.That(_gameLoop.Money, Is.EqualTo(TowerCost),
                "E2: the state gate must short-circuit before any spend");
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
            public float RemainingTime { get; set; }
            public event System.Action<GameState> StateChanged;
            public event System.Action<float> MoneyChanged;
            public event System.Action<float> TimeChanged;
        }

        /// <summary>
        /// Scripted IGameLoop with a real deducting ledger (E2): TrySpendMoney
        /// mirrors the GameLoopUseCase contract (D9) so the service's spend path
        /// is exercised for real in EditMode.
        /// </summary>
        private sealed class FakeGameLoop : IGameLoop
        {
            public float Money { get; set; }

            public void NotifyConfigurationComplete() { }
            public void NotifyCastleDestroyed() { }
            public void NotifyEnemyKilled(float reward) { }
            public void ExitToMenu() { }

            public bool TrySpendMoney(float cost)
            {
                if (cost < 0f || Money < cost) return false;
                Money -= cost;
                return true;
            }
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
