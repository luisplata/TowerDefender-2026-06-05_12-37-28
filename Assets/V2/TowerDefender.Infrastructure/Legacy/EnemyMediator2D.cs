using System;
using TowerDefender.Domain.Ports;
using UnityEngine;
using VContainer;

namespace TowerDefender.Infrastructure.Legacy
{
    /// <summary>
    /// 2D enemy mediator, migrated to the V2 asmdef (PR 1c, D3/R7). Follows the
    /// PathNode2D chain (V2 replacement for the shared PointToPath) and reports
    /// kills to IGameLoop.NotifyEnemyKilled — no global service singletons.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyMediator2D : MonoBehaviour
    {
        public event Action<EnemyMediator2D> Died;
        private PathNode2D _pointToPath;
        private IGameLoop _gameLoop;
        [SerializeField] private float maxHealth = 3f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float arriveDistance = 0.1f;
        [SerializeField] private float damage = 1f;
        [SerializeField] private float reward = 10f;
        private float _currentHealth;
        private Rigidbody2D _rigidbody;

        public float Damage => damage;
        public float Reward => reward;

        [Inject]
        public void Inject(IGameLoop gameLoop) => _gameLoop = gameLoop;

        public void Configure(PathNode2D nextPointToPath) => _pointToPath = nextPointToPath;

        private void Awake()
        {
            _currentHealth = maxHealth;
            _rigidbody = GetComponent<Rigidbody2D>();
            _rigidbody.isKinematic = true;
        }

        private void FixedUpdate()
        {
            if (_pointToPath != null) MoveToPoint();
        }

        private void MoveToPoint()
        {
            // La cadena PathNode2D usa transform.position — en 2D usamos x,y del nodo
            Vector2 target = new Vector2(_pointToPath.transform.position.x, _pointToPath.transform.position.y);
            transform.position = Vector2.MoveTowards(transform.position, target, moveSpeed * Time.fixedDeltaTime);
            if (Vector2.Distance(transform.position, target) <= arriveDistance)
                _pointToPath = _pointToPath.NextPointToPath;
        }

        public void TakeDamage(float damage)
        {
            _currentHealth -= damage;
            if (_currentHealth <= 0f)
            {
                Died?.Invoke(this);
                _gameLoop?.NotifyEnemyKilled(reward); // R7 — money reaches the loop
                Destroy(gameObject);
            }
        }
    }
}
