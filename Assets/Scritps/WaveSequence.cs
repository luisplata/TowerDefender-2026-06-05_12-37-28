using System.Collections.Generic;
using UnityEngine;

namespace Scritps
{
    [CreateAssetMenu(fileName = "WaveSequence", menuName = "Waves/WaveSequence")]
    public class WaveSequence : ScriptableObject
    {
        [SerializeField] public List<WaveData> Waves;
    }
}