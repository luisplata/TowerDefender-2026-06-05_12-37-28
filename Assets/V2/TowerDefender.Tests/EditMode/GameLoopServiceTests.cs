using System.Reflection;
using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.GameLoop;
using TowerDefender.Infrastructure.Legacy;
using TowerDefender.Infrastructure.UnityAdapters;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests
{
    /// <summary>
    /// PR 1b 2.2 + PR 1c 3.5 — GameLoopService (ITickable) delegates Tick to the
    /// use-case (R3) and stops the enemy spawner when the loop reaches Won (R6).
    /// </summary>
    public class GameLoopServiceTests
    {
        private const float WinTime = 2f;
        private FakeTimeService _time;
        private FakeSceneNavigation _navigation;
        private GameLoopUseCase _loop;
        private GameObject _rendererGo;
        private Unity2DMapRenderer _renderer;

        [SetUp]
        public void SetUp()
        {
            _time = new FakeTimeService { DeltaTime = 1f };
            _navigation = new FakeSceneNavigation();
            _loop = new GameLoopUseCase(new GameLoopSettings { WinTimeSeconds = WinTime }, _time, _navigation);
            _rendererGo = new GameObject("TestRenderer");
            _renderer = _rendererGo.AddComponent<Unity2DMapRenderer>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rendererGo);
            DestroyAll<EnemyMediator2D>();
            DestroyAll<SpawnEnemies2D>();
            DestroyAll<PathNode2D>();
        }

        private static void DestroyAll<T>() where T : Component
        {
            var all = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var instance in all)
                if (instance != null)
                    Object.DestroyImmediate(instance.gameObject);
        }

        [Test]
        public void Tick_AdvancesTimer_StaysRunningThenWon() // X<N → Running; N → Won
        {
            _loop.NotifyConfigurationComplete();
            var service = new GameLoopService(_loop, _loop, _renderer);
            service.Tick(); // t = 1s < 2s
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Running));
            service.Tick(); // t = 2s >= WinTime
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Won), "Tick must delegate to the use-case timer");
        }

        [Test]
        public void Tick_WhileLoading_DoesNotAdvanceSurvivalTimer() // triangulation: gated to Running
        {
            var service = new GameLoopService(_loop, _loop, _renderer);
            service.Tick();
            service.Tick();
            Assert.That(_loop.CurrentState, Is.EqualTo(GameState.Loading), "Timer is gated to Running");
        }

        [Test]
        public void Won_StopsSpawner_NoEnemiesSpawnAfterwards() // R6 wiring (3.5)
        {
            var spawner = CreateWiredSpawner(_renderer);
            _loop.NotifyConfigurationComplete();
            var service = new GameLoopService(_loop, _loop, _renderer);

            service.Tick(); // t = 1s → Running
            service.Tick(); // t = 2s → Won → StateChanged → Spawner.Stop()

            var before = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None).Length;
            InvokeSpawnEnemy(spawner);
            var after = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None).Length;

            Assert.That(after, Is.EqualTo(before),
                "After Won the spawner must be stopped — no new enemy may spawn (R6)");
        }

        [Test]
        public void Running_DoesNotStopSpawner_UntilWon() // triangulation: Stop only fires on Won
        {
            var spawner = CreateWiredSpawner(_renderer);
            _loop.NotifyConfigurationComplete();
            var service = new GameLoopService(_loop, _loop, _renderer);

            service.Tick(); // t = 1s → still Running

            var before = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None).Length;
            InvokeSpawnEnemy(spawner);
            var after = Object.FindObjectsByType<EnemyMediator2D>(FindObjectsSortMode.None).Length;

            Assert.That(after, Is.EqualTo(before + 1),
                "While Running the spawner must still spawn — Stop must only fire on Won (R6)");
        }

        private static SpawnEnemies2D CreateWiredSpawner(Unity2DMapRenderer renderer)
        {
            var spawnerGo = new GameObject("Spawn2DTest");
            var spawner = spawnerGo.AddComponent<SpawnEnemies2D>();

            var enemyPrefabGo = new GameObject("Enemy2DPrefabStandIn");
            enemyPrefabGo.transform.position = new Vector3(100f, 100f, 100f);
            var rb = enemyPrefabGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var enemyPrefab = enemyPrefabGo.AddComponent<EnemyMediator2D>();

            var pathGo = new GameObject("PathNode");
            var pathNode = pathGo.AddComponent<PathNode2D>();

            SetSerializedField(spawner, "enemyPrefab", enemyPrefab);
            SetSerializedField(spawner, "pointToPath", pathNode);
            renderer.Spawner = spawner;
            return spawner;
        }

        private static void SetSerializedField(object instance, string fieldName, object value)
        {
            var field = instance.GetType().GetField(fieldName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(field, Is.Not.Null, $"Serialized field '{fieldName}' must exist");
            field.SetValue(instance, value);
        }

        private static void InvokeSpawnEnemy(SpawnEnemies2D spawner)
        {
            var method = typeof(SpawnEnemies2D).GetMethod("SpawnEnemy",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(method, Is.Not.Null, "SpawnEnemy must exist");
            method.Invoke(spawner, null);
        }
    }
}
