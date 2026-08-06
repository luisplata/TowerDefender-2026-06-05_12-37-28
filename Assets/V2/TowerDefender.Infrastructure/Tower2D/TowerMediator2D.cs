using TowerDefender.Application;
using TowerDefender.Domain.Ports;
using TowerDefender.Infrastructure.Config;
using TowerDefender.Infrastructure.Legacy;
using UnityEngine;
using VContainer;

namespace TowerDefender.Infrastructure.Tower2D
{
    /// <summary>
    /// Placed-tower runtime (T2, D5). Acts only while the loop is Running
    /// (IGameState gate); acquires the closest enemy inside Range via
    /// Physics2D.OverlapCircleAll filtered to EnemyMediator2D; fires at most
    /// once per 1/FireRate seconds on a cooldown driven by the injected
    /// ITimeService. Tick(dt) is public and deterministic (tests drive it
    /// manually; Update() forwards _timeService.DeltaTime). The TowerConfig SO
    /// is re-read on every tick so Inspector edits take effect live (T1/D4).
    /// </summary>
    public sealed class TowerMediator2D : MonoBehaviour
    {
        private IGameState _gameState;
        private ITimeService _timeService;
        private TowerConfig _config;
        private EnemyMediator2D _currentTarget;
        private float _cooldownTimer;

        /// <summary>
        /// Bullet2D prefab spawned per shot (D6). Serialized in the Tower2D
        /// prefab (editor wiring); settable seam for EditMode tests (T3).
        /// </summary>
        [SerializeField] private GameObject bulletPrefab;

        /// <summary>The closest enemy in Range (null when none). Observable seam for EditMode (T2).</summary>
        public EnemyMediator2D CurrentTarget => _currentTarget;

        /// <summary>Number of shots fired — observable seam for EditMode cooldown tests (T2).</summary>
        public int ShotsFired { get; private set; }

        /// <summary>The Bullet2D prefab this tower fires — serialized in Tower2D.prefab; settable seam (T3).</summary>
        public GameObject BulletPrefab
        {
            get => bulletPrefab;
            set => bulletPrefab = value;
        }

        [Inject]
        public void Inject(IGameState gameState, ITimeService timeService, TowerConfig config)
        {
            _gameState = gameState;
            _timeService = timeService;
            _config = config;
        }

        private void Update() => Tick(_timeService.DeltaTime);

        /// <summary>
        /// Deterministic tick seam (D5): gate Running → re-read TowerSettings →
        /// acquire closest target → accumulate cooldown → fire once when due.
        /// </summary>
        public void Tick(float dt)
        {
            if (_gameState.CurrentState != GameState.Running) return;

            TowerSettings settings = _config.ToSettings(); // D4: Inspector edits live
            _currentTarget = AcquireTarget(settings.Range);

            _cooldownTimer += dt;
            if (_cooldownTimer >= 1f / settings.FireRate)
            {
                _cooldownTimer = 0f;
                Fire(settings);
            }
        }

        /// <summary>Closest EnemyMediator2D inside Range; non-enemy colliders are ignored (T2).</summary>
        private EnemyMediator2D AcquireTarget(float range)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, range);
            EnemyMediator2D closest = null;
            float closestSqr = float.MaxValue;
            foreach (var hit in hits)
            {
                var enemy = hit.GetComponent<EnemyMediator2D>();
                if (enemy == null) continue;
                float sqr = (enemy.transform.position - transform.position).sqrMagnitude;
                if (sqr < closestSqr)
                {
                    closestSqr = sqr;
                    closest = enemy;
                }
            }
            return closest;
        }

        private void Fire(TowerSettings settings)
        {
            if (_currentTarget == null) return; // T2: no enemy in range -> no shot
            ShotsFired++;
            if (bulletPrefab == null) return; // defensive: unassigned prefab (tests may leave it unset)

            // PR 4, T3/D6: spawn the homing Bullet2D at the tower position and
            // arm it with the re-read config values (damage/speed).
            var bulletGo = Object.Instantiate(bulletPrefab, transform.position, Quaternion.identity);
            var bullet = bulletGo.GetComponent<Bullet2D>();
            bullet.Initialize(_currentTarget, settings.Damage, settings.ProjectileSpeed);
        }
    }
}
