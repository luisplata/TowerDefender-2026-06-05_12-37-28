using TowerDefender.Domain.Ports;
using UnityEngine;

namespace TowerDefender.Infrastructure.UnityAdapters
{
    /// <summary>Real ITimeService adapter (2.1, R3/R5): wraps Time.deltaTime/timeScale.</summary>
    public sealed class UnityTimeService : ITimeService
    {
        public float DeltaTime => Time.deltaTime;

        public float TimeScale
        {
            get => Time.timeScale;
            set => Time.timeScale = value;
        }
    }
}
