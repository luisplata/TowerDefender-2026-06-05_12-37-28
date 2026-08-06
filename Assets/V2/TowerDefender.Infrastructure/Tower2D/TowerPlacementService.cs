using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.Tower2D
{
    /// <summary>
    /// Public placement API (P4/D7): PlaceAt(worldPos) validates the point
    /// through PlacementValidator (in-bounds && non-path), snaps it to the cell
    /// center ((grid + 0.5) * TerrainScale), instantiates the Tower2D prefab and
    /// injects its VContainer dependencies (renderer precedent). Acts only while
    /// the loop is Running (P6). Placement is FREE in PR 3 — TrySpendMoney is
    /// inserted between validation and instantiation in PR 5 (E2 seam).
    /// </summary>
    public sealed class TowerPlacementService
    {
        private readonly IGameState _gameState;
        private readonly PlacementValidator _validator;
        private readonly IMapQuery _mapQuery;
        private readonly IObjectResolver _resolver;
        private readonly GameObject _tower2DPrefab;

        public TowerPlacementService(
            IGameState gameState,
            PlacementValidator validator,
            IMapQuery mapQuery,
            IObjectResolver resolver,
            GameObject tower2DPrefab)
        {
            _gameState = gameState;
            _validator = validator;
            _mapQuery = mapQuery;
            _resolver = resolver;
            _tower2DPrefab = tower2DPrefab;
        }

        /// <summary>The most recently placed tower (null when the last PlaceAt was rejected) — observable EditMode seam.</summary>
        public GameObject LastPlaced { get; private set; }

        /// <summary>
        /// Validates and places a tower at the snapped cell center. Returns true
        /// only when a tower was instantiated; on rejection nothing is spawned (P4).
        /// </summary>
        public bool PlaceAt(Vector2 worldPos)
        {
            if (_gameState.CurrentState != GameState.Running) return false; // P6: terminal/loading states reject

            if (!_validator.CanPlace(worldPos.x, worldPos.y)) return false; // P4: path/OOB rejected

            // PR 5: TrySpendMoney(settings.Cost) goes here — the economy seam (E2).

            GridCoord cell = _mapQuery.WorldToGrid(worldPos.x, worldPos.y);
            float scale = _mapQuery.TerrainScale; // design D7: snap to cell center
            var center = new Vector3((cell.X + 0.5f) * scale, (cell.Y + 0.5f) * scale, 0f);

            LastPlaced = Object.Instantiate(_tower2DPrefab, center, Quaternion.identity);
            _resolver.InjectGameObject(LastPlaced); // renderer precedent (R7)
            return true;
        }
    }
}
