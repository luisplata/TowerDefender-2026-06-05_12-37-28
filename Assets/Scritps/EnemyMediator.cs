using System;
using System.Collections;
using UnityEngine;

namespace Scritps
{
    [RequireComponent(typeof(Rigidbody))]
    public class EnemyMediator : MonoBehaviour
    {
        public event Action<EnemyMediator> Died;

        private PointToPath _pointToPath;
        [SerializeField] private float maxHealth = 3f;
        private float _currentHealth;
        [SerializeField] private float destroyDelay = 0.5f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float arriveDistance = 0.1f;
        [SerializeField] private float damage = 1f;
        [SerializeField] private float reward = 10f;
        private Rigidbody _rigidbody;

        public float Damage => damage;
        public float Reward => reward;

        public void Configure(PointToPath nextPointToPath)
        {
            _pointToPath = nextPointToPath;
        }

        private void Awake()
        {
            _currentHealth = maxHealth;
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.isKinematic = true;
            _rigidbody.useGravity = false;
        }

        private void FixedUpdate()
        {
            if (_pointToPath != null)
            {
                MoveToPoint();
            }
        }

        private void MoveToPoint()
        {
            Vector3 targetPosition = ExtractPointToMove();
            Vector3 moveDirection = targetPosition - transform.position;

            if (moveDirection.sqrMagnitude > 0.0001f)
            {
                Vector3 directionXZ = new Vector3(moveDirection.x, 0, moveDirection.z).normalized;
                transform.rotation = Quaternion.LookRotation(directionXZ);
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.fixedDeltaTime);

            if (Vector3.Distance(transform.position, targetPosition) <= arriveDistance)
            {
                _pointToPath = _pointToPath.NextPointToPath;
            }
        }

        private Vector3 ExtractPointToMove()
        {
            return _pointToPath.transform.position;
        }

        public void TakeDamage(float damage)
        {
            _currentHealth -= damage;
            if (_currentHealth <= 0f)
            {
                Died?.Invoke(this);
                var gl = ServiceLocator.Get<IGameLoop>();
                gl?.AddMoney(reward);
                StartCoroutine(DelayedDestroy());
            }
        }

        private IEnumerator DelayedDestroy()
        {
            yield return new WaitForSeconds(destroyDelay);
            Destroy(gameObject);
        }
    }
}
