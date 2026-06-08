using UnityEngine;

namespace Scritps
{
    public class Bullet : MonoBehaviour
    {
        [SerializeField] private float speed = 10f;
        [SerializeField] private float lifeTime = 5f;

        private TowerMediator _owner;
        private Vector3 _direction;

        public void Launch(TowerMediator owner, Vector3 targetPosition)
        {
            _owner = owner;
            _direction = (targetPosition - transform.position).normalized;
            
            // Orient bullet towards target
            if (_direction != Vector3.zero)
            {
                transform.forward = _direction;
            }

            Destroy(gameObject, lifeTime);
        }

        private void Update()
        {
            transform.position += _direction * speed * Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            EnemyMediator enemy = other.GetComponent<EnemyMediator>();
            if (enemy != null)
            {
                if (_owner != null)
                {
                    _owner.OnBulletHit(enemy);
                }
                Destroy(gameObject);
            }
        }
    }
}
