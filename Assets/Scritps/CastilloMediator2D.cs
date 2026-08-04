using System;
using UnityEngine;

namespace Scritps
{
    public class CastilloMediator2D : MonoBehaviour, ICastilloHealth
    {
        [SerializeField] private float maxHealth = 10f;
        private float _currentHealth;
        private bool _isDead;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public event Action<float> HealthChanged;

        private void Awake()
        {
            _currentHealth = maxHealth;
            ServiceLocator.Register<ICastilloHealth>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Clear<ICastilloHealth>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<EnemyMediator2D>(out var enemy)) return;
            float dmg = enemy.Damage;
            TakeDamage(dmg);
            if (dmg > 0f) Destroy(other.gameObject);
        }

        private void TakeDamage(float amount)
        {
            if (amount <= 0f || _isDead) return;
            _currentHealth -= amount;
            if (_currentHealth <= 0f)
            {
                _currentHealth = 0f;
                _isDead = true;
                Debug.Log("[CastilloMediator2D] Game Over");
                Time.timeScale = 0f;
                ServiceLocator.Get<IGameLoop>()?.SetGameOver();
            }
            HealthChanged?.Invoke(_currentHealth);
        }
    }
}
