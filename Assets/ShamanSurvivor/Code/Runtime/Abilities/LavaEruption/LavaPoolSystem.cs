using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct LavaPoolSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<LavaPool>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }
        
        public void OnUpdate(ref SystemState state)
        {
            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);

            JobHandle.CombineDependencies(state.Dependency, gridSystem.BuildHandle).Complete();
            state.EntityManager.CompleteDependencyBeforeRW<Dead>();

            var grid = gridSystem.Grid.AsReadOnly();
            ComponentLookup<Health> healthLookup = SystemAPI.GetComponentLookup<Health>(true);
            BufferLookup<DamageEvent> damageLookup = SystemAPI.GetBufferLookup<DamageEvent>();
            ComponentLookup<Dead> deadLookup = SystemAPI.GetComponentLookup<Dead>();

            EntityCommandBuffer ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);

            using NativeList<EnemySpatialEntry> targets = new NativeList<EnemySpatialEntry>(Allocator.Temp);

            float frameDeltaTime = SystemAPI.Time.DeltaTime;

            foreach (var (poolRef, entity) in SystemAPI.Query<RefRW<LavaPool>>().WithEntityAccess())
            {
                LavaPool pool = poolRef.ValueRO;

                float activeDeltaTime = math.min(frameDeltaTime, math.max(0f, pool.RemainingDuration));

                int ticks = 0;
                if (activeDeltaTime > 0f)
                {
                    pool.TickTimer -= activeDeltaTime;
                    while (pool.TickTimer <= 0f)
                    {
                        ticks++;
                        pool.TickTimer += pool.TickInterval;
                    }
                }

                pool.RemainingDuration -= frameDeltaTime;
                poolRef.ValueRW = pool;

                if (pool.RemainingDuration <= 0f)
                    ecb.DestroyEntity(entity);

                if (ticks == 0 || pool.DamagePerTick <= 0f)
                    continue;

                targets.Clear();
                SpatialQuery.CollectInRadius(grid, pool.Position, pool.Radius, targets);

                float damage = pool.DamagePerTick * ticks;
                for (int i = 0; i < targets.Length; i++)
                {
                    Entity target = targets[i].Entity;
                    DamageUtility.TryAddDamage(
                        target,
                        ref healthLookup,
                        ref damageLookup,
                        ref deadLookup,
                        new DamageEvent
                        {
                            Source = pool.Source,
                            Amount = damage,
                            Element = pool.Element
                        });
                }
            }
        }
    }
}