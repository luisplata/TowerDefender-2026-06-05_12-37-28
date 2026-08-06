using System;
using System.Collections.Generic;
using NUnit.Framework;
using TowerDefender.Application;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Legacy;
using TowerDefender.Infrastructure.Tower2D;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for slice 4, T3 (design D6): Bullet2D homing projectile.
    /// Deterministic: Tick(dt) is driven manually (never Update), targets are
    /// scripted transforms, and there is NO physics — the kill chain is
    /// bullet → enemy.TakeDamage → Died → NotifyEnemyKilled(reward) → Money.
    /// The real GameLoopUseCase plays IGameLoop so the money increase is
    /// verified end-to-end. Production destroys via DestroySelf() (immediate
    /// in edit mode), so destruction is asserted synchronously.
    /// </summary>
    public class Bullet2DTests
    {
        private readonly List<GameObject> _created = new();

        [SetUp]
        public void SetUp()
        {
            // Fresh scene hygiene: other EditMode tests share the editor scene.
            DestroyAll<Bullet2D>();
            DestroyAll<EnemyMediator2D>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created)
                if (go != null)
                    Object.DestroyImmediate(go);
            _created.Clear();
            DestroyAll<Bullet2D>();
            DestroyAll<EnemyMediator2D>();
        }

        // === T3: homing movement (MoveTowards, no physics) ===

        [Test]
        public void Tick_MoveTowards_MovesBulletTowardTarget()
        {
            var (bulletGo, bullet) = CreateBulletAt(Vector2.zero);
            var (_, enemy, _) = CreateEnemyAt(new Vector2(10f, 0f));
            bullet.Initialize(enemy, 1f, 2f);

            bullet.Tick(1f); // speed 2 * dt 1 -> moves 2 units toward (10,0)

            Assert.That(bulletGo.transform.position.x, Is.EqualTo(2f).Within(1e-4f),
                "a homing bullet must MoveTowards its target each tick");
            Assert.That(bulletGo.transform.position.y, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Tick_MultipleTicks_ClosesDistanceGradually()
        {
            var (bulletGo, bullet) = CreateBulletAt(Vector2.zero);
            var (_, enemy, _) = CreateEnemyAt(new Vector2(10f, 0f));
            bullet.Initialize(enemy, 1f, 2f);

            bullet.Tick(1f); // x -> 2
            Assert.That(bulletGo.transform.position.x, Is.EqualTo(2f).Within(1e-4f));

            bullet.Tick(1f); // x -> 4: homing closes distance over time
            Assert.That(bulletGo.transform.position.x, Is.EqualTo(4f).Within(1e-4f),
                "the bullet keeps homing across ticks instead of teleporting");
        }

        [Test]
        public void Tick_NotYetArrived_NoDamageAndNoDestroy()
        {
            var (bulletGo, bullet) = CreateBulletAt(Vector2.zero);
            var (_, enemy, loop) = CreateEnemyAt(new Vector2(10f, 0f));
            bullet.Initialize(enemy, 3f, 2f); // lethal damage, but too far to arrive

            bullet.Tick(1f); // moves to x=2, distance 8 > 0.1 arriveDistance

            Assert.That(bulletGo != null, Is.True, "a bullet that has not arrived must keep flying");
            Assert.That(loop.Money, Is.Zero, "no arrival -> no damage -> no reward");
        }

        // === T3: arrival -> TakeDamage(damage) once + self-destroy ===

        [Test]
        public void Tick_Arrival_NonLethal_AppliesDamageOnceAndDestroysBullet()
        {
            var (bulletGo, bullet) = CreateBulletAt(Vector2.zero);
            var (enemyGo, enemy, loop) = CreateEnemyAt(new Vector2(1f, 0f));
            bullet.Initialize(enemy, 1f, 8f); // non-lethal: 3 - 1 = 2

            bullet.Tick(1f); // speed 8 -> arrives (distance 1)

            Assert.That(enemy.CurrentHealth, Is.EqualTo(2f),
                "arrival must call TakeDamage(damage) exactly once (3 - 1 = 2; a second call would leave 1)");
            Assert.That(loop.Money, Is.Zero, "a non-lethal hit must not award the reward");
            Assert.That(bulletGo == null, Is.True, "the bullet must destroy itself after the hit");
            Assert.That(enemyGo != null, Is.True, "a non-lethal hit must leave the enemy alive");
        }

        [Test]
        public void Tick_Arrival_LethalDamage_KillsAwardsMoneyAndDestroysBoth()
        {
            var (bulletGo, bullet) = CreateBulletAt(Vector2.zero);
            var (enemyGo, enemy, loop) = CreateEnemyAt(new Vector2(1f, 0f));
            var diedCalls = 0;
            enemy.Died += _ => diedCalls++;
            bullet.Initialize(enemy, 3f, 8f); // lethal: 3 - 3 = 0

            bullet.Tick(1f); // arrival -> TakeDamage(3) -> Died + NotifyEnemyKilled(10)

            Assert.That(diedCalls, Is.EqualTo(1),
                "exactly one lethal hit -> exactly one Died (a second TakeDamage would fire it again)");
            Assert.That(loop.Money, Is.EqualTo(10f),
                "the kill chain must reach the money loop: reward 10");
            Assert.That(bulletGo == null, Is.True, "the bullet must destroy itself on arrival");
            Assert.That(enemyGo == null, Is.True, "the enemy died and must be destroyed");
        }

        // === T3: target dies en route -> no damage, self-destroy, no orphan ===

        [Test]
        public void Tick_TargetDestroyedEnRoute_BulletSelfDestructsWithoutDamageOrOrphan()
        {
            var (bulletGo, bullet) = CreateBulletAt(Vector2.zero);
            var (enemyGo, enemy, loop) = CreateEnemyAt(new Vector2(10f, 0f));
            var diedCalls = 0;
            enemy.Died += _ => diedCalls++;
            bullet.Initialize(enemy, 3f, 2f);

            bullet.Tick(1f); // homing in progress: x -> 2
            Assert.That(bulletGo.transform.position.x, Is.EqualTo(2f).Within(1e-4f),
                "the bullet must be homing before the target dies");
            Assert.That(bulletGo != null, Is.True, "the bullet is still in flight");

            Object.DestroyImmediate(enemyGo); // target dies mid-flight (Unity == null catches it)

            bullet.Tick(1f); // target null -> immediate self-destroy, no move, no damage

            Assert.That(diedCalls, Is.Zero, "a dead target must never take damage");
            Assert.That(loop.Money, Is.Zero, "a dead target must not award the reward");
            Assert.That(bulletGo == null, Is.True,
                "the orphaned bullet must destroy itself instead of flying forever");

            var leftovers = Object.FindObjectsByType<Bullet2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(leftovers, Is.Empty, "no orphan bullet may remain in the scene");
        }

        // === helpers ===

        private (GameObject go, Bullet2D bullet) CreateBulletAt(Vector2 position)
        {
            var go = new GameObject("TestBullet");
            go.transform.position = position;
            var bullet = go.AddComponent<Bullet2D>();
            _created.Add(go);
            return (go, bullet);
        }

        private (GameObject go, EnemyMediator2D enemy, GameLoopUseCase loop) CreateEnemyAt(Vector2 position)
        {
            var loop = new GameLoopUseCase(
                new GameLoopSettings { WinTimeSeconds = 60f, StartMoney = 0f }, // zero baseline: kill-chain reward assertions
                new FakeTimeService(),
                new FakeSceneNavigation());
            loop.NotifyConfigurationComplete(); // Loading -> Running (realistic loop state)

            var go = new GameObject("TestEnemy");
            go.transform.position = position;
            var enemy = go.AddComponent<EnemyMediator2D>();
            enemy.Inject(loop); // real IGameLoop so NotifyEnemyKilled reaches Money
            _created.Add(go);
            return (go, enemy, loop);
        }

        private static void DestroyAll<T>() where T : Component
        {
            var all = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var instance in all)
                if (instance != null)
                    Object.DestroyImmediate(instance.gameObject);
        }
    }
}
