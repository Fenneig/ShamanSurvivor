using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    internal static class WaterWaveEndUtility
    {
        public static void Handle(EntityCommandBuffer ecb, Entity entity, EvolutionId evolution,
            ref WaterWaveEvolutionState phase, ref Projectile p, ref ProjectileFlight flight,
            DynamicBuffer<ProjectileHitHistory> history, in WaterWaveEvolutionDefinition settings,
            in ProjectileModifierSnapshot modifiers, float3 position)
        {
            if (evolution == EvolutionId.WaterWave_ReturnWave && !phase.Returning && flight.End.Reason == ProjectileEndReason.TravelDistance)
            {
                phase.Returning = true;
                p.Speed *= settings.ReturnSpeedMultiplier;
                ProjectileFlightUtility.BeginReturn(ref flight);
                history.Clear();
            }
            else
            {
                if (evolution == EvolutionId.WaterWave_Whirlpool && flight.End.Reason == ProjectileEndReason.TravelDistance)
                {
                    Entity zone = ecb.CreateEntity();
                    ecb.AddComponent(zone, LocalTransform.FromPosition(position));
                    ecb.AddComponent(zone, new WaterWhirlpool
                    {
                        Radius = settings.WhirlpoolRadius * modifiers.SizeMultiplier,
                        Remaining = settings.WhirlpoolDuration * modifiers.DurationMultiplier,
                        PullSpeed = settings.WhirlpoolPullSpeed * modifiers.EffectStrengthMultiplier,
                        Source = p.Source, Element = p.Element,
                        Damage = p.Damage * modifiers.DamageMultiplier * settings.WhirlpoolDamageMultiplier,
                        DamageInterval = settings.WhirlpoolDamageInterval
                    });
                }
                ecb.DestroyEntity(entity);
            }
        }
    }
}
