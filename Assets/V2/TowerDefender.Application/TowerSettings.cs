namespace TowerDefender.Application
{
    /// <summary>
    /// Pure tower configuration value (T1, D4) — GameLoopSettings pattern:
    /// engine-free, fed from the TowerConfig ScriptableObject via
    /// TowerConfig.ToSettings(). The SO is re-read on every tick/shot so
    /// Inspector edits affect runtime. Defaults are the user-confirmed values
    /// (Cost 10, Range 3, FireRate 1, Damage 1, ProjectileSpeed 8).
    /// </summary>
    public sealed class TowerSettings
    {
        public float Range = 3f;
        public float Damage = 1f;
        public float FireRate = 1f;
        public float ProjectileSpeed = 8f;
        public float Cost = 10f;
    }
}
