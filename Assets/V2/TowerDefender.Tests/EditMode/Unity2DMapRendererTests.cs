using System.Collections.Generic;
using NUnit.Framework;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.ValueObjects;
using TowerDefender.Infrastructure.Legacy;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for Unity2DMapRenderer (Infrastructure layer).
    /// Verifies procedural texture generation (size, point filter, biome/path colors),
    /// 2D entity placement at (WorldX, WorldZ, 0), path chain creation, and idempotency.
    /// Replaces UnityTerrainRendererTests.
    /// </summary>
    public class Unity2DMapRendererTests
    {
        private const int Width = 64;
        private const int Height = 64;
        private const int Seed = 42;

        private static readonly Color PathColor = new(0.55f, 0.40f, 0.25f);
        private static readonly Color GrasslandColor = new(0.35f, 0.65f, 0.30f);
        private static readonly Color DeepWaterColor = new(0.10f, 0.30f, 0.60f);
        private static readonly Color PeakColor = new(0.90f, 0.90f, 0.90f);

        private GameObject _rendererGo;
        private Unity2DMapRenderer _renderer;
        private SpriteRenderer _mapSpriteRenderer;
        private GameObject _castilloPrefab;
        private GameObject _spawnPrefab;
        private GameObject _pathPointPrefab;
        private GameObject _pathContainer;

        [SetUp]
        public void SetUp()
        {
            var mapSpriteGo = new GameObject("MapSprite");
            _mapSpriteRenderer = mapSpriteGo.AddComponent<SpriteRenderer>();

            // Prefab-like GameObjects (stand-ins for real prefabs), kept ACTIVE
            // so the renderer's Instantiate() produces findable instances.
            _castilloPrefab = new GameObject("CastilloPrefab");
            _spawnPrefab = new GameObject("SpawnPrefab");
            _pathPointPrefab = new GameObject("PathPointPrefab");
            _pathContainer = new GameObject("PathContainer");

            _rendererGo = new GameObject("TestRenderer");
            _renderer = _rendererGo.AddComponent<Unity2DMapRenderer>();
            _renderer.MapSpriteRenderer = _mapSpriteRenderer;
            _renderer.CastilloPrefab = _castilloPrefab;
            _renderer.SpawnPrefab = _spawnPrefab;
            _renderer.PathPointPrefab = _pathPointPrefab;
            _renderer.PathContainer = _pathContainer.transform;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rendererGo);
            Object.DestroyImmediate(_mapSpriteRenderer.gameObject);
            Object.DestroyImmediate(_pathContainer);
            Object.DestroyImmediate(_spawnPrefab);
            Object.DestroyImmediate(_castilloPrefab);
            Object.DestroyImmediate(_pathPointPrefab);
        }

        [Test]
        public void Render_CreatesTexture_WithPointFilter()
        {
            var data = CreateMinimalMapData(0.45f);
            _renderer.Render(data);

            var tex = _renderer.MapSpriteRenderer.sprite.texture;
            Assert.That(tex, Is.Not.Null, "Renderer should assign a texture to the sprite");
            Assert.That(tex.filterMode, Is.EqualTo(FilterMode.Point),
                "Point filter is required for crisp pixel art (NF-4)");
        }

        [Test]
        public void Render_TextureSize_MatchesResolution()
        {
            var data = CreateMinimalMapData(0.45f);
            _renderer.Render(data);

            var tex = _renderer.MapSpriteRenderer.sprite.texture;
            Assert.That(tex.width, Is.EqualTo(512), "Width should equal TextureResolution (512)");
            Assert.That(tex.height, Is.EqualTo(512), "Height should equal TextureResolution (512)");
        }

        [Test]
        public void Render_PathCellsPaintedDirt()
        {
            var data = CreateMinimalMapData(0.45f); // grass everywhere else
            _renderer.Render(data);

            var tex = _renderer.MapSpriteRenderer.sprite.texture;
            int ppc = 512 / Width; // 8 px per cell

            // Path node at grid (16, 32) → block at (16*8, 32*8). Also proves the
            // texture is NOT mirrored: node.Y (row) must map to the same py index.
            AssertColor(tex.GetPixel(16 * ppc, 32 * ppc), PathColor, "path cell (16,32) should be dirt");
            AssertColor(tex.GetPixel(16 * ppc + ppc - 1, 32 * ppc + ppc - 1), PathColor, "path block corner should be dirt");
        }

        [Test]
        public void Render_BiomeColors_AppliedToTexture_Grassland()
        {
            var data = CreateMinimalMapData(0.45f); // grassland height band
            _renderer.Render(data);

            var tex = _renderer.MapSpriteRenderer.sprite.texture;
            int ppc = 512 / Width;

            // Sample cells far from the path row (row 32 → py 256)
            AssertColor(tex.GetPixel(4 * ppc, 8 * ppc), GrasslandColor, "cell (4,8) should be grassland");
            AssertColor(tex.GetPixel(48 * ppc, 16 * ppc), GrasslandColor, "cell (48,16) should be grassland");
        }

        [Test]
        public void Render_BiomeColors_DeepWaterPixel()
        {
            var data = CreateMinimalMapData(0.05f); // deep water band (< 0.16)
            _renderer.Render(data);

            var tex = _renderer.MapSpriteRenderer.sprite.texture;
            AssertColor(tex.GetPixel(4 * 8, 8 * 8), DeepWaterColor, "cell (4,8) should be deep water");
        }

        [Test]
        public void Render_BiomeColors_PeakPixel()
        {
            var data = CreateMinimalMapData(0.90f); // peak band (>= 0.84)
            _renderer.Render(data);

            var tex = _renderer.MapSpriteRenderer.sprite.texture;
            AssertColor(tex.GetPixel(4 * 8, 8 * 8), PeakColor, "cell (4,8) should be peak");
        }

        [Test]
        public void Render_CastilloAtWorldXZ_WithZeroZ()
        {
            var data = CreateMinimalMapData(0.45f);
            _renderer.Render(data);

            var castillo = FindChildByName(_rendererGo.transform, "CastilloPrefab");
            Assert.That(castillo, Is.Not.Null, "Castillo should be instantiated from prefab");

            var expected = new Vector3(
                data.CastlePosition.WorldX,
                data.CastlePosition.WorldZ,
                0f);
            Assert.That(castillo.transform.position, Is.EqualTo(expected).Within(0.01f),
                "2D position must be (WorldX, WorldZ, 0)");
        }

        [Test]
        public void Render_SpawnAtWorldXZ_WithZeroZ()
        {
            var data = CreateMinimalMapData(0.45f);
            _renderer.Render(data);

            var spawn = FindChildByName(_rendererGo.transform, "SpawnPrefab");
            Assert.That(spawn, Is.Not.Null, "Spawn should be instantiated from prefab");

            var expected = new Vector3(
                data.SpawnPosition.WorldX,
                data.SpawnPosition.WorldZ,
                0f);
            Assert.That(spawn.transform.position, Is.EqualTo(expected).Within(0.01f),
                "2D position must be (WorldX, WorldZ, 0)");
        }

        [Test]
        public void Render_CreatesPathPointsUnderPathContainer()
        {
            var data = CreateMinimalMapData(0.45f);
            _renderer.Render(data);

            // Should create one child per path node under PathContainer
            var children = _pathContainer.GetComponentsInChildren<Transform>(true);
            var childCount = children.Length - 1; // subtract the container itself

            Assert.That(childCount, Is.EqualTo(data.Path.Count),
                "Should create one PathPoint child per path node");
        }

        [Test]
        public void Render_Idempotent_ClearsPrevious()
        {
            var data = CreateMinimalMapData(0.45f);

            _renderer.Render(data);
            var firstCastillo = FindChildByName(_rendererGo.transform, "CastilloPrefab");
            Assert.That(firstCastillo, Is.Not.Null, "First Castillo should be instantiated");

            _renderer.Render(data);
            var allCastillos = FindAllChildrenByName(_rendererGo.transform, "CastilloPrefab");
            Assert.That(allCastillos.Count, Is.EqualTo(1),
                "Previous Castillo instance should be destroyed on re-render");

            // Path points must also be cleared, not accumulated across re-renders
            var children = _pathContainer.GetComponentsInChildren<Transform>(true);
            Assert.That(children.Length - 1, Is.EqualTo(data.Path.Count),
                "Path points should not accumulate across re-renders");
        }

        [Test]
        public void Render_CleansOrphanedInstances()
        {
            // Transient root instances named like the entity prefabs, left behind
            // at (0,0,0) by a previous generation, must be destroyed on Render.
            var orphanCastillo = new GameObject("Castillo2D");
            var orphanSpawn = new GameObject("Spawn2D");
            var orphanPathPoint = new GameObject("PathPoint2D");
            var orphanEnemy = new GameObject("Enemy2D");

            try
            {
                _renderer.Render(CreateMinimalMapData(0.45f));

                Assert.That(GameObject.Find("Castillo2D"), Is.Null,
                    "Orphaned root Castillo2D should be destroyed");
                Assert.That(GameObject.Find("Spawn2D"), Is.Null,
                    "Orphaned root Spawn2D should be destroyed");
                Assert.That(GameObject.Find("PathPoint2D"), Is.Null,
                    "Orphaned root PathPoint2D should be destroyed");
                Assert.That(GameObject.Find("Enemy2D"), Is.Null,
                    "Orphaned root Enemy2D should be destroyed");

                // The renderer's own generation must survive untouched
                Assert.That(FindChildByName(_rendererGo.transform, "CastilloPrefab"), Is.Not.Null,
                    "Renderer's own Castillo instance should still exist");
            }
            finally
            {
                if (orphanCastillo != null) Object.DestroyImmediate(orphanCastillo);
                if (orphanSpawn != null) Object.DestroyImmediate(orphanSpawn);
                if (orphanPathPoint != null) Object.DestroyImmediate(orphanPathPoint);
                if (orphanEnemy != null) Object.DestroyImmediate(orphanEnemy);
            }
        }

        [Test]
        public void Render_KeepsParentedAndUnrelatedRootObjects()
        {
            // Triangulation: the defensive cleanup must ONLY destroy ROOT objects
            // whose names match the entity prefabs. A legitimately parented
            // instance (created by the renderer) and an unrelated root object
            // must survive untouched.
            var parentedCastillo = new GameObject("Castillo2D");
            parentedCastillo.transform.SetParent(_rendererGo.transform);
            var unrelated = new GameObject("UnrelatedRoot");

            try
            {
                _renderer.Render(CreateMinimalMapData(0.45f));

                Assert.That(parentedCastillo.transform.parent, Is.EqualTo(_rendererGo.transform),
                    "Parented Castillo2D should keep its parent (not be destroyed)");
                Assert.That(GameObject.Find("UnrelatedRoot"), Is.Not.Null,
                    "Unrelated root object should NOT be destroyed");
            }
            finally
            {
                if (parentedCastillo != null) Object.DestroyImmediate(parentedCastillo);
                if (unrelated != null) Object.DestroyImmediate(unrelated);
            }
        }

        [Test]
        public void Render_ExposesCastilloSeam_AsPlacedInstance()
        {
            // H10 — the prefab carries a real CastilloMediator2D, so the seam
            // (mirror of Spawner) must reference the placed instance's mediator.
            _castilloPrefab.AddComponent<CastilloMediator2D>();
            var data = CreateMinimalMapData(0.45f);

            _renderer.Render(data);

            var placed = FindChildByName(_rendererGo.transform, "CastilloPrefab").GetComponent<CastilloMediator2D>();
            Assert.That(_renderer.Castillo, Is.Not.Null,
                "Castillo seam should be set after the castle is placed");
            Assert.That(_renderer.Castillo, Is.EqualTo(placed),
                "Castillo seam should reference the placed instance's mediator");
        }

        [Test]
        public void Render_NullsCastilloSeam_WhenCastleNotPlaced()
        {
            // Triangulation (H10): after a generation whose castle is gone, the
            // seam must be null (cleanup path), never a stale reference to a
            // destroyed instance — and it must not throw.
            _castilloPrefab.AddComponent<CastilloMediator2D>();
            var data = CreateMinimalMapData(0.45f);
            _renderer.Render(data);
            Assert.That(_renderer.Castillo, Is.Not.Null, "precondition: castle placed exposes the seam");

            _renderer.CastilloPrefab = null; // next generation has no castle
            _renderer.Render(data);

            Assert.That(_renderer.Castillo, Is.Null,
                "Castillo seam must be null after cleanup when no castle is placed");
        }

        private static void AssertColor(Color actual, Color expected, string message)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(0.003f), $"{message} (r)");
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(0.003f), $"{message} (g)");
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(0.003f), $"{message} (b)");
        }

        private static GameObject FindChildByName(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                    return child.gameObject;
            }
            return null;
        }

        private static List<GameObject> FindAllChildrenByName(Transform parent, string name)
        {
            var result = new List<GameObject>();
            foreach (Transform child in parent)
            {
                if (child.name == name)
                    result.Add(child.gameObject);
            }
            return result;
        }

        private static MapData CreateMinimalMapData(float uniformHeight)
        {
            var config = new MapConfig(Seed, Width, Height);
            var heights = new float[Width, Height];
            for (int x = 0; x < Width; x++)
            for (int z = 0; z < Height; z++)
                heights[x, z] = uniformHeight;

            // Straight horizontal path along row 32 from x=0 to x=63.
            // World coords point to the CENTER of each cell (matches the
            // cell-center convention of FastNoiseMapGenerator.ConvertToPathNode).
            int centerY = Height / 2;
            var path = new List<PathNode>();
            for (int x = 0; x < Width; x++)
            {
                float worldX = (x + 0.5f) * config.TerrainScale;
                float worldZ = (centerY + 0.5f) * config.TerrainScale;
                path.Add(new PathNode(x, centerY, worldX, worldZ, 0f));
            }

            var spawn = path[0];
            var castle = path[^1];
            return new MapData(config, heights, path, castle, spawn);
        }
    }
}
