using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct LavaImpactSystem : ISystem
    {
        private EntityQuery _impactEventsQuery;
        private LavaRepeatQueue _repeats;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            _impactEventsQuery = LavaBlastUtility.CreateEventsQuery(ref state);
            _repeats.Initialize();
        }

        public void OnDestroy(ref SystemState state) => _repeats.Dispose();

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref var gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            JobHandle.CombineDependencies(state.Dependency, gridSystem.BuildHandle).Complete();
            var grid = gridSystem.Grid.AsReadOnly();
            var damage = LavaDamageContext.Create(ref state);
            var events = LavaBlastUtility.GetEvents(state.EntityManager, _impactEventsQuery);
            var evolved = SystemAPI.GetBufferLookup<EvolvedAbility>(true);
            var settings = SystemAPI.TryGetSingleton(out LavaEvolutionDefinition definition)
                ? definition : LavaEvolutionDefinition.Default;
            bool hasPool = SystemAPI.TryGetSingleton(out LavaPoolDefinition pool);
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            using var targets = new NativeList<EnemySpatialEntry>(Allocator.Temp);

            _repeats.Advance(SystemAPI.Time.DeltaTime, grid, targets, ref damage, events);

            foreach (var (projectile, hit, impact, snapshot, entity) in
                     SystemAPI.Query<RefRO<Projectile>, RefRO<ProjectileHitEvent>, RefRO<LavaImpact>,
                         RefRO<ProjectileModifierSnapshot>>().WithEntityAccess())
            {
                var blast = LavaBlast.FromImpact(projectile.ValueRO, impact.ValueRO,
                    snapshot.ValueRO, hit.ValueRO.Position);
                LavaBlastUtility.ApplyImpact(blast, grid, targets, ref damage);
                LavaBlastUtility.Emit(events, blast, LavaImpactVisualKind.Base);
                ApplyEvolution(blast, snapshot.ValueRO, GetEvolution(blast.Source, evolved),
                    settings, hasPool, pool, events, ecb);
                ecb.DestroyEntity(entity);
            }
        }

        private void ApplyEvolution(in LavaBlast blast, in ProjectileModifierSnapshot snapshot,
            EvolutionId evolution, in LavaEvolutionDefinition settings, bool hasPool,
            in LavaPoolDefinition pool, DynamicBuffer<LavaImpactVisualEvent> events, EntityCommandBuffer ecb)
        {
            switch (evolution)
            {
                case EvolutionId.LavaEruption_LavaPool:
                    if (hasPool)
                        LavaPoolSpawnUtility.Spawn(ecb, blast.Source, blast.Position, pool, snapshot, blast.Element);
                    break;
                case EvolutionId.LavaEruption_RepeatEruption:
                    _repeats.Schedule(blast, settings, events);
                    break;
            }
        }

        private static EvolutionId GetEvolution(Entity source, BufferLookup<EvolvedAbility> evolved)
        {
            return evolved.HasBuffer(source)
                ? AbilityEvolutionUtility.GetEvolution(evolved[source], AbilityId.LavaEruption)
                : EvolutionId.None;
        }
    }
}
