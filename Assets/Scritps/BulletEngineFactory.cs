using System;

namespace Scritps
{
    public static class BulletEngineFactory
    {
        public static IBulletEngine Create(BulletEngineType type, Bullet bullet, EnemyMediator target)
        {
            return type switch
            {
                BulletEngineType.DirectToTarget => new DirectToTargetEngine(bullet.transform.position, target.transform.position),
                BulletEngineType.ChaseTarget => new ChaseTargetEngine(target),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, $"Unknown BulletEngineType: {type}")
            };
        }
    }
}
