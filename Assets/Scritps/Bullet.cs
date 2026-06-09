using System;
using UnityEngine;

namespace Scritps
{
    public class Bullet : MonoBehaviour
    {
        public event Action Launched;
        public event Action<EnemyMediator> Hit;
        public event Action Destroyed;

        [SerializeField] private BulletEngineType engineType;
        [SerializeField] private float speed = 10f;
        [SerializeField] private float lifeTime = 5f;
        [SerializeField] private float damage = 1f;

        private TowerMediator _owner;
        private IBulletEngine _engine;

        public float Speed => speed;

        public void Launch(TowerMediator owner, EnemyMediator target)
        {
            _owner = owner;
            _engine = BulletEngineFactory.Create(engineType, this, target);
            Destroy(gameObject, lifeTime);
            Launched?.Invoke();
        }

        private void Update()
        {
            _engine?.Update(this, Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            EnemyMediator enemy = other.GetComponent<EnemyMediator>();
            if (enemy != null)
            {
                Hit?.Invoke(enemy);

                if (_owner != null)
                {
                    _owner.OnBulletHit(enemy, damage);
                }
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            Destroyed?.Invoke();
        }
    }
}
