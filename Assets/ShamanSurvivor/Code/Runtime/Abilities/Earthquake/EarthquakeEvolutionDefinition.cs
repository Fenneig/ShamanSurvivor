using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct WanderingRiftDefinition : IComponentData
    {
        public float Speed, SearchRadius, RetargetInterval, DamageMultiplier, SizeMultiplier;
    }

    public struct StalagmiteFieldDefinition : IComponentData
    {
        public int Count;
        public float SizeMultiplier;
        public float SpawnRadiusFraction, ObstacleRadius, ImpactRadius, DamageMultiplier;
        public bool ScaleCountWithSize, RandomRotation;
        public int MaxCount, MaxSpawnAttempts;
        public float MinSpacing, MinVisualScale, MaxVisualScale;
        public float KnockbackDistance, KnockbackSpeed;
    }
}
