using UnityEngine;

namespace Scritps
{
    public class ChaseTargetEngine : IBulletEngine
    {
        private EnemyMediator _target;
        private Vector3 _lastDirection;

        public ChaseTargetEngine(EnemyMediator target)
        {
            _target = target;
        }

        public void Update(Bullet bullet, float deltaTime)
        {
            if (_target != null)
            {
                Vector3 newDir = (_target.transform.position - bullet.transform.position).normalized;
                if (newDir != Vector3.zero)
                {
                    _lastDirection = newDir;
                }
            }

            if (_lastDirection != Vector3.zero)
            {
                bullet.transform.position += _lastDirection * (bullet.Speed * deltaTime);
                bullet.transform.forward = _lastDirection;
            }
        }
    }
}
