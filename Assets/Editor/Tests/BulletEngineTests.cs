using System;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Scritps;
using Object = UnityEngine.Object;

namespace Editor.Tests
{
    public class BulletEngineTests
    {
        [Test]
        public void Factory_CreatesDirectToTargetEngine_ReturnsCorrectType()
        {
            var bulletGO = new GameObject();
            var bullet = bulletGO.AddComponent<Bullet>();
            var enemyGO = new GameObject();
            var enemy = enemyGO.AddComponent<EnemyMediator>();

            var engine = BulletEngineFactory.Create(BulletEngineType.DirectToTarget, bullet, enemy);

            Assert.IsNotNull(engine, "Factory should return a non-null engine");
            Assert.IsInstanceOf<DirectToTargetEngine>(engine,
                "Factory should create DirectToTargetEngine for DirectToTarget type");

            Object.DestroyImmediate(bulletGO);
            Object.DestroyImmediate(enemyGO);
        }

        [Test]
        public void Factory_CreatesChaseTargetEngine_ReturnsCorrectType()
        {
            var bulletGO = new GameObject();
            var bullet = bulletGO.AddComponent<Bullet>();
            var enemyGO = new GameObject();
            var enemy = enemyGO.AddComponent<EnemyMediator>();

            var engine = BulletEngineFactory.Create(BulletEngineType.ChaseTarget, bullet, enemy);

            Assert.IsNotNull(engine, "Factory should return a non-null engine");
            Assert.IsInstanceOf<ChaseTargetEngine>(engine,
                "Factory should create ChaseTargetEngine for ChaseTarget type");

            Object.DestroyImmediate(bulletGO);
            Object.DestroyImmediate(enemyGO);
        }

        [Test]
        public void DirectToTarget_Update_CalculatesDirectionFromSnapshot()
        {
            var bulletGO = new GameObject();
            bulletGO.transform.position = Vector3.zero;
            var bullet = bulletGO.AddComponent<Bullet>();

            var enemyGO = new GameObject();
            enemyGO.transform.position = new Vector3(10, 0, 0);
            var enemy = enemyGO.AddComponent<EnemyMediator>();

            var so = new SerializedObject(bullet);
            var speedProp = so.FindProperty("speed");
            speedProp.floatValue = 10f;
            so.ApplyModifiedProperties();

            // Create DirectToTarget engine — snapshots direction from (0,0,0) to (10,0,0) = (1,0,0)
            var engine = BulletEngineFactory.Create(BulletEngineType.DirectToTarget, bullet, enemy);

            // Move enemy to a completely different position — engine should NOT chase
            enemyGO.transform.position = new Vector3(0, 0, 10);

            // Act
            engine.Update(bullet, 0.1f);

            // Assert — bullet moved toward snapshot position (10,0,0), NOT toward (0,0,10)
            // Direction (1,0,0) * speed 10 * delta 0.1 = (1,0,0)
            Assert.AreEqual(1f, bullet.transform.position.x, 0.001f,
                "Bullet should move along X toward snapshot position (10,0,0)");
            Assert.AreEqual(0f, bullet.transform.position.z, 0.001f,
                "Bullet Z should not change — engine should use fixed snapshot direction, not chase");

            Object.DestroyImmediate(bulletGO);
            Object.DestroyImmediate(enemyGO);
        }

        [Test]
        public void ChaseTarget_Update_ChasesMovingEnemy()
        {
            var bulletGO = new GameObject();
            bulletGO.transform.position = Vector3.zero;
            var bullet = bulletGO.AddComponent<Bullet>();

            var enemyGO = new GameObject();
            enemyGO.transform.position = new Vector3(10, 0, 0);
            var enemy = enemyGO.AddComponent<EnemyMediator>();

            var so = new SerializedObject(bullet);
            var speedProp = so.FindProperty("speed");
            speedProp.floatValue = 10f;
            so.ApplyModifiedProperties();

            var engine = BulletEngineFactory.Create(BulletEngineType.ChaseTarget, bullet, enemy);

            // Frame 1: bullet moves toward enemy at (10,0,0) → direction (1,0,0)
            engine.Update(bullet, 0.1f);
            // bullet now at (1, 0, 0)

            // Move enemy to a new position
            enemyGO.transform.position = new Vector3(1, 0, 10);

            // Frame 2: engine should recalculate direction toward enemy's new position
            engine.Update(bullet, 0.1f);

            // Assert — bullet moved in X (from frame 1) and Z (from frame 2, toward new enemy position)
            // Frame 1: (1,0,0) * 10 * 0.1 = +1 X
            // Frame 2: direction from (1,0,0) to (1,0,10) = (0,0,1) → (0,0,1) * 10 * 0.1 = +1 Z
            Assert.AreEqual(1f, bullet.transform.position.x, 0.001f,
                "Bullet should have moved 1 unit along X from first frame toward original enemy");
            Assert.AreEqual(1f, bullet.transform.position.z, 0.001f,
                "Bullet should have moved 1 unit along Z from second frame, chasing enemy's new position");

            Object.DestroyImmediate(bulletGO);
            Object.DestroyImmediate(enemyGO);
        }

        [Test]
        public void ChaseTarget_Update_NullTarget_SafeNoOp()
        {
            var bulletGO = new GameObject();
            bulletGO.transform.position = Vector3.zero;
            var bullet = bulletGO.AddComponent<Bullet>();

            var enemyGO = new GameObject();
            enemyGO.transform.position = new Vector3(10, 0, 0);
            var enemy = enemyGO.AddComponent<EnemyMediator>();

            var so = new SerializedObject(bullet);
            var speedProp = so.FindProperty("speed");
            speedProp.floatValue = 10f;
            so.ApplyModifiedProperties();

            var engine = BulletEngineFactory.Create(BulletEngineType.ChaseTarget, bullet, enemy);

            // Frame 1: establish last known direction (1,0,0)
            engine.Update(bullet, 0.1f);

            // Destroy the target
            Object.DestroyImmediate(enemyGO);

            // Act — should not throw with null target
            Assert.DoesNotThrow(() => engine.Update(bullet, 0.1f),
                "Update should not throw NullReferenceException when target is destroyed");

            // Assert — bullet continued in last known +X direction, no Z movement
            Assert.AreEqual(2f, bullet.transform.position.x, 0.001f,
                "Bullet should continue moving along X using last known direction");
            Assert.AreEqual(0f, bullet.transform.position.z, 0.001f,
                "Bullet Z should not change — last known direction had no Z component");

            Object.DestroyImmediate(bulletGO);
        }

        [Test]
        public void Factory_UnknownEnum_ThrowsArgumentOutOfRangeException()
        {
            var bulletGO = new GameObject();
            var bullet = bulletGO.AddComponent<Bullet>();
            var enemyGO = new GameObject();
            var enemy = enemyGO.AddComponent<EnemyMediator>();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BulletEngineFactory.Create((BulletEngineType)99, bullet, enemy),
                "Factory should throw ArgumentOutOfRangeException for unknown enum values");

            Object.DestroyImmediate(bulletGO);
            Object.DestroyImmediate(enemyGO);
        }
    }
}
