using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Scritps;
using Object = UnityEngine.Object;

namespace Editor.Tests
{
    public class CastilloMediatorTests
    {
        private GameObject _castilloGO;
        private MonoBehaviour _castilloAsComponent;
        private float _originalTimeScale;
        private FieldInfo _currentHealthField;
        private MethodInfo _takeDamageMethod;
        private FieldInfo _isDeadField;
        private FakeGameLoop _fakeGameLoop;

        [SetUp]
        public void Setup()
        {
            _originalTimeScale = Time.timeScale;
            ServiceLocator.ClearAll();

            _fakeGameLoop = new FakeGameLoop();
            ServiceLocator.Register<IGameLoop>(_fakeGameLoop);

            _castilloGO = new GameObject("CastilloTest");

            // CastilloMediator is internal — use reflection to add it (matches existing TowerMediator pattern)
            var scriptsAssembly = typeof(EnemyMediator).Assembly;
            var castilloType = scriptsAssembly.GetType("Scritps.CastilloMediator");
            _castilloAsComponent = (MonoBehaviour)_castilloGO.AddComponent(castilloType);

            // Set maxHealth via SerializedObject
            var so = new SerializedObject(_castilloAsComponent);
            var maxHealthProp = so.FindProperty("maxHealth");
            maxHealthProp.floatValue = 10f;
            so.ApplyModifiedProperties();

            // Cache reflection handles
            _currentHealthField = castilloType.GetField("_currentHealth",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _isDeadField = castilloType.GetField("_isDead",
                BindingFlags.NonPublic | BindingFlags.Instance);
            _takeDamageMethod = castilloType.GetMethod("TakeDamage",
                BindingFlags.NonPublic | BindingFlags.Instance);

            // Call Awake manually (not called automatically in Edit Mode tests)
            var awakeMethod = castilloType.GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            awakeMethod.Invoke(_castilloAsComponent, null);
        }

        [TearDown]
        public void Teardown()
        {
            Time.timeScale = _originalTimeScale;
            ServiceLocator.ClearAll();
            if (_castilloGO != null)
                Object.DestroyImmediate(_castilloGO);
        }

        [Test]
        public void Awake_SetsCurrentHealthToMaxHealth()
        {
            float currentHealth = (float)_currentHealthField.GetValue(_castilloAsComponent);
            Assert.AreEqual(10f, currentHealth, 0.001f,
                "Current health should equal max health after Awake");
        }

        [Test]
        public void TakeDamage_ReducesHealth()
        {
            _takeDamageMethod.Invoke(_castilloAsComponent, new object[] { 3f });

            float currentHealth = (float)_currentHealthField.GetValue(_castilloAsComponent);
            Assert.AreEqual(7f, currentHealth, 0.001f,
                "Health should be reduced by damage amount (10 - 3 = 7)");
        }

        [Test]
        public void TakeDamage_AtZeroHealth_TriggersGameOver()
        {
            // Hit with damage == current HP (10) to bring to zero
            _takeDamageMethod.Invoke(_castilloAsComponent, new object[] { 10f });

            float currentHealth = (float)_currentHealthField.GetValue(_castilloAsComponent);
            Assert.AreEqual(0f, currentHealth, 0.001f,
                "Health should be 0 after taking damage equal to max health");

            Assert.IsTrue((bool)_isDeadField.GetValue(_castilloAsComponent),
                "_isDead should be true after health reaches zero");

            Assert.AreEqual(0f, Time.timeScale, 0.001f,
                "Time.timeScale should be 0 when game is over");
        }

        [Test]
        public void TakeDamage_MultipleHits_Accumulates()
        {
            _takeDamageMethod.Invoke(_castilloAsComponent, new object[] { 3f });
            _takeDamageMethod.Invoke(_castilloAsComponent, new object[] { 2f });
            _takeDamageMethod.Invoke(_castilloAsComponent, new object[] { 4f });

            float currentHealth = (float)_currentHealthField.GetValue(_castilloAsComponent);
            Assert.AreEqual(1f, currentHealth, 0.001f,
                "Health should accumulate damage: 10 - 3 - 2 - 4 = 1");
        }

        [Test]
        public void TakeDamage_ZeroDamage_DoesNothing()
        {
            float healthBefore = (float)_currentHealthField.GetValue(_castilloAsComponent);

            _takeDamageMethod.Invoke(_castilloAsComponent, new object[] { 0f });

            float healthAfter = (float)_currentHealthField.GetValue(_castilloAsComponent);
            Assert.AreEqual(healthBefore, healthAfter, 0.001f,
                "Health should not change when damage is zero");

            Assert.AreEqual(_originalTimeScale, Time.timeScale, 0.001f,
                "Time.timeScale should not change — game-over should not trigger");

            Assert.IsFalse((bool)_isDeadField.GetValue(_castilloAsComponent),
                "_isDead should remain false — game over should not trigger");
        }

        [Test]
        public void TakeDamage_Lethal_NotifiesGameLoop()
        {
            // Act — deal lethal damage
            _takeDamageMethod.Invoke(_castilloAsComponent, new object[] { 10f });

            // Assert — GameLoop receives game-over notification
            Assert.IsTrue(_fakeGameLoop.IsGameOver,
                "FakeGameLoop.IsGameOver should become true after Castillo takes lethal damage");
        }

        private class FakeGameLoop : IGameLoop
        {
            public float Money { get; set; }
            public bool IsGameOver { get; set; }
            public void AddMoney(float amount) => Money += amount;
            public bool SpendMoney(float amount)
            {
                if (Money < amount) return false;
                Money -= amount;
                return true;
            }
            public void SetGameOver() => IsGameOver = true;
        }
    }
}
