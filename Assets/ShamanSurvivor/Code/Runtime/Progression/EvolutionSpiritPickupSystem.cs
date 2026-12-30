using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameMovementSystemGroup))]
    [UpdateAfter(typeof(PlayerMoveSystem))]
    public partial struct EvolutionSpiritPickupSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<EvolutionSpirit>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            if (!SystemAPI.HasComponent<EvolutionEconomyComponents.EvolutionCurrency>(player) ||
                SystemAPI.GetComponent<Health>(player).Current <= 0f)
                return;

            float2 position = SystemAPI.GetComponent<LocalTransform>(player).Position.xy;
            var currency = SystemAPI.GetComponentRW<EvolutionEconomyComponents.EvolutionCurrency>(player);
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);

            foreach (var (spirit, transform, entity) in
                     SystemAPI.Query<RefRO<EvolutionSpirit>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                float radius = spirit.ValueRO.CollectRadius;
                if (math.distancesq(position, transform.ValueRO.Position.xy) > radius * radius)
                    continue;

                if (currency.ValueRO.Amount == int.MaxValue)
                    break;

                currency.ValueRW.Amount++;
                ecb.DestroyEntity(entity);
            }
        }
    }
}
