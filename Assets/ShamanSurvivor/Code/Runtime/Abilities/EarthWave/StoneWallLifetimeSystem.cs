using Unity.Burst;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(EarthWaveSystem))]
    [UpdateBefore(typeof(ForcedDisplacementSystem))]
    public partial struct StoneWallLifetimeSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<StoneWall>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);
            float dt = SystemAPI.Time.DeltaTime;
            foreach (var (wall, entity) in SystemAPI.Query<RefRW<StoneWall>>().WithEntityAccess())
            {
                wall.ValueRW.RemainingDuration -= dt;
                if (wall.ValueRO.RemainingDuration <= 0f)
                    ecb.DestroyEntity(entity);
            }
        }
    }
}
