using TowerDefender.Application;
using UnityEngine;

namespace TowerDefender.Infrastructure.Config
{
    /// <summary>
    /// First V2 ScriptableObject (T1, D4): Inspector-editable tower parameters
    /// mapped to the pure TowerSettings value via ToSettings(). The SO is a
    /// UnityEngine.Object, so it lives in Infrastructure (the Application layer
    /// stays engine-free). Defaults are the user-confirmed values
    /// (Cost 10, Range 3, FireRate 1, Damage 1, ProjectileSpeed 8).
    /// </summary>
    [CreateAssetMenu(fileName = "TowerConfig", menuName = "Towers/TowerConfig")]
    public sealed class TowerConfig : ScriptableObject
    {
        public float Range = 3f;
        public float Damage = 1f;
        public float FireRate = 1f;
        public float ProjectileSpeed = 8f;
        public float Cost = 10f;

        public TowerSettings ToSettings() => new()
        {
            Range = Range,
            Damage = Damage,
            FireRate = FireRate,
            ProjectileSpeed = ProjectileSpeed,
            Cost = Cost
        };
    }
}
