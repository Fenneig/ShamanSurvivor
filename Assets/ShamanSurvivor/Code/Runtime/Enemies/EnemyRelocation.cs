using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct EnemyRelocation : IComponentData
    {
        public bool Enabled;
        public float Distance;
        public float SpawnDistance;
        public float Cooldown;

        public double NextAttemptTime;
        // Successful relocation timestamp in run time; -1 means never relocated.
        // Future attack systems can use this to cancel an unfinished attack.
        public double LastRelocatedTime;
    }
}
