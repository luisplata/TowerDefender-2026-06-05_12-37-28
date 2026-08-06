using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.Config;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.Tower2D
{
    /// <summary>
    /// Public placement API (P4/D7): PlaceAt(worldPos) validates the point
    /// through PlacementValidator (in-bounds && non-path), spends the tower cost
    /// through IGameLoop.TrySpendMoney (E2, slice 5), snaps it to the cell
    /// center ((grid + 0.5) * TerrainScale), instantiates the Tower2D prefab and
    /// injects its VContainer dependencies (renderer precedent). Acts only while
    /// the loop is Running (P6). The TowerConfig SO is re-read on every call so
    /// Inspector cost edits affect the spend live (D4).
    /// </summary>
    public sealed class TowerPlacementService
    {
        private readonly IGameState _gameState;
        private readonly PlacementValidator _validator;
        private readonly IMapQuery _mapQuery;
        private readonly IObjectResolver _resolver;
        private readonly GameObject _tower2DPrefab;
        private readonly IGameLoop _gameLoop;
        private readonly TowerConfig _towerConfig;

        public TowerPlacementService(
            IGameState gameState,
            PlacementValidator validator,
            IMapQuery mapQuery,
            IObjectResolver resolver,
            GameObject tower2DPrefab,
            IGameLoop gameLoop,
            TowerConfig towerConfig)
        {
            _gameState = gameState;
            _validator = validator;
            _mapQuery = mapQuery;
            _resolver = resolver;
            _tower2DPrefab = tower2DPrefab;
            _gameLoop = gameLoop;
            _towerConfig = towerConfig;
        }

        /// <summary>The most recently placed tower (null when the last PlaceAt was rejected) — observable EditMode seam.</summary>
        public GameObject LastPlaced { get; private set; }

        /// <summary>
        /// Validates, spends and places a tower at the snapped cell center.
        /// Returns true only when a tower was instantiated; on rejection nothing
        /// is spawned (P4) and nothing is spent (E2: spend runs after validation).
        /// </summary>
        public bool PlaceAt(Vector2 worldPos)
        {
            if (_gameState.CurrentState != GameState.Running) return false; // P6: terminal/loading states reject

            if (!_validator.CanPlace(worldPos.x, worldPos.y)) return false; // P4: path/OOB rejected

            // E2/D9: spend the tower cost (re-read live from the SO) only after
            // validation passes — an invalid placement never touches the balance.
            if (!_gameLoop.TrySpendMoney(_towerConfig.ToSettings().Cost)) return false; // insufficient funds → no tower

            GridCoord cell = _mapQuery.WorldToGrid(worldPos.x, worldPos.y);
            float scale = _mapQuery.TerrainScale; // design D7: snap to cell center
            var center = new Vector3((cell.X + 0.5f) * scale, (cell.Y + 0.5f) * scale, 0f);

            LastPlaced = Object.Instantiate(_tower2DPrefab, center, Quaternion.identity);
            _resolver.InjectGameObject(LastPlaced); // renderer precedent (R7)
            return true;
        }
    }
}
