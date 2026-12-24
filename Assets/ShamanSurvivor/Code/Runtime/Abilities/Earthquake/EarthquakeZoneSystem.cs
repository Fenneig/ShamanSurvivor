using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    [UpdateBefore(typeof(ForcedDisplacementSystem))]
    public partial struct EarthquakeZoneSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EarthquakeZone>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            state.Dependency.Complete();
            state.EntityManager.CompleteDependencyBeforeRO<Health>();
            state.EntityManager.CompleteDependencyBeforeRW<DamageEvent>();
            state.EntityManager.CompleteDependencyBeforeRW<Dead>();
            state.EntityManager.CompleteDependencyBeforeRW<Slow>();
            state.EntityManager.CompleteDependencyBeforeRW<ForcedDisplacement>();

            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            gridSystem.BuildHandle.Complete();
            var grid = gridSystem.Grid.AsReadOnly();
            
            ComponentLookup<Health> healthLookup = SystemAPI.GetComponentLookup<Health>(true);
            BufferLookup<DamageEvent> damageLookup = SystemAPI.GetBufferLookup<DamageEvent>();
            ComponentLookup<Dead> deadLookup = SystemAPI.GetComponentLookup<Dead>();
            BufferLookup<Slow> slowLookup = SystemAPI.GetBufferLookup<Slow>();
            var displacement = SystemAPI.GetComponentLookup<ForcedDisplacement>();
            
            EntityCommandBuffer ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);

            float deltaTime = SystemAPI.Time.DeltaTime;

            using NativeList<EnemySpatialEntry> targets = new NativeList<EnemySpatialEntry>(Allocator.Temp);

            using var candidates = new NativeList<EnemySpatialEntry>(Allocator.Temp);
            using var nearby = new NativeList<EnemySpatialEntry>(Allocator.Temp);

            foreach (var (zone, entity)in SystemAPI.Query<RefRW<EarthquakeZone>>()
                         .WithEntityAccess())
            {
                zone.ValueRW.RemainingDuration -= deltaTime;

                if (zone.ValueRO.RemainingDuration <= 0f)
                {
                    ecb.DestroyEntity(entity);
                    continue;
                }
                
                if (zone.ValueRO.Evolution == EvolutionId.Earthquake_WanderingRift)
                    WanderingRiftUtility.Move(ref zone.ValueRW, deltaTime, grid, candidates, nearby, deadLookup);
                if (zone.ValueRO.Evolution == EvolutionId.Earthquake_StalagmiteField && !zone.ValueRO.FieldImpactDone)
                {
                    EarthquakeFieldUtility.Impact(zone.ValueRO, grid, targets, ref healthLookup,
                        ref damageLookup, ref deadLookup, ref displacement);
                    zone.ValueRW.FieldImpactDone = true;
                }
                targets.Clear();
                SpatialQuery.CollectInRadius(grid, zone.ValueRO.Position, zone.ValueRO.Radius, targets);
                float tickInterval = math.max(0.01f, zone.ValueRO.TickInterval);

                float tickTimer = zone.ValueRO.TickTimer - deltaTime;

                int damageTicks = 0;

                while (tickTimer <= 0f)
                {
                    damageTicks++;

                    tickTimer += tickInterval;
                }

                zone.ValueRW.TickTimer = tickTimer;
                zone.ValueRW.VisualTick += (uint)damageTicks;

                EarthquakeZone zoneData = zone.ValueRO;

                for (int i = 0; i < targets.Length; i++)
                {
                    Entity target = targets[i].Entity;

                    if (!deadLookup.HasComponent(target) || deadLookup.IsComponentEnabled(target))
                        continue;

                    float damageMultiplier = 1f;
                    float slowAmount = zoneData.SlowAmount;

                    if (zoneData.IsEpicenter)
                    {
                        float distance = math.distance(targets[i].Position, zoneData.Position);
                        float strength = 1f - math.saturate(distance / math.max(0.0001f, zoneData.Radius));

                        damageMultiplier = math.lerp(1f, zoneData.CenterDamageMultiplier, strength);
                        float slowMultiplier = math.lerp(1f, zoneData.CenterSlowMultiplier, strength);
                        slowAmount = math.clamp(slowAmount * slowMultiplier, 0f, SlowUtility.UPPER_BOUND);
                    }

                    if (slowLookup.HasBuffer(target))
                    {
                        DynamicBuffer<Slow> slowEffects = slowLookup[target];
                        
                        SlowUtility.ApplyOrRefresh(slowEffects, target, slowAmount, deltaTime * 2);
                    }
                    
                    if (damageTicks <= 0)
                        continue;
                    
                    float damage = zoneData.DamagePerTick * damageTicks * damageMultiplier;

                    DamageUtility.TryAddDamage(target, ref healthLookup, ref damageLookup, ref deadLookup,
                        new DamageEvent
                        {
                            Source = zone.ValueRO.Source,
                            Amount = damage,
                            Element = zone.ValueRO.DamageElement
                        });
                }

            }
        }
    }
}