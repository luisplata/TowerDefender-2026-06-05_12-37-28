using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Scritps;
using Object = UnityEngine.Object;

namespace Editor.Tests
{
    /// <summary>
    /// EditMode tests for CastilloMediator2D (2D counterpart of legacy CastilloMediator).
    /// Mirrors the pattern of CastilloMediatorTests: fake IGameLoop in ServiceLocator,
    /// reflection for private trigger methods, Time.timeScale restore in teardown.
    /// Destroy() on the enemy logs an error in edit mode — LogAssert.Expect proves
    /// the enemy-destroy code path executed (physical destruction is play-mode behavior).
    /// </summary>
    public class CastilloMediator2DTests
    {
        private GameObject _castilloGO;
        private CastilloMediator2D _castillo;
        private float _originalTimeScale;
        private FakeGameLoop _fakeGameLoop;
        private FieldInfo _currentHealthField;
        private FieldInfo _isDeadField;
        private MethodInfo _takeDamageMethod;
        private MethodInfo _onTriggerEnter2DMethod;
        private readonly List<GameObject> _createdGOs = new List<GameObject>();

        [SetUp]
        public void Setup()
        {
            _originalTimeScale = Time.timeScale;
            Time.timeScale = 1f; // known starting point — game-over tests assert 1 → 0
            ServiceLocator.ClearAll();

            _fakeGameLoop = new FakeGameLoop();
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            _castilloGO = new GameObject("Castillo2DTest");
            _castillo = _castilloGO.AddComponent<CastilloMediator2D>();

            var so = new SerializedObject(_castillo);
            var maxHealthProp = so.FindProperty("maxHealth");
            maxHealthProp.floatValue = 10f;
            so.ApplyModifiedProperties();

            var castilloType = typeof(CastilloMediator2D);
            _currentHealthField = castilloType.GetField("_currentHealth",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _isDeadField = castilloType.GetField("_isDead",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _takeDamageMethod = castilloType.GetMethod("TakeDamage",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _onTriggerEnter2DMethod = castilloType.GetMethod("OnTriggerEnter2D",
                BindingFlags.NonPublic | BindingFlags.Instance);

            // Call Awake manually (not called automatically in Edit Mode tests)
            var awakeMethod = castilloType.GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            awakeMethod.Invoke(_castillo, null);
        }

        [TearDown]
        public void Teardown()
        {
            Time.timeScale = _originalTimeScale;
            ServiceLocator.ClearAll();
            foreach (var go in _createdGOs)
                if (go != null)
                    Object.DestroyImmediate(go);
            _createdGOs.Clear();
            if (_castilloGO != null)
                Object.DestroyImmediate(_castilloGO);
        }

        private float CurrentHealth => (float)_currentHealthField.GetValue(_castillo);

        private void InvokeTakeDamage(float amount)
            => _takeDamageMethod.Invoke(_castillo, new object[] { amount });

        private void InvokeTrigger(Collider2D other)
            => _onTriggerEnter2DMethod.Invoke(_castillo, new object[] { other });

        private GameObject CreateEnemy(float damage, bool addCollider)
        {
            var enemyGO = new GameObject("TestEnemy2D");
            enemyGO.transform.position = new Vector3(5f, 0f, 0f);
            var rigidbody = enemyGO.AddComponent<Rigidbody2D>();
            rigidbody.bodyType = RigidbodyType2D.Kinematic;
            var enemy = enemyGO.AddComponent<EnemyMediator2D>();
            if (damage != 1f)
            {
                var so = new SerializedObject(enemy);
                var damageProp = so.FindProperty("damage");
                damageProp.floatValue = damage;
                so.ApplyModifiedProperties();
            }
            if (addCollider)
                enemyGO.AddComponent<BoxCollider2D>();
            _createdGOs.Add(enemyGO);
            return enemyGO;
        }

        // === Awake / ServiceLocator ===

        [Test]
        public void Awake_SetsCurrentHealthToMaxHealth()
        {
            Assert.AreEqual(10f, CurrentHealth, 0.001f,
                "Current health should equal max health after Awake");
        }

        [Test]
        public void Awake_RegistersICastilloHealthInServiceLocator()
        {
            var retrieved = ServiceLocator.Get<ICastilloHealth>();
            Assert.IsNotNull(retrieved,
                "ICastilloHealth should be registered in ServiceLocator after Awake");
            Assert.AreSame(_castillo, retrieved,
                "ServiceLocator should return the same CastilloMediator2D instance");
        }

        [Test]
        public void Implements_ICastilloHealth_Interface()
        {
            Assert.IsNotNull(_castillo as ICastilloHealth,
                "CastilloMediator2D should implement ICastilloHealth");
        }

        // === TakeDamage ===

        [Test]
        public void TakeDamage_ReducesHealth_AndFiresHealthChanged()
        {
            var healthInterface = _castillo as ICastilloHealth;
            float firedValue = 0f;
            bool eventFired = false;
            healthInterface.HealthChanged += (val) => { firedValue = val; eventFired = true; };

            InvokeTakeDamage(3f);

            Assert.AreEqual(7f, CurrentHealth, 0.001f,
                "Health should be reduced by damage amount (10 - 3 = 7)");
            Assert.IsTrue(eventFired,
                "HealthChanged should fire when TakeDamage is called");
            Assert.AreEqual(7f, firedValue, 0.001f,
                "HealthChanged should fire with the new health value (7)");
        }

        [Test]
        public void TakeDamage_MultipleHits_Accumulates()
        {
            InvokeTakeDamage(3f);
            InvokeTakeDamage(2f);
            InvokeTakeDamage(4f);

            Assert.AreEqual(1f, CurrentHealth, 0.001f,
                "Health should accumulate damage: 10 - 3 - 2 - 4 = 1");
        }

        [Test]
        public void TakeDamage_ZeroDamage_DoesNothing()
        {
            var healthInterface = _castillo as ICastilloHealth;
            bool eventFired = false;
            healthInterface.HealthChanged += (val) => eventFired = true;

            InvokeTakeDamage(0f);

            Assert.AreEqual(10f, CurrentHealth, 0.001f,
                "Health should not change when damage is zero");
            Assert.IsFalse(eventFired,
                "HealthChanged should NOT fire when damage is zero");
            Assert.AreEqual(1f, Time.timeScale, 0.001f,
                "Time.timeScale should stay 1 — game-over should not trigger");
            Assert.IsFalse((bool)_isDeadField.GetValue(_castillo),
                "_isDead should remain false — game over should not trigger");
        }

        [Test]
        public void TakeDamage_Lethal_TriggersGameOver()
        {
            InvokeTakeDamage(10f); // damage == maxHealth

            Assert.AreEqual(0f, CurrentHealth, 0.001f,
                "Health should be 0 after taking damage equal to max health");
            Assert.IsTrue((bool)_isDeadField.GetValue(_castillo),
                "_isDead should be true after health reaches zero");
            Assert.AreEqual(0f, Time.timeScale, 0.001f,
                "Time.timeScale should be 0 when game is over (was 1 before the hit)");
            Assert.IsTrue(_fakeGameLoop.IsGameOver,
                "FakeGameLoop.IsGameOver should become true after lethal damage");
        }

        [Test]
        public void TakeDamage_Overkill_ClampsToZero()
        {
            InvokeTakeDamage(20f);

            Assert.AreEqual(0f, CurrentHealth, 0.001f,
                "Health should be clamped to 0, never go negative");
        }

        [Test]
        public void TakeDamage_Lethal_FiresHealthChangedWithZero()
        {
            var healthInterface = _castillo as ICastilloHealth;
            float firedValue = -1f;
            bool eventFired = false;
            healthInterface.HealthChanged += (val) => { firedValue = val; eventFired = true; };

            InvokeTakeDamage(10f);

            Assert.IsTrue(eventFired, "HealthChanged should fire on lethal damage");
            Assert.AreEqual(0f, firedValue, 0.001f,
                "HealthChanged should fire with 0 when health reaches zero");
        }

        [Test]
        public void TakeDamage_AfterDeath_DoesNotFireHealthChanged()
        {
            var healthInterface = _castillo as ICastilloHealth;
            InvokeTakeDamage(10f); // lethal

            bool eventFired = false;
            healthInterface.HealthChanged += (val) => eventFired = true;

            InvokeTakeDamage(5f); // hit after death

            Assert.IsFalse(eventFired,
                "HealthChanged should NOT fire after Castillo is already dead");
        }

        // === OnTriggerEnter2D ===

        [Test]
        public void OnTriggerEnter2D_WithEnemy_DamagesCastle()
        {
            var enemyGO = CreateEnemy(damage: 1f, addCollider: true);
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));

            InvokeTrigger(enemyGO.GetComponent<Collider2D>());

            Assert.AreEqual(9f, CurrentHealth, 0.001f,
                "Castle health should drop by the enemy damage (10 - 1 = 9)");
        }

        [Test]
        public void OnTriggerEnter2D_WithEnemy_CustomDamage()
        {
            var enemyGO = CreateEnemy(damage: 3f, addCollider: true);
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));

            InvokeTrigger(enemyGO.GetComponent<Collider2D>());

            Assert.AreEqual(7f, CurrentHealth, 0.001f,
                "Castle health should drop by the enemy damage (10 - 3 = 7)");
        }

        [Test]
        public void OnTriggerEnter2D_WithEnemy_InvokesDestroyOnEnemy()
        {
            var enemyGO = CreateEnemy(damage: 1f, addCollider: true);

            // Destroy() is a no-op that logs an error in edit mode. Expecting the log
            // proves Destroy(other.gameObject) executed — the enemy-removal code path.
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            InvokeTrigger(enemyGO.GetComponent<Collider2D>());

            Assert.AreEqual(9f, CurrentHealth, 0.001f,
                "Castle should have taken the enemy's damage");
        }

        [Test]
        public void OnTriggerEnter2D_WithoutEnemy_Ignores()
        {
            var otherGO = new GameObject("NotAnEnemy");
            otherGO.AddComponent<BoxCollider2D>();
            _createdGOs.Add(otherGO);

            InvokeTrigger(otherGO.GetComponent<Collider2D>());

            Assert.AreEqual(10f, CurrentHealth, 0.001f,
                "Castle health should not change when the trigger has no EnemyMediator2D");
        }

        private class FakeGameLoop : IGameLoop
        {
            public float Money { get; set; }
            public bool IsGameOver { get; set; }
            public bool IsVictory { get; set; }
            public int CurrentWave { get; set; }
            public int TotalWaves { get; set; }
            public event Action<float> MoneyChanged;
            public event Action<int, int> WaveChanged;
            public event Action<bool> GameOverChanged;
            public void AddMoney(float amount) => Money += amount;
            public bool SpendMoney(float amount)
            {
                if (Money < amount) return false;
                Money -= amount;
                return true;
            }
            public void SetGameOver() => IsGameOver = true;
            public void SetVictory() { IsGameOver = true; IsVictory = true; }
            public void UpdateWave(int current, int total)
            {
                CurrentWave = current;
                TotalWaves = total;
                WaveChanged?.Invoke(current, total);
            }
        }
    }
}
