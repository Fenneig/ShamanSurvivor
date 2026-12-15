using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    // Main-thread combat access. All dependencies are completed before construction.
    public struct LavaDamageContext
    {
        public ComponentLookup<Health> Health;
        public ComponentLookup<Dead> Dead;
        public ComponentLookup<Burning> Burning;
        public BufferLookup<DamageEvent> Damage;

        public static LavaDamageContext Create(ref SystemState state)
        {
            EntityManager em = state.EntityManager;
            em.CompleteDependencyBeforeRO<Health>();
            em.CompleteDependencyBeforeRW<Dead>();
            em.CompleteDependencyBeforeRW<Burning>();
            em.CompleteDependencyBeforeRW<DamageEvent>();
            return new LavaDamageContext
            {
                Health = state.GetComponentLookup<Health>(true),
                Dead = state.GetComponentLookup<Dead>(),
                Burning = state.GetComponentLookup<Burning>(),
                Damage = state.GetBufferLookup<DamageEvent>()
            };
        }

        public bool IsAlive(Entity target)
        {
            return Health.HasComponent(target) && Damage.HasBuffer(target) &&
                   Dead.HasComponent(target) && !Dead.IsComponentEnabled(target);
        }

        public bool IsDead(Entity target)
        {
            return Dead.HasComponent(target) && Dead.IsComponentEnabled(target);
        }

        public bool IsBurning(Entity target)
        {
            return Burning.HasComponent(target) && Burning[target].RemainingDuration > 0f;
        }

        public void ApplyBurn(Entity target, in LavaBlast blast)
        {
            if (!Burning.HasComponent(target))
                return;

            Burning previous = Burning[target];
            Burning[target] = new Burning
            {
                Source = blast.Source,
                DamagePerTick = blast.BurnDamage,
                RemainingDuration = blast.BurnDuration,
                TickInterval = blast.BurnTickInterval,
                TickTimer = previous.RemainingDuration > 0f ? previous.TickTimer : blast.BurnTickInterval
            };
        }

        public bool TryDamage(Entity target, in LavaBlast blast, float amount)
        {
            return DamageUtility.TryAddDamage(target, ref Health, ref Damage, ref Dead,
                new DamageEvent { Source = blast.Source, Amount = amount, Element = blast.Element });
        }
    }

    public static class LavaBlastUtility
    {
        public static void ApplyImpact(in LavaBlast blast,
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            NativeList<EnemySpatialEntry> targets, ref LavaDamageContext damage)
        {
            targets.Clear();
            SpatialQuery.CollectInRadius(grid, blast.Position, blast.Radius, targets);
            foreach (var target in targets)
            {
                Entity entity = target.Entity;
                if (!damage.IsAlive(entity))
                    continue;

                float amount = blast.Damage;
                if (damage.IsBurning(entity))
                    amount *= blast.BurningTargetDamageMultiplier;

                // Preserve base impact semantics: ignite before potentially lethal damage.
                damage.ApplyBurn(entity, blast);
                damage.TryDamage(entity, blast, amount);
            }
        }

        public static EntityQuery CreateEventsQuery(ref SystemState state)
        {
            return state.GetEntityQuery(ComponentType.ReadOnly<PresentationEventQueueTag>(),
                ComponentType.ReadWrite<LavaImpactVisualEvent>());
        }

        public static DynamicBuffer<LavaImpactVisualEvent> GetEvents(EntityManager em, EntityQuery query)
        {
            if (query.CalculateEntityCount() != 1)
                return default;
            em.CompleteDependencyBeforeRW<LavaImpactVisualEvent>();
            return em.GetBuffer<LavaImpactVisualEvent>(query.GetSingletonEntity());
        }

        public static void Emit(DynamicBuffer<LavaImpactVisualEvent> events, in LavaBlast blast,
            LavaImpactVisualKind kind, uint id = 0, float duration = 0f)
        {
            if (!events.IsCreated)
                return;
            events.Add(new LavaImpactVisualEvent
            {
                Position = blast.Position, Radius = blast.Radius,
                Kind = kind, Id = id, Duration = duration
            });
        }
    }
}
