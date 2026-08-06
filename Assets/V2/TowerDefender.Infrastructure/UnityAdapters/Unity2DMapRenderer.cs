using System.Collections.Generic;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.Legacy;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace TowerDefender.Infrastructure.UnityAdapters
{
    /// <summary>
    /// Renders MapData as a flat 2D board: biome colors + baked dirt path are
    /// painted into one procedural Texture2D (point-filtered) shown by a single
    /// SpriteRenderer → 1 draw call. Castillo/Spawn/PathPoint are placed at
    /// (WorldX, WorldZ, 0) — XZ→XY mapping — and the path chain is wired typed
    /// (PathNode2D / SpawnEnemies2D, PR 1c 3.4). Prefab instances are injected
    /// via IObjectResolver so the 2D mediators receive IGameLoop (R7).
    /// </summary>
    public sealed class Unity2DMapRenderer : MonoBehaviour, IMapRenderer
    {
        [SerializeField] public int TextureResolution = 512;
        [SerializeField] public SpriteRenderer MapSpriteRenderer;
        [SerializeField] public GameObject CastilloPrefab;
        [SerializeField] public GameObject SpawnPrefab;
        [SerializeField] public GameObject PathPointPrefab;
        [SerializeField] public Transform PathContainer;

        // Entity prefab names whose orphaned ROOT instances are removed
        // defensively on each regeneration (see ClearPreviousGeneration).
        private static readonly string[] OrphanPrefabNames = { "Castillo2D", "Spawn2D", "PathPoint2D", "Enemy2D" };

        [Inject] private IObjectResolver _resolver;
        private GameObject _castilloInstance;
        private GameObject _spawnInstance;
        private readonly List<GameObject> _pathPoints = new();
        private Texture2D _texture;
        private Sprite _sprite;

        /// <summary>Runtime spawner instance (PR 1c 3.4, D6) — GameLoopService stops it on Won (R6).</summary>
        public SpawnEnemies2D Spawner { get; set; }

        /// <summary>
        /// Runtime castle instance (HUD seam, H10) — mirror of <see cref="Spawner"/>.
        /// Set after the castle is placed in Render(), nulled on ClearPreviousGeneration.
        /// Null before the map renders or after the castle is gone — never throws.
        /// </summary>
        public CastilloMediator2D Castillo { get; set; }

        // Biome → color mapping
        private static readonly Dictionary<BiomeType, Color> BiomeColors = new()
        {
            { BiomeType.DeepWater, new Color(0.10f, 0.30f, 0.60f) },
            { BiomeType.ShallowWater, new Color(0.20f, 0.50f, 0.80f) },
            { BiomeType.Sand, new Color(0.85f, 0.80f, 0.55f) },
            { BiomeType.Grassland, new Color(0.35f, 0.65f, 0.30f) },
            { BiomeType.Forest, new Color(0.20f, 0.45f, 0.20f) },
            { BiomeType.Mountain, new Color(0.55f, 0.52f, 0.50f) },
            { BiomeType.Peak, new Color(0.90f, 0.90f, 0.90f) },
        };
        private static readonly Color PathColor = new(0.55f, 0.40f, 0.25f); // dirt

        public void Render(MapData data)
        {
            ClearPreviousGeneration();
            BuildTexture(data);
            PlaceOrMove(ref _castilloInstance, CastilloPrefab, data.CastlePosition, transform);
            Castillo = _castilloInstance?.GetComponent<CastilloMediator2D>(); // H10 — seam after placement (D7)
            PlaceOrMove(ref _spawnInstance, SpawnPrefab, data.SpawnPosition, transform);
            CreatePathChain(data);
        }

        private void BuildTexture(MapData data)
        {
            var config = data.Config;
            int res = TextureResolution;
            _texture = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            // Map grid coords to texture pixels (celda a pixel)
            int cellsPerPixel = res / config.Width; // 512/64 = 8
            for (int py = 0; py < res; py++)
            for (int px = 0; px < res; px++)
            {
                int gx = px / cellsPerPixel;
                int gy = py / cellsPerPixel;
                gx = Mathf.Clamp(gx, 0, config.Width - 1);
                gy = Mathf.Clamp(gy, 0, config.Height - 1);

                float height = data.Heights[gx, gy];
                var cell = new MapCell(height);
                _texture.SetPixel(px, py, BiomeColors[cell.Biome]);
            }

            // Paint path (dirt)
            foreach (var node in data.Path)
            {
                int px0 = node.X * cellsPerPixel;
                int py0 = node.Y * cellsPerPixel;
                for (int py = py0; py < py0 + cellsPerPixel && py < res; py++)
                for (int px = px0; px < px0 + cellsPerPixel && px < res; px++)
                    _texture.SetPixel(px, py, PathColor);
            }

            _texture.Apply();

            // Assign to sprite renderer
            _sprite = Sprite.Create(_texture, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), pixelsPerUnit: 4f);
            if (MapSpriteRenderer != null)
            {
                MapSpriteRenderer.sprite = _sprite;
                MapSpriteRenderer.transform.localScale = Vector3.one;
            }
        }

        private static Vector3 WorldPositionFromNode(PathNode node) =>
            new(node.WorldX, node.WorldZ, 0f); // XZ → XY mapping

        private void PlaceOrMove(ref GameObject instance, GameObject prefab, PathNode position, Transform parent)
        {
            if (instance == null && prefab != null)
            {
                instance = Instantiate(prefab, parent);
                instance.name = prefab.name;
                // R7 — inject IGameLoop into the mediator(s) on the freshly
                // instantiated entity (safe: only used in death/spawn events).
                _resolver?.InjectGameObject(instance);
            }
            if (instance != null)
            {
                instance.transform.position = WorldPositionFromNode(position);
                instance.transform.SetParent(parent);
            }
        }

        private void CreatePathChain(MapData data)
        {
            if (PathPointPrefab == null || PathContainer == null) return;
            PathNode2D previous = null;
            PathNode2D firstPoint = null;

            foreach (var node in data.Path)
            {
                var go = Instantiate(PathPointPrefab, PathContainer);
                go.transform.position = WorldPositionFromNode(node);
                go.name = "PathPoint";
                var ptp = go.GetComponent<PathNode2D>();
                if (ptp != null)
                {
                    if (firstPoint == null) firstPoint = ptp;
                    if (previous != null) previous.SetNext(ptp);
                    previous = ptp;
                }
                _pathPoints.Add(go);
            }
            WireSpawnerToPath(firstPoint);
        }

        private void WireSpawnerToPath(PathNode2D firstPoint)
        {
            if (firstPoint == null || _spawnInstance == null) return;
            var spawner = _spawnInstance.GetComponent<SpawnEnemies2D>();
            if (spawner == null) return;
            Spawner = spawner;
            spawner.SetFirstPathPoint(firstPoint);
        }

        private void ClearPreviousGeneration()
        {
            foreach (var point in _pathPoints) if (point != null) DestroyImmediate(point);
            _pathPoints.Clear();
            if (_castilloInstance != null) { DestroyImmediate(_castilloInstance); _castilloInstance = null; }
            if (_spawnInstance != null) { DestroyImmediate(_spawnInstance); _spawnInstance = null; }
            Spawner = null;
            Castillo = null;

            // Defensive: destroy orphaned ROOT instances named like the entity
            // prefabs that a previous generation may have left in the scene
            // (e.g. transients dragged to (0,0,0)). Prefab assets are never
            // scene objects, so they are never matched. Live enemies are named
            // "Enemy2D(Clone)" and legitimately placed instances are parented,
            // so neither is ever touched here.
            var sceneObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var go in sceneObjects)
            {
                if (go.transform.parent != null) continue; // only root instances
                foreach (var name in OrphanPrefabNames)
                {
                    if (go.name != name) continue;
                    DestroyImmediate(go);
                    break;
                }
            }
        }
    }
}
