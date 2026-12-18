using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class LightningEvolutionSpawnUtility
    {
        public static void Apply(EntityCommandBuffer ecb, Entity entity, EvolutionId evolution,
            in LightningEvolutionDefinition settings, ref Projectile projectile)
        {
            switch (evolution)
            {
                case EvolutionId.Lightning_PiercingLightning:
                    projectile.Speed *= math.max(0.01f, settings.PiercingSpeedMultiplier);
                    projectile.RemainingLifetime *= math.max(0.01f, settings.PiercingLifetimeMultiplier);
                    projectile.Damage *= math.max(0f, settings.PiercingDamageMultiplier);
                    ecb.RemoveComponent<DirectImpact>(entity);
                    ecb.AddComponent<PiercingProjectile>(entity);
                    ecb.AddComponent<LightningPiercingTag>(entity);
                    ecb.AddBuffer<ProjectileHitHistory>(entity);
                    break;

                case EvolutionId.Lightning_Overload:
                    ecb.AddComponent(entity, new LightningOverloadSnapshot
                    {
                        DamageMultiplier = math.max(0f, settings.OverloadDamageMultiplier),
                        Radius = math.max(0.01f, settings.OverloadRadius)
                    });
                    break;
            }
        }
    }
}
