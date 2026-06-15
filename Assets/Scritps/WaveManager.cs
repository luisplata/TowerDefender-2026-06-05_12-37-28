using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Scritps
{
    public class WaveManager : MonoBehaviour
    {
        [SerializeField] private WaveSequence waveSequence;
        [SerializeField] private PointToPath startPathPoint;

        private List<EnemyMediator> _activeEnemies = new List<EnemyMediator>();

        private void Start()
        {
            StartCoroutine(WaveRoutine());
        }

        private IEnumerator WaveRoutine()
        {
            if (waveSequence == null || waveSequence.Waves == null) yield break;

            int totalWaves = waveSequence.Waves.Count;
            int currentWave = 0;
            var gameLoop = ServiceLocator.Get<IGameLoop>();
            
            gameLoop.UpdateWave(0, totalWaves);

            foreach (var wave in waveSequence.Waves)
            {
                if (wave == null) continue;
                
                currentWave++;
                gameLoop.UpdateWave(currentWave, totalWaves);

                for (int i = 0; i < wave.EnemyCount; i++)
                {
                    SpawnEnemy(wave.EnemyPrefab);
                    yield return new WaitForSeconds(wave.SpawnInterval);
                }

                while (_activeEnemies.Count > 0)
                {
                    yield return null;
                }
            }

            ServiceLocator.Get<IGameLoop>().SetVictory();
        }

        private void SpawnEnemy(EnemyMediator prefab)
        {
            if (prefab == null || startPathPoint == null) return;

            EnemyMediator enemy = Instantiate(prefab, transform.position, Quaternion.identity);
            enemy.Configure(startPathPoint);
            _activeEnemies.Add(enemy);
            enemy.RemovedFromGame += HandleEnemyRemoved;
        }

        private void HandleEnemyRemoved(EnemyMediator enemy)
        {
            enemy.RemovedFromGame -= HandleEnemyRemoved;
            _activeEnemies.Remove(enemy);
        }
    }
}