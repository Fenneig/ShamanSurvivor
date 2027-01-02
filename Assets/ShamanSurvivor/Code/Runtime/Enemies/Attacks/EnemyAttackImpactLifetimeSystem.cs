using Unity.Burst;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(EnemyAttackSystem))]
    public partial struct EnemyAttackImpactLifetimeSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<RunTime>();
            state.RequireForUpdate<EnemyAttackImpactEvent>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            double now = SystemAPI.GetSingleton<RunTime>().Elapsed;
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            foreach (var (impact, entity) in SystemAPI.Query<RefRO<EnemyAttackImpactEvent>>().WithEntityAccess())
                if (now >= impact.ValueRO.EndsAt)
                    ecb.DestroyEntity(entity);
        }
    }
}
