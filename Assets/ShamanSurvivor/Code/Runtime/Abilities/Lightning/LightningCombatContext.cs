using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    // Main-thread combat context; no persistent allocations or structural changes.
    internal struct LightningCombatContext
    {
        private ComponentLookup<Health> _health;
        private ComponentLookup<Dead> _dead;
        private BufferLookup<DamageEvent> _damage;
        private DynamicBuffer<LightningImpactVisualEvent> _events;

        public NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly Grid;

        public static EntityQuery CreateEventsQuery(ref SystemState state)
        {
            return state.GetEntityQuery(ComponentType.ReadOnly<PresentationEventQueueTag>(),
                ComponentType.ReadWrite<LightningImpactVisualEvent>());
        }

        public static LightningCombatContext Create(ref SystemState state, EntityQuery eventsQuery)
        {
            SystemHandle handle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem grid = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(handle);
            JobHandle.CombineDependencies(state.Dependency, grid.BuildHandle).Complete();
            EntityManager em = state.EntityManager;
            em.CompleteDependencyBeforeRO<Health>();
            em.CompleteDependencyBeforeRW<Dead>();
            em.CompleteDependencyBeforeRW<DamageEvent>();
            em.CompleteDependencyBeforeRW<LightningImpactVisualEvent>();

            DynamicBuffer<LightningImpactVisualEvent> events = default;
            if (eventsQuery.CalculateEntityCount() == 1)
                events = em.GetBuffer<LightningImpactVisualEvent>(eventsQuery.GetSingletonEntity());

            return new LightningCombatContext
            {
                Grid = grid.Grid.AsReadOnly(),
                _health = state.GetComponentLookup<Health>(true),
                _dead = state.GetComponentLookup<Dead>(),
                _damage = state.GetBufferLookup<DamageEvent>(),
                _events = events
            };
        }

        public bool TryDamage(Entity target, in Projectile projectile, float amount)
        {
            if (!_dead.HasComponent(target) || _dead.IsComponentEnabled(target))
                return false;

            return DamageUtility.TryAddDamage(target, ref _health, ref _damage, ref _dead,
                new DamageEvent { Source = projectile.Source, Amount = amount, Element = projectile.Element });
        }

        public void Emit(LightningImpactVisualKind kind, float2 position, float radius)
        {
            if (!_events.IsCreated)
                return;

            _events.Add(new LightningImpactVisualEvent { Kind = kind, Position = position, Radius = radius });
        }
    }
}
