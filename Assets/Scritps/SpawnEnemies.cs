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