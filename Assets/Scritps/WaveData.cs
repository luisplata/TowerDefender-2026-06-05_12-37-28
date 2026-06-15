using UnityEngine;

namespace Scritps
{
    [CreateAssetMenu(fileName = "WaveData", menuName = "Waves/WaveData")]
    public class WaveData : ScriptableObject
    {
        [SerializeField] public EnemyMediator EnemyPrefab;
        [SerializeField] public int EnemyCount;
        [SerializeField] public float SpawnInterval;
    }
}