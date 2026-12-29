using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameMovementSystemGroup))]
    public partial struct PlayerMoveSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<PlayerTag>();
        }
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float deltaTime = SystemAPI.Time.DeltaTime;
            ArenaBounds bounds = SystemAPI.GetSingleton<ArenaBounds>();
            foreach (var (transform, movement, passiveProgresses, input, hitRadius) in
                     SystemAPI.Query<RefRW<LocalTransform>, RefRO<PlayerMovement>, DynamicBuffer<PassiveProgress>, RefRO<PlayerInput>, RefRO<HitRadius>>()
                         .WithAll<PlayerTag>())
            {
                float3 position = transform.ValueRO.Position;
                float effectiveMove = movement.ValueRO.Speed * (1f + PassiveProgressUtility.GetBonus(passiveProgresses, GlobalPassiveId.MoveSpeed));
                position.xy += input.ValueRO.Move * effectiveMove * deltaTime;
                position.xy = ArenaBoundsUtility.Clamp(bounds, position.xy, hitRadius.ValueRO.Value);
                transform.ValueRW.Position = position;
            }
        }
    }
}
