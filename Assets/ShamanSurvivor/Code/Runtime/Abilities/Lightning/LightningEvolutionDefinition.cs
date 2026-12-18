using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct LightningEvolutionDefinition : IComponentData
    {
        public float PiercingDamageMultiplier;
        public float PiercingSpeedMultiplier;
        public float PiercingLifetimeMultiplier;
        public Entity PiercingProjectilePrefab;
        public float OverloadDamageMultiplier;
        public float OverloadRadius;

        public static LightningEvolutionDefinition Default => new()
        {
            PiercingDamageMultiplier = 1f,
            PiercingSpeedMultiplier = 1.5f,
            PiercingLifetimeMultiplier = 1.5f,
            OverloadDamageMultiplier = 0.75f,
            OverloadRadius = 1.5f
        };
    }

    public struct LightningPiercingTag : IComponentData { }

    public struct LightningOverloadSnapshot : IComponentData
    {
        public float DamageMultiplier;
        public float Radius;
    }
}
