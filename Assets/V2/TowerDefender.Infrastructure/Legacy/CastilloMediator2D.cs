using System;
using TowerDefender.Domain.Ports;
using UnityEngine;
using VContainer;

namespace TowerDefender.Infrastructure.Legacy
{
    /// <summary>
    /// 2D castle mediator, migrated to the V2 asmdef (PR 1c, D3/R7). Receives
    /// IGameLoop via VContainer; on castle death it notifies the loop
    /// (Running → Lost, R4). No global singletons and no direct mutation of the
    /// global time scale (R5 — the loop is the single timeScale authority).
    /// </summary>
    public class CastilloMediator2D : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 10f;
        private IGameLoop _gameLoop;
        private float _currentHealth;
        private bool _isDead;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public event Action<float> HealthChanged;

        [Inject]
        public void Inject(IGameLoop gameLoop) => _gameLoop = gameLoop;

        private void Awake()
        {
            _currentHealth = maxHealth;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<EnemyMediator2D>(out var enemy)) return;
            float dmg = enemy.Damage;
            TakeDamage(dmg);
            if (dmg > 0f) Destroy(other.gameObject);
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || _isDead) return;
            _currentHealth -= amount;
            if (_currentHealth <= 0f)
            {
                _currentHealth = 0f;
                _isDead = true;
                Debug.Log("[CastilloMediator2D] Game Over");
                _gameLoop?.NotifyCastleDestroyed(); // R4/R7 — death reaches the loop
            }
            HealthChanged?.Invoke(_currentHealth);
        }
    }
}
