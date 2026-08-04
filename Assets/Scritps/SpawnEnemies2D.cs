using System.Collections;
using UnityEngine;

namespace Scritps
{
    public class SpawnEnemies2D : MonoBehaviour
    {
        [SerializeField] private PointToPath pointToPath;
        [SerializeField] private EnemyMediator2D enemyPrefab;
        [SerializeField] private float timeStepToSpawn;
        private bool _spawnEnemy = true;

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
            if (enemyPrefab == null || pointToPath == null) return;
            EnemyMediator2D enemy = Instantiate(enemyPrefab, transform.position, Quaternion.identity);
            enemy.Configure(pointToPath);
        }
    }
}
