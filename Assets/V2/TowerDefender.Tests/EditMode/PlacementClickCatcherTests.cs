using System.Collections.Generic;
using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.Config;
using TowerDefender.Infrastructure.Presenters;
using TowerDefender.Infrastructure.Tower2D;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for slice 3, P5/P6: PlacementClickCatcher (design D8).
    /// The screen→world conversion is driven through the public
    /// HandlePointerDown seam with a scripted orthographic Camera pinned to a
    /// 100×100 RenderTexture (deterministic pixel dims) — NO synthetic UI
    /// clicks and NO Mouse.current (which only exists with a real pointer
    /// device). The REAL TowerPlacementService runs end-to-end, so a successful
    /// click produces a real tower instance at the snapped cell center.
    /// </summary>
    public class PlacementClickCatcherTests
    {
        private const float TerrainScale = 2f;
        private const float TowerCost = 10f;
        private const int ScreenWidth = 100;
        private const int ScreenHeight = 100;
        private const float OrthoSize = 5f;

        private readonly List<GameObject> _created = new();
        private FakeGameState _state;
        private TowerPlacementService _service;
        private Camera _camera;
        private RenderTexture _renderTexture;
        private UIDocument _uiDocument;
        private VisualElement _screenContainer;
        private PlacementClickCatcher _catcher;

        [SetUp]
        public void SetUp()
        {
            DestroyAllTowerClones(); // scene hygiene — other EditMode tests share the editor scene

            _state = new FakeGameState { CurrentState = GameState.Running };

            var uiGo = new GameObject("CatcherTestUI");
            _uiDocument = uiGo.AddComponent<UIDocument>();
            _screenContainer = new VisualElement { name = "screen-container" };
            _uiDocument.rootVisualElement.Add(_screenContainer);
            _created.Add(uiGo);

            var camGo = new GameObject("CatcherTestCamera");
            _camera = camGo.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = OrthoSize;
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.transform.rotation = Quaternion.identity;
            _renderTexture = new RenderTexture(ScreenWidth, ScreenHeight, 0);
            _camera.targetTexture = _renderTexture; // deterministic pixelWidth/Height
            _created.Add(camGo);

            var map = new FakeMapQuery();
            var validator = new PlacementValidator(map);
            var gameLoop = new FakeGameLoop { Money = TowerCost }; // E2: clicks must be able to afford the tower
            var towerConfig = ScriptableObject.CreateInstance<TowerConfig>();
            towerConfig.Cost = TowerCost;
            var prefab = new GameObject("TestTowerPrefab");
            _created.Add(prefab);

            var builder = new ContainerBuilder();
            builder.Register<IGameState>(_ => _state, Lifetime.Singleton);
            builder.Register<IMapQuery>(_ => map, Lifetime.Singleton);
            builder.Register<PlacementValidator>(_ => validator, Lifetime.Singleton);
            _service = new TowerPlacementService(_state, validator, map, builder.Build(), prefab, gameLoop, towerConfig);

            _catcher = new PlacementClickCatcher(_state, _service, _camera, _uiDocument);
        }

        [TearDown]
        public void TearDown()
        {
            _catcher?.Dispose();
            foreach (var go in _created)
                if (go != null) Object.DestroyImmediate(go);
            _created.Clear();
            if (_renderTexture != null) _renderTexture.Release();
            DestroyAllTowerClones();
        }

        [Test]
        public void HandlePointerDown_CenterOfScreen_PlacesTowerAtCellCenter() // P5: click on terrain → PlaceAt
        {
            _catcher.HandlePointerDown(new Vector2(50f, 50f)); // viewport (0.5,0.5) → world (0,0) → cell (0,0)

            Assert.That(_service.LastPlaced, Is.Not.Null);
            Assert.That(_service.LastPlaced.transform.position, Is.EqualTo(new Vector3(1f, 1f, 0f)),
                "a click at screen center must place a tower at the (0,0) cell center (scale 2)");
        }

        [Test]
        public void HandlePointerDown_OffCenterScreen_PlacesAtMappedCellCenter() // triangulation: the conversion is real
        {
            _catcher.HandlePointerDown(new Vector2(75f, 50f)); // viewport (0.75,0.5) → world (2.5,0) → cell (1,0)

            Assert.That(_service.LastPlaced.transform.position, Is.EqualTo(new Vector3(3f, 1f, 0f)),
                "the screen position must map through the camera to the correct cell center");
        }

        [TestCase(GameState.Loading)]
        [TestCase(GameState.Won)]
        [TestCase(GameState.Lost)]
        public void HandlePointerDown_StateNotRunning_DoesNotPlace(GameState state) // P6: gate (overlay blocks visually too)
        {
            _state.CurrentState = state;

            _catcher.HandlePointerDown(new Vector2(50f, 50f));

            Assert.That(_service.LastPlaced, Is.Null, $"in {state} clicks must not place towers");
            Assert.That(CountTowerInstances(), Is.Zero);
        }

        // === helpers ===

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

        /// <summary>Scripted IGameLoop with a deducting ledger (E2) so real clicks spend for real.</summary>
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
            public float TerrainScale => PlacementClickCatcherTests.TerrainScale;

            public bool IsPathCell(GridCoord cell) => cell.X == 5 && cell.Y == 5;

            public GridCoord WorldToGrid(float worldX, float worldY) =>
                new((int)(worldX / TerrainScale), (int)(worldY / TerrainScale));

            public bool IsInBounds(float worldX, float worldY) => worldX >= 0f && worldY >= 0f;
        }
    }
}
