using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(WaterWaveSystem))]
    [UpdateBefore(typeof(ForcedDisplacementSystem))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct WaterWhirlpoolSystem : ISystem
    {
        public void OnCreate(ref SystemState state) =>
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        public void OnUpdate(ref SystemState state)
        {
            state.Dependency.Complete();
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);
            ref var gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>());
            gridSystem.BuildHandle.Complete();
            var grid = gridSystem.Grid.AsReadOnly();
            var health = SystemAPI.GetComponentLookup<Health>(true);
            var damage = SystemAPI.GetBufferLookup<DamageEvent>();
            var dead = SystemAPI.GetComponentLookup<Dead>();
            using NativeList<EnemySpatialEntry> targets = new(Allocator.Temp);
            foreach (var (zone,
                         pose,
                         entity) in
                     SystemAPI.Query<RefRW<WaterWhirlpool>, 
                             RefRO<LocalTransform>>()
                         .WithEntityAccess())
            {
                float dt = math.min(SystemAPI.Time.DeltaTime, zone.ValueRO.Remaining);
                zone.ValueRW.Remaining -= dt;
                float interval = math.max(0.01f, zone.ValueRO.DamageInterval);
                zone.ValueRW.TickElapsed += dt;
                int ticks = (int)math.floor((zone.ValueRO.TickElapsed + 0.000001f) / interval);
                zone.ValueRW.TickElapsed = math.max(0f, zone.ValueRO.TickElapsed - ticks * interval);
                SpatialQuery.CollectInRadius(grid, pose.ValueRO.Position.xy, zone.ValueRO.Radius, targets);
                foreach (var target in targets)
                {
                    if (ticks > 0 && zone.ValueRO.Damage > 0f && dead.HasComponent(target.Entity))
                        DamageUtility.TryAddDamage(target.Entity, ref health, ref damage, ref dead, new DamageEvent
                        {
                            Source = zone.ValueRO.Source, Element = zone.ValueRO.Element,
                            Amount = zone.ValueRO.Damage * ticks
                        });
                    
                    if (!SystemAPI.HasComponent<ForcedDisplacement>(target.Entity) ||
                        !SystemAPI.HasComponent<LocalTransform>(target.Entity)) continue;
                    
                    if (SystemAPI.HasComponent<Dead>(target.Entity) &&
                        SystemAPI.IsComponentEnabled<Dead>(target.Entity)) continue;
                    
                    var displacement = SystemAPI.GetComponent<ForcedDisplacement>(target.Entity);
                    float2 offset = pose.ValueRO.Position.xy - SystemAPI.GetComponent<LocalTransform>(target.Entity).Position.xy;
                    displacement.Direction = math.normalizesafe(offset);
                    displacement.RemainingDistance = math.min(math.length(offset), zone.ValueRO.PullSpeed * dt);
                    displacement.Speed = zone.ValueRO.PullSpeed;
                    SystemAPI.SetComponent(target.Entity, displacement);
                }

                if (zone.ValueRO.Remaining <= 0) ecb.DestroyEntity(entity);
            }
        }
    }
}