using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace Scritps
{
    [RequireComponent(typeof(Rigidbody))]
    public class EnemyMediator : MonoBehaviour
    {
        public event Action<EnemyMediator> Died;
        public event Action<EnemyMediator> RemovedFromGame;

        private PointToPath _pointToPath;
        [SerializeField] private float maxHealth = 3f;
        private float _currentHealth;
        [SerializeField] private float destroyDelay = 0.5f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float arriveDistance = 0.1f;
        [SerializeField] private float damage = 1f;
        [SerializeField] private float reward = 10f;
        [SerializeField] private SpriteRenderer spriteRenderer;
        private Rigidbody _rigidbody;

        private CinemachineCamera _mainCamera;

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
            _mainCamera = FindFirstObjectByType<CinemachineCamera>();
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

            transform.position =
                Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.fixedDeltaTime);

            if (Vector3.Distance(transform.position, targetPosition) <= arriveDistance)
            {
                _pointToPath = _pointToPath.NextPointToPath;
            }

            if (moveDirection.sqrMagnitude > 0.0001f)
            {
                if (_mainCamera == null) _mainCamera = FindFirstObjectByType<CinemachineCamera>();

                if (_mainCamera != null)
                {
                    // Convert move direction to camera space to determine if moving right or left on screen
                    Vector3 cameraRelativeDir = _mainCamera.transform.InverseTransformDirection(moveDirection);

                    if (Mathf.Abs(cameraRelativeDir.x) > 0.01f)
                    {
                        // If moving left in camera space, flip the sprite (assuming default faces right)
                        spriteRenderer.flipX = cameraRelativeDir.x < 0;
                    }
                }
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

        private void OnDestroy()
        {
            RemovedFromGame?.Invoke(this);
        }
    }
}