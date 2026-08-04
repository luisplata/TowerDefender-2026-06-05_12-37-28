using System.Collections.Generic;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.Ports;
using UnityEngine;

// Type alias for the legacy PointToPath — resolved via GetComponent at runtime
// instead of a compile-time assembly reference, keeping Infrastructure decoupled
// from the legacy Assembly-CSharp assembly.

namespace TowerDefender.Infrastructure.UnityAdapters
{
    /// <summary>
    /// Renders MapData into the Unity scene using editor-placed references.
    /// Does NOT create GameObjects at runtime — only positions existing ones
    /// and creates PathPoint children under the PathContainer.
    ///
    /// Assigned via [SerializeField] in the Game scene (on MapFeatures or GameUI).
    /// </summary>
    public sealed class UnityTerrainRenderer : MonoBehaviour, IMapRenderer
    {
        [SerializeField] public Terrain Terrain;
        [SerializeField] public GameObject CastilloPrefab;
        [SerializeField] public GameObject SpawnPrefab;
        [SerializeField] public GameObject PathPointPrefab;
        [SerializeField] public Transform PathContainer;

        private GameObject _castilloInstance;
        private GameObject _spawnInstance;
        private readonly List<GameObject> _pathPoints = new();

        public void Render(MapData data)
        {
            ClearPreviousGeneration();

            ApplyHeights(data);
            PlaceOrMove(ref _castilloInstance, CastilloPrefab, data.CastlePosition, transform);
            PlaceOrMove(ref _spawnInstance, SpawnPrefab, data.SpawnPosition, transform);
            CreatePathChain(data);
        }

        private void ApplyHeights(MapData data)
        {
            if (Terrain == null || Terrain.terrainData == null)
                return;

            var terrainData = Terrain.terrainData;
            int resolution = terrainData.heightmapResolution;
            var heightsArray = new float[resolution, resolution];
            var config = data.Config;

            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                int gx = Mathf.Clamp(x, 0, config.Width - 1);
                int gy = Mathf.Clamp(z, 0, config.Height - 1);
                heightsArray[z, x] = data.Heights[gx, gy];
            }

            terrainData.SetHeights(0, 0, heightsArray);
        }

        private static Vector3 WorldPositionFromNode(PathNode node) =>
            new(node.WorldX, node.WorldY, node.WorldZ);

        private void PlaceOrMove(ref GameObject instance, GameObject prefab, PathNode position, Transform parent)
        {
            // Instantiate from prefab on first render
            if (instance == null && prefab != null)
            {
                instance = Instantiate(prefab, parent);
                instance.name = prefab.name;
            }

            if (instance != null)
            {
                instance.transform.position = WorldPositionFromNode(position);
                instance.transform.SetParent(parent);
            }
        }

        private void CreatePathChain(MapData data)
        {
            if (PathPointPrefab == null || PathContainer == null)
                return;

            // Use reflection to link the legacy PointToPath chain at runtime.
            // Infrastructure cannot compile-reference Assembly-CSharp (legacy scripts),
            // but the PathPoint prefab HAS a PointToPath component we need to wire up.
            const string componentName = "PointToPath";
            const string methodName = "SetNext";

            object previous = null;
            var methodCache = default(System.Reflection.MethodInfo);
            PointToPathLike firstPoint = null;

            foreach (var node in data.Path)
            {
                var go = Instantiate(PathPointPrefab, PathContainer);
                go.transform.position = WorldPositionFromNode(node);
                go.name = "PathPoint";

                // Resolve the legacy PointToPath component by string name
                var ptp = go.GetComponent(componentName);
                if (ptp != null)
                {
                    if (firstPoint == null)
                        firstPoint = new PointToPathLike { Component = ptp };

                    // Cache the SetNext method on first successful resolve
                    if (methodCache == null)
                        methodCache = ptp.GetType().GetMethod(methodName);

                    if (previous != null && methodCache != null)
                        methodCache.Invoke(previous, new[] { ptp });

                    previous = ptp;
                }

                _pathPoints.Add(go);
            }

            // Wire the chain head into the spawner so enemies follow the path
            WireSpawnerToPath(firstPoint);
        }

        /// <summary>
        /// Lightweight wrapper so the chain head can be passed around without
        /// a compile-time reference to the legacy PointToPath type.
        /// </summary>
        private sealed class PointToPathLike
        {
            public object Component;
        }

        private void WireSpawnerToPath(PointToPathLike firstPoint)
        {
            if (firstPoint?.Component == null || _spawnInstance == null)
                return;

            // Find the legacy SpawnEnemies component on the spawn instance
            var spawner = _spawnInstance.GetComponent("SpawnEnemies");
            if (spawner == null)
                return;

            var method = spawner.GetType().GetMethod("SetFirstPathPoint");
            method?.Invoke(spawner, new[] { firstPoint.Component });
        }

        private void ClearPreviousGeneration()
        {
            foreach (var point in _pathPoints)
            {
                if (point != null) DestroyImmediate(point);
            }
            _pathPoints.Clear();

            if (_castilloInstance != null)
            {
                DestroyImmediate(_castilloInstance);
                _castilloInstance = null;
            }

            if (_spawnInstance != null)
            {
                DestroyImmediate(_spawnInstance);
                _spawnInstance = null;
            }
        }
    }
}
