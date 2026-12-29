using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct LevelPhase : IBufferElementData
    {
        public double EndTime;
        public int PoolStart;
        public int PoolCount;
        public double TotalWeight;
        public float SpawnInterval;
        public int SpawnCount;
        public int EnemyLimit;
        public int AttackBudget;
        public float ExperienceMultiplier;
    }

    public struct LevelPhaseEnemy : IBufferElementData
    {
        public Entity Prefab;
        public float Weight;
    }

    public struct LevelPhaseState : IComponentData
    {
        public int Index;
        public double NextSpawnTime;
        public uint RandomState;
    }

    public struct LevelEventSpawnState : IComponentData
    {
        public uint RandomState;
    }

    public struct EnemySpawnSettings : IComponentData
    {
        public float MinRadius;
        public float MaxRadius;
        public float CameraMargin;
        public int PositionAttempts;
        public float EventRetryInterval;
    }
}
