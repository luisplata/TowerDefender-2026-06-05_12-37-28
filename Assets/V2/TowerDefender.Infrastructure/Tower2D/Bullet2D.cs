using TowerDefender.Infrastructure.Legacy;
using UnityEngine;

namespace TowerDefender.Infrastructure.Tower2D
{
    /// <summary>
    /// Homing projectile (T3, D6) — the Option A the user chose: NO physics.
    /// Homed by MoveTowards to the live target's transform; on arrival calls
    /// enemy.TakeDamage(damage) (public API) and destroys itself; if the
    /// target dies en route (Unity's == null catches destroyed objects) it
    /// destroys itself with no damage call — no orphan bullets. Tick(dt) is
    /// public and deterministic (tests drive it manually with scripted
    /// transforms); Update() forwards Time.deltaTime.
    /// </summary>
    public sealed class Bullet2D : MonoBehaviour
    {
        /// <summary>Arrival threshold — EnemyMediator2D precedent (D6).</summary>
        private const float ArriveDistance = 0.1f;

        private EnemyMediator2D _target;
        private float _damage;
        private float _speed;

        /// <summary>The homing target — observable EditMode seam (T3).</summary>
        public EnemyMediator2D Target => _target;

        /// <summary>Damage carried to the target on arrival — observable EditMode seam (T3).</summary>
        public float Damage => _damage;

        public void Initialize(EnemyMediator2D target, float damage, float speed)
        {
            _target = target;
            _damage = damage;
            _speed = speed;
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>
        /// Deterministic tick seam (D6): if the target died mid-flight destroy
        /// self without damaging; otherwise MoveTowards and, on arrival
        /// (distance &lt;= 0.1), damage the target once and destroy self.
        /// </summary>
        public void Tick(float dt)
        {
            if (_target == null) // destroyed en route (Unity == null) -> no orphan bullet
            {
                DestroySelf();
                return;
            }

            Vector2 targetPos = _target.transform.position;
            transform.position = Vector2.MoveTowards(transform.position, targetPos, _speed * dt);

            if (Vector2.Distance(transform.position, targetPos) <= ArriveDistance)
            {
                _target.TakeDamage(_damage); // T3: arrival -> damage (Died + NotifyEnemyKilled on kill)
                DestroySelf();
            }
        }

        /// <summary>
        /// Deferred Destroy in play mode (standard lifecycle); immediate in
        /// edit mode — Destroy() errors outside play mode, and EditMode tests
        /// (T3) assert destruction synchronously.
        /// </summary>
        private void DestroySelf()
        {
#if UNITY_EDITOR
            if (!UnityEngine.Application.isPlaying)
            {
                DestroyImmediate(gameObject);
                return;
            }
#endif
            Destroy(gameObject);
        }
    }
}
