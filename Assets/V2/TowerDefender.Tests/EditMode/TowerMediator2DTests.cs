using System;
using System.Collections.Generic;
using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Config;
using TowerDefender.Infrastructure.Legacy;
using TowerDefender.Infrastructure.Tower2D;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for slice 2, T2: TowerMediator2D runtime behavior (design
    /// D5). Deterministic: Tick(dt) is driven manually (never Update), the clock
    /// is FakeTimeService, and state is a fake IGameState. Enemy acquisition uses
    /// the REAL Physics2D.OverlapCircleAll (spec T2 accepts it in EditMode)
    /// filtered by EnemyMediator2D; test colliders are created at fixed
    /// positions and Physics2D.SyncTransforms() keeps the edit-mode broadphase
    /// current before each tick.
    /// </summary>
    public class TowerMediator2DTests
    {
        private readonly List<GameObject> _created = new();

        [SetUp]
        public void SetUp()
        {
            // Fresh scene hygiene: other EditMode tests share the editor scene.
            DestroyAll<TowerMediator2D>();
            DestroyAll<EnemyMediator2D>();
            DestroyAll<Bullet2D>(); // PR 4: bullets spawned by Fire() are NOT in _created and leak
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created)
                if (go != null)
                    Object.DestroyImmediate(go);
            _created.Clear();
            DestroyAll<TowerMediator2D>();
            DestroyAll<EnemyMediator2D>();
            DestroyAll<Bullet2D>();
        }

        // === T2: acquisition ===

        [Test]
        public void Tick_EnemyWithinRange_AcquiresItAsTarget()
        {
            var tower = CreateTowerAt(Vector2.zero);
            var (enemyGo, enemy) = CreateEnemyAt(new Vector2(1f, 0f)); // distance 1 < Range 3

            Tick(tower, 0.1f);

            Assert.That(tower.CurrentTarget, Is.SameAs(enemy),
                "an enemy inside Range must be acquired as the current target");
        }

        [Test]
        public void Tick_NoEnemyWithinRange_NoTargetAndNoShot()
        {
            var tower = CreateTowerAt(Vector2.zero);

            Tick(tower, 2f); // plenty of cooldown time, but nothing to acquire

            Assert.That(tower.CurrentTarget, Is.Null, "no enemy -> no target");
            Assert.That(tower.ShotsFired, Is.Zero, "no enemy -> no shot");
        }

        [Test]
        public void Tick_MultipleEnemies_AcquiresClosest()
        {
            var tower = CreateTowerAt(Vector2.zero);
            var (_, farEnemy) = CreateEnemyAt(new Vector2(2.5f, 0f));
            var (_, nearEnemy) = CreateEnemyAt(new Vector2(1f, 0f));

            Tick(tower, 0.1f);

            Assert.That(tower.CurrentTarget, Is.SameAs(nearEnemy),
                "among multiple enemies in range the closest one must be targeted");
            Assert.That(tower.CurrentTarget, Is.Not.SameAs(farEnemy));
        }

        [Test]
        public void Tick_FiltersOutNonEnemyColliders()
        {
            var tower = CreateTowerAt(Vector2.zero);
            var (_, enemy) = CreateEnemyAt(new Vector2(2f, 0f));
            CreateWallAt(new Vector2(0.5f, 0f)); // closer collider WITHOUT EnemyMediator2D

            Tick(tower, 0.1f);

            Assert.That(tower.CurrentTarget, Is.SameAs(enemy),
                "colliders without EnemyMediator2D must be filtered out — the wall is ignored");
        }

        // === T2: cooldown (FakeTimeService-less: dt drives the accumulator) ===

        [Test]
        public void Tick_ElapsedBelowFireInterval_NoShot()
        {
            var tower = CreateTowerAt(Vector2.zero);
            CreateEnemyAt(new Vector2(1f, 0f));

            Tick(tower, 0.5f); // FireRate 1 -> interval 1s; 0.5 < 1

            Assert.That(tower.ShotsFired, Is.Zero, "0.5s accumulated < 1/FireRate -> no shot");
        }

        [Test]
        public void Tick_ElapsedAtLeastFireInterval_FiresOnceAndResetsCooldown()
        {
            var tower = CreateTowerAt(Vector2.zero);
            CreateEnemyAt(new Vector2(1f, 0f));

            Tick(tower, 2f); // >= 1/FireRate in ONE tick -> exactly one shot, then reset
            Assert.That(tower.ShotsFired, Is.EqualTo(1),
                "a single tick with dt >= 1/FireRate fires exactly one shot");

            Tick(tower, 0.5f); // reset proven: 0.5s is not enough for a second shot
            Assert.That(tower.ShotsFired, Is.EqualTo(1), "cooldown must have reset after firing");

            Tick(tower, 0.5f); // 0.5 + 0.5 = 1.0 -> second shot
            Assert.That(tower.ShotsFired, Is.EqualTo(2), "cooldown accumulates across ticks");
        }

        // === T2: Running-only gate ===

        [TestCase(GameState.Loading)]
        [TestCase(GameState.Won)]
        [TestCase(GameState.Lost)]
        public void Tick_StateNotRunning_DoesNotAct(GameState state)
        {
            var tower = CreateTowerAt(Vector2.zero, state);
            CreateEnemyAt(new Vector2(1f, 0f));

            Tick(tower, 2f);

            Assert.That(tower.CurrentTarget, Is.Null, $"in {state} the tower must not acquire a target");
            Assert.That(tower.ShotsFired, Is.Zero, $"in {state} the tower must not fire");
        }

        // === PR 4, T3: Fire() spawns the Bullet2D homing projectile (4.3) ===

        [Test]
        public void Tick_FireDue_SpawnsOneHomingBulletAtAcquiredTarget()
        {
            var tower = CreateTowerAt(Vector2.zero);
            var (_, enemy) = CreateEnemyAt(new Vector2(1f, 0f));
            tower.BulletPrefab = CreateBulletPrefab();

            Tick(tower, 2f); // >= 1/FireRate -> Fire()

            var bullets = FindSpawnedBullets();
            Assert.That(bullets.Length, Is.EqualTo(1),
                "exactly one bullet is spawned per shot (the prefab template is not a spawned bullet)");
            Assert.That(bullets[0].Target, Is.SameAs(enemy),
                "the spawned bullet homes to the acquired target");
            Assert.That(bullets[0].Damage, Is.EqualTo(_config.Damage),
                "the spawned bullet carries the config damage");
        }

        [Test]
        public void Tick_FireDue_NoBulletPrefabAssigned_FiresButSpawnsNothing()
        {
            var tower = CreateTowerAt(Vector2.zero);
            CreateEnemyAt(new Vector2(1f, 0f)); // bulletPrefab intentionally unassigned

            Tick(tower, 2f); // Fire() without a prefab

            Assert.That(tower.ShotsFired, Is.EqualTo(1), "the cooldown must still fire without a prefab");
            var bullets = Object.FindObjectsByType<Bullet2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(bullets, Is.Empty, "no prefab -> no bullet spawned, no crash");
        }

        [Test]
        public void Tick_FireDue_SpawnedBulletCompletesKillChainToMoney()
        {
            var config = ScriptableObject.CreateInstance<TowerConfig>();
            config.Damage = 3f; // lethal for maxHealth 3
            var tower = CreateTowerAt(Vector2.zero, config: config);
            var loop = new GameLoopUseCase(
                new GameLoopSettings { WinTimeSeconds = 60f, StartMoney = 0f }, // zero baseline: chain lands exactly +10
                new FakeTimeService(),
                new FakeSceneNavigation());
            loop.NotifyConfigurationComplete();
            var (_, enemy) = CreateEnemyAt(new Vector2(1f, 0f), loop);
            tower.BulletPrefab = CreateBulletPrefab();

            Tick(tower, 2f); // Fire() -> bullet spawned at the tower position

            var bullets = FindSpawnedBullets();
            Assert.That(bullets.Length, Is.EqualTo(1));
            bullets[0].Tick(1f); // speed 8 -> arrives -> TakeDamage(3) -> Died + NotifyEnemyKilled(10)

            Assert.That(loop.Money, Is.EqualTo(10f),
                "full kill chain: tower -> bullet -> enemy death -> +10 money");
        }

        // === helpers ===

        private readonly FakeGameState _state = new() { CurrentState = GameState.Running };
        private readonly TowerConfig _config = ScriptableObject.CreateInstance<TowerConfig>();

        /// <summary>Drives one deterministic tick with the edit-mode broadphase synced.</summary>
        private static void Tick(TowerMediator2D tower, float dt)
        {
            Physics2D.SyncTransforms(); // EditMode: broadphase reflects runtime-added colliders
            tower.Tick(dt);
        }

        private TowerMediator2D CreateTowerAt(Vector2 position, GameState state = GameState.Running, TowerConfig config = null)
        {
            _state.CurrentState = state;
            var go = new GameObject("TestTower");
            go.transform.position = position;
            go.AddComponent<SpriteRenderer>();
            var tower = go.AddComponent<TowerMediator2D>();
            tower.Inject(_state, new FakeTimeService(), config ?? _config);
            _created.Add(go);
            return tower;
        }

        private (GameObject go, EnemyMediator2D enemy) CreateEnemyAt(Vector2 position, IGameLoop loop = null)
        {
            var go = new GameObject("TestEnemy");
            go.transform.position = position;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<CircleCollider2D>();
            var enemy = go.AddComponent<EnemyMediator2D>();
            if (loop != null) enemy.Inject(loop); // T3 kill chain: real IGameLoop for money
            _created.Add(go);
            return (go, enemy);
        }

        /// <summary>Stand-in Bullet2D prefab (plain GO with the component, like the real prefab).</summary>
        private GameObject CreateBulletPrefab()
        {
            var go = new GameObject("TestBulletPrefab");
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<Bullet2D>();
            _created.Add(go);
            return go;
        }

        /// <summary>
        /// Bullets actually spawned by Fire() — the Object.Instantiate clones.
        /// The scene stands in for the prefab ASSET (which in production lives
        /// outside the scene), so its Bullet2D component must NOT be counted as
        /// a live bullet: clones carry Unity's "(Clone)" name suffix (PR 3
        /// CountTowerInstances precedent).
        /// </summary>
        private static Bullet2D[] FindSpawnedBullets()
        {
            var spawned = new List<Bullet2D>();
            foreach (var bullet in Object.FindObjectsByType<Bullet2D>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (bullet.gameObject.name.EndsWith("(Clone)"))
                    spawned.Add(bullet);
            return spawned.ToArray();
        }

        private void CreateWallAt(Vector2 position)
        {
            var go = new GameObject("TestWall");
            go.transform.position = position;
            go.AddComponent<CircleCollider2D>(); // collider WITHOUT EnemyMediator2D
            _created.Add(go);
        }

        private static void DestroyAll<T>() where T : Component
        {
            var all = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var instance in all)
                if (instance != null)
                    Object.DestroyImmediate(instance.gameObject);
        }

        private sealed class FakeGameState : IGameState
        {
            public GameState CurrentState { get; set; }
            public float Money { get; set; }
            public float RemainingTime { get; set; }
            public event Action<GameState> StateChanged;
            public event Action<float> MoneyChanged;
            public event Action<float> TimeChanged;
        }
    }
}
