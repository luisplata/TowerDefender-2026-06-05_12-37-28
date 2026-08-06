using System.Collections;
using UnityEngine;
using VContainer;
using VContainer.Unity; // ObjectResolverExtensions.InjectGameObject (renderer precedent R7)

namespace TowerDefender.Infrastructure.Legacy
{
    /// <summary>
    /// 2D enemy spawner, migrated to the V2 asmdef (PR 1c, D3/R6). The spawn
    /// loop halts on Stop() (idempotent, R6 — invoked by GameLoopService on Won).
    /// Uses PathNode2D for the path chain (V2 replacement for PointToPath).
    /// Every spawned enemy is injected via IObjectResolver (renderer precedent
    /// R7) so IGameLoop reaches the mediator — without it the kill reward
    /// (NotifyEnemyKilled) silently never lands on the money ledger.
    /// </summary>
    public class SpawnEnemies2D : MonoBehaviour
    {
        [SerializeField] private PathNode2D pointToPath;
        [SerializeField] private EnemyMediator2D enemyPrefab;
        [SerializeField] private float timeStepToSpawn;
        private bool _spawnEnemy = true;

        [Inject] private IObjectResolver _resolver; // renderer precedent (R7): null outside VContainer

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
            // Hotfix (spawn-injection): wire IGameLoop into the freshly spawned
            // enemy BEFORE configuring its path. Without this the mediator's
            // _gameLoop stays null and its kill reward never reaches the ledger.
            _resolver?.InjectGameObject(enemy.gameObject); // null-guard: safe outside VContainer
            enemy.Configure(pointToPath);
        }
    }
}
