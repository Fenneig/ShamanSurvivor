using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct LightningVolleyDefinition : IComponentData
    {
        public int ProjectilesPerVolley;
        public float VolleyDurationAsCooldownFraction;
        public float DamagePerShotFraction;
    }
    
    public struct LightningVolleyPending : IComponentData
    {
        public Entity Source;
        public Entity ProjectilePrefab;
        public float2 Direction;

        public float ShotInterval;
        public float TimeUntilNextShot;
        public int ShotsRemaining;

        public float DamagePerShot;
        public float ProjectileSpeed;
        public float ProjectileLifetime;
        public DamageElement Element;
        public ProjectileModifierSnapshot Modifiers;
    }
}