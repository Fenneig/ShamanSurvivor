using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    internal static class WaterWaveHitUtility
    {
        public static void Apply(NativeList<EnemySpatialEntry> targets,
            DynamicBuffer<ProjectileHitHistory> history, Entity entity, in Projectile p,
            in WaterWave wave, in ProjectileModifierSnapshot modifiers,
            in WaterWaveEvolutionState phase, in WaterWaveEvolutionDefinition settings,
            float2 start, bool split, ref ComponentLookup<Health> healthLookup,
            ref BufferLookup<DamageEvent> damageLookup, ref ComponentLookup<Dead> deadLookup,
            ref BufferLookup<HardControlRequest> controlLookup, ref BufferLookup<Slow> slowLookup)
        {
            for (int i = 0; i < targets.Length; i++)
            {
                EnemySpatialEntry target = targets[i];

                if (DamageUtility.WasAlreadyHit(history, target.Entity))
                    continue;

                if (!damageLookup.HasBuffer(target.Entity))
                    continue;

                history.Add(new ProjectileHitHistory { Entity = target.Entity });

                float damage = p.Damage * modifiers.DamageMultiplier;
                if (split) damage *= settings.SplitDamageMultiplier;
                if (phase.Returning) damage *= settings.ReturnDamageMultiplier;

                bool applied = DamageUtility.TryAddDamage(target.Entity, ref healthLookup, ref damageLookup, ref deadLookup,
                    new DamageEvent
                    {
                        Source = p.Source,
                        Amount = damage,
                        Element = p.Element
                    });

                if (applied && !phase.Returning && controlLookup.HasBuffer(target.Entity))
                {
                    ApplyKnockback(target, p, wave, modifiers, phase, settings, start,
                        split, ref controlLookup);
                    if (split && settings.SplitSlowAmount > 0f && settings.SplitSlowDuration > 0f && slowLookup.HasBuffer(target.Entity))
                        SlowUtility.ApplyOrRefresh(slowLookup[target.Entity], entity,
                            math.clamp(settings.SplitSlowAmount * modifiers.EffectStrengthMultiplier, 0f, SlowUtility.UPPER_BOUND),
                            settings.SplitSlowDuration * modifiers.DurationMultiplier);
                }
            }
        }

        private static void ApplyKnockback(in EnemySpatialEntry target, in Projectile p,
            in WaterWave wave, in ProjectileModifierSnapshot modifiers,
            in WaterWaveEvolutionState phase, in WaterWaveEvolutionDefinition settings,
            float2 start, bool split, ref BufferLookup<HardControlRequest> controlLookup)
        {
            float effectiveKnockback = wave.KnockbackDistance * modifiers.EffectStrengthMultiplier;

            ForcedDisplacement displacement = default;

            displacement.Direction = p.Direction;

            if (split)
            {
                effectiveKnockback *= settings.SplitKnockbackDistanceMultiplier;
                float2 side = new float2(-p.Direction.y, p.Direction.x);
                float lateral = math.dot(target.Position - start, side);
                float sign = math.abs(lateral) <= 0.0001f
                    ? ((target.Entity.Index & 1) == 0 ? 1f : -1f)
                    : math.sign(lateral);
                const float forwardBias = 0.15f;
                displacement.Direction = math.normalizesafe(side * sign + p.Direction * forwardBias, p.Direction);

                float lateralRemaining = math.max(0f,
                    phase.SplitHalfWidth - math.abs(lateral) + target.Radius);
                float distanceToEdge = lateralRemaining * math.sqrt(1f + forwardBias * forwardBias);
                effectiveKnockback = math.min(math.max(0f, effectiveKnockback), distanceToEdge);
            }

            displacement.RemainingDistance = effectiveKnockback;
            displacement.Speed = wave.KnockbackSpeed * (split ? settings.SplitKnockbackSpeedMultiplier : 1f);
            if (split)
            {
                const float speedFactor = 0.5f;
                const float minimumPushDuration = 0.25f;
                displacement.Speed = math.min(displacement.Speed * speedFactor,
                    effectiveKnockback / minimumPushDuration);
            }

            HardControlUtility.QueueDisplacement(controlLookup[target.Entity], displacement.Direction,
                displacement.RemainingDistance, displacement.Speed);
        }
    }
}
