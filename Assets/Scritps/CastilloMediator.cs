using System;
using UnityEngine;

namespace Scritps
{
    public class CastilloMediator : MonoBehaviour, ICastilloHealth
    {
        [SerializeField] private float maxHealth = 10f;
        [SerializeField] private float _currentHealth;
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

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<EnemyMediator>(out var enemy))
                return;

            float damage = enemy.Damage;
            TakeDamage(damage);

            // Only destroy the enemy if they dealt damage
            // (satisfies R4: zero-damage enemies are not destroyed)
            if (damage > 0f)
                Destroy(other.gameObject);
        }

        private void TakeDamage(float amount)
        {
            if (amount <= 0f || _isDead)
                return;

            _currentHealth -= amount;

            if (_currentHealth <= 0f)
            {
                _currentHealth = 0f;
                TriggerGameOver();
            }

            HealthChanged?.Invoke(_currentHealth);
        }

        private void TriggerGameOver()
        {
            _isDead = true;
            Debug.Log("[CastilloMediator] Game Over");
            Time.timeScale = 0f;
            ServiceLocator.Get<IGameLoop>()?.SetGameOver();
        }
    }
}
