using System;
using UnityEngine;

namespace Scritps
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyMediator2D : MonoBehaviour
    {
        public event Action<EnemyMediator2D> Died;
        private PointToPath _pointToPath;
        [SerializeField] private float maxHealth = 3f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float arriveDistance = 0.1f;
        [SerializeField] private float damage = 1f;
        [SerializeField] private float reward = 10f;
        private float _currentHealth;
        private Rigidbody2D _rigidbody;

        public float Damage => damage;
        public float Reward => reward;

        public void Configure(PointToPath nextPointToPath) => _pointToPath = nextPointToPath;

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
            // La cadena PointToPath usa transform.position 3D — en 2D usamos x,y del nodo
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
                var gl = ServiceLocator.Get<IGameLoop>();
                gl?.AddMoney(reward);
                Destroy(gameObject);
            }
        }
    }
}
