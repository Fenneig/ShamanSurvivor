using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    internal static class LightningOrbEvolutionUtility
    {
        public static void Initialize(ref LightningOrbEvolutionState state, EvolutionId evolution, in LightningShieldDefinition settings)
        {
            if (state.Evolution == evolution)
                return;

            state = new LightningOrbEvolutionState
            {
                Evolution = evolution,
                DischargeRemaining = math.max(0.01f, settings.DischargeInterval)
            };
        }

        public static void UpdateDischarge(ref LightningOrbEvolutionState state, in LightningOrb orb,
            float2 position, float dt, in LightningShieldDefinition settings,
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            NativeList<EnemySpatialEntry> targets, ref ComponentLookup<Health> health,
            ref BufferLookup<DamageEvent> damage, ref ComponentLookup<Dead> dead,
            DynamicBuffer<LightningShieldVisualEvent> events)
        {
            state.DischargeRemaining -= dt;
            if (state.DischargeRemaining > 0f)
                return;

            float interval = math.max(0.01f, settings.DischargeInterval);
            state.DischargeRemaining += interval * (1f + math.floor(-state.DischargeRemaining / interval));
            targets.Clear();
            float range = math.max(0.01f, settings.DischargeRange);
            SpatialQuery.CollectInRadius(grid, position, range, targets);
            Entity target = FindNearest(position, range, targets, ref health, ref damage, ref dead, out float2 targetPosition);
          
            if (target != Entity.Null && ApplyDamage(target, orb, settings.DischargeDamageMultiplier, ref health, ref damage, ref dead))
                Publish(events, new LightningShieldVisualEvent
                { Kind = LightningShieldVisualKind.Discharge, From = position, To = targetPosition });
        }

        public static void OnContact(ref LightningOrbEvolutionState state, in LightningOrb orb,
            float2 position, in LightningShieldDefinition settings,
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            NativeList<EnemySpatialEntry> targets, ref ComponentLookup<Health> health,
            ref BufferLookup<DamageEvent> damage, ref ComponentLookup<Dead> dead,
            DynamicBuffer<LightningShieldVisualEvent> events)
        {
            state.ContactHits++;
            
            if (state.ContactHits < math.max(1, settings.OverloadHits))
                return;

            state.ContactHits = 0;
            targets.Clear();
            float radius = math.max(0.01f, settings.OverloadRadius);
            SpatialQuery.CollectInRadius(grid, position, radius, targets);
            Publish(events, new LightningShieldVisualEvent
            {
                Kind = LightningShieldVisualKind.Overload, From = position, Radius = radius
            });
            
            foreach (var entry in targets)
                ApplyDamage(entry.Entity, orb, settings.OverloadDamageMultiplier, ref health, ref damage, ref dead);
        }

        private static Entity FindNearest(float2 position, float range, NativeList<EnemySpatialEntry> targets,
            ref ComponentLookup<Health> health, ref BufferLookup<DamageEvent> damage, ref ComponentLookup<Dead> dead,
            out float2 targetPosition)
        {
            targetPosition = default;
            Entity nearest = Entity.Null;
            float best = range * range;
            foreach (var entry in targets)
            {
                if (!dead.HasComponent(entry.Entity) ||
                    !DamageUtility.IsDamageable(entry.Entity, ref health, ref damage, ref dead))
                    continue;

                float distance = math.distancesq(position, entry.Position);
                if (distance > best)
                    continue;

                best = distance;
                nearest = entry.Entity;
                targetPosition = entry.Position;
            }
            return nearest;
        }

        private static void Publish(DynamicBuffer<LightningShieldVisualEvent> events, LightningShieldVisualEvent visualEvent)
        {
            if (events.IsCreated && events.Length < 256)
                events.Add(visualEvent);
        }

        private static bool ApplyDamage(Entity target, in LightningOrb orb, float multiplier, 
            ref ComponentLookup<Health> health, ref BufferLookup<DamageEvent> damage, ref ComponentLookup<Dead> dead)
        {
            if (multiplier <= 0f || !dead.HasComponent(target))
                return false;

            return DamageUtility.TryAddDamage(target, ref health, ref damage, ref dead, new DamageEvent
            {
                Source = orb.Owner,
                Amount = orb.Damage * multiplier,
                Element = orb.Element
            });
        }
    }
}
