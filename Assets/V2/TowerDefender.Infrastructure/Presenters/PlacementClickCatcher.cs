using System;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Tower2D;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace TowerDefender.Infrastructure.Presenters
{
    /// <summary>
    /// Placement input catcher (P5/D8): registers PointerDownEvent on the
    /// screen-container (Game.uxml) and converts the pointer to a world position
    /// with 100% New Input System — Mouse.current.position + Camera.ScreenToWorldPoint
    /// (NOT evt.position, which is panel-local and letterbox-shifted under the
    /// ScaleWithScreenSize PanelSettings). Screen-container born hidden (R2) and
    /// revealed on Running; the result overlay covers it on terminal states, so
    /// placement input only reaches the world while Running (P6) — plus a code
    /// gate here and in TowerPlacementService (double protection).
    ///
    /// The UIDocument root is NOT available during the scope build (Awake) —
    /// UIDocument.OnEnable runs after. Elements are wired lazily on construction
    /// and retried on every IGameState.StateChanged (fires at Startup, first
    /// frame) — same precedent as GameEndPresenter. HandlePointerDown is the
    /// public testable seam: EditMode tests drive it directly (no real clicks).
    /// </summary>
    public sealed class PlacementClickCatcher : IDisposable
    {
        private const string ScreenContainerName = "screen-container";

        private readonly IGameState _gameState;
        private readonly TowerPlacementService _placementService;
        private readonly Camera _camera;
        private readonly UIDocument _uiDocument;

        private VisualElement _screenContainer;
        private bool _wired;

        public PlacementClickCatcher(
            IGameState gameState,
            TowerPlacementService placementService,
            Camera camera,
            UIDocument uiDocument)
        {
            _gameState = gameState;
            _placementService = placementService;
            _camera = camera;
            _uiDocument = uiDocument;
            _gameState.StateChanged += OnStateChanged;
            Wire(); // root may already exist; StateChanged retries otherwise
        }

        public void Dispose()
        {
            _gameState.StateChanged -= OnStateChanged;
            if (_screenContainer != null)
                _screenContainer.UnregisterCallback<PointerDownEvent>(OnPointerDown);
        }

        private void OnStateChanged(GameState state) => Wire();

        private void Wire()
        {
            if (_wired) return;
            var root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            if (root == null) return; // scope build: UIDocument.OnEnable runs later (GameEndPresenter precedent)
            _screenContainer = root.Q<VisualElement>(ScreenContainerName);
            if (_screenContainer == null) return;
            _screenContainer.RegisterCallback<PointerDownEvent>(OnPointerDown);
            _wired = true;
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            // P5: New Input System only — screen coords, not panel-local evt.position.
            if (Mouse.current == null) return; // no active pointer device
            HandlePointerDown(Mouse.current.position.ReadValue());
        }

        /// <summary>
        /// Public testable seam (D8): converts a screen position to world space
        /// through the scene camera and forwards to TowerPlacementService.PlaceAt.
        /// Gated on Running (P6). Tests drive this directly — they do NOT send
        /// real clicks (Mouse.current is unavailable in EditMode).
        /// </summary>
        public void HandlePointerDown(Vector2 screenPosition)
        {
            if (_gameState.CurrentState != GameState.Running) return; // P6: double protection (overlay + code gate)

            // depth = -cam.z maps the camera plane onto z=0 (the 2D board plane).
            Vector3 worldPos = _camera.ScreenToWorldPoint(new Vector3(
                screenPosition.x, screenPosition.y, -_camera.transform.position.z));
            _placementService.PlaceAt(worldPos);
        }
    }
}
