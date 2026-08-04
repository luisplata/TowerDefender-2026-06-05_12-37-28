using System;
using System.Collections;
using UnityEngine;

namespace Scritps
{
    public class SpawnEnemies : MonoBehaviour
    {
        [SerializeField] private PointToPath pointToPath;
        [SerializeField] private EnemyMediator enemyPrefab;
        [SerializeField] private float timeStepToSpawn;
        private bool _spawnEnemy = true;

        /// <summary>
        /// Sets the first path node for enemies spawned by this spawner.
        /// Used by map generation to wire the procedurally generated path chain.
        /// </summary>
        public void SetFirstPathPoint(PointToPath firstPoint) => pointToPath = firstPoint;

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
            if (enemyPrefab == null || pointToPath == null)
            {
                return;
            }

            EnemyMediator enemy = Instantiate(enemyPrefab, transform.position, Quaternion.identity);
            enemy.Configure(pointToPath);
        }
    }
}