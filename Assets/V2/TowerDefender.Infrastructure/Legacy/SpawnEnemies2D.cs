using System.Collections;
using UnityEngine;
using VContainer;

namespace TowerDefender.Infrastructure.Legacy
{
    /// <summary>
    /// 2D enemy spawner, migrated to the V2 asmdef (PR 1c, D3/R6). The spawn
    /// loop halts on Stop() (idempotent, R6 — invoked by GameLoopService on Won).
    /// Uses PathNode2D for the path chain (V2 replacement for PointToPath).
    /// </summary>
    public class SpawnEnemies2D : MonoBehaviour
    {
        [SerializeField] private PathNode2D pointToPath;
        [SerializeField] private EnemyMediator2D enemyPrefab;
        [SerializeField] private float timeStepToSpawn;
        private bool _spawnEnemy = true;

        public void SetFirstPathPoint(PathNode2D firstPoint) => pointToPath = firstPoint;

        /// <summary>R6 — idempotent halt: no further enemies spawn after this call.</summary>
        public void Stop() => _spawnEnemy = false;

        /// <summary>Observable spawn state (R6 E2E): false once Stop() has been called.</summary>
        public bool IsSpawning => _spawnEnemy;

        private void Start()
        {
            StartCoroutine(LoopToSpawn());
        }

        private void OnDestroy()
        {
            _spawnEnemy = false;
        }

        private IEnumerator LoopToSpawn()
        {
            while (_spawnEnemy)
            {
                SpawnEnemy();
                yield return new WaitForSeconds(timeStepToSpawn);
            }
        }

        private void SpawnEnemy()
        {
            if (!_spawnEnemy || enemyPrefab == null || pointToPath == null) return;
            EnemyMediator2D enemy = Instantiate(enemyPrefab, transform.position, Quaternion.identity);
            enemy.Configure(pointToPath);
        }
    }
}
