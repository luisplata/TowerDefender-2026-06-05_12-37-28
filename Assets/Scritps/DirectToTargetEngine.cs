using UnityEngine;

namespace Scritps
{
    public class DirectToTargetEngine : IBulletEngine
    {
        private readonly Vector3 _direction;

        public DirectToTargetEngine(Vector3 from, Vector3 to)
        {
            _direction = (to - from).normalized;
        }

        public void Update(Bullet bullet, float deltaTime)
        {
            bullet.transform.position += _direction * (bullet.Speed * deltaTime);
            if (_direction != Vector3.zero)
            {
                bullet.transform.forward = _direction;
            }
        }
    }
}
