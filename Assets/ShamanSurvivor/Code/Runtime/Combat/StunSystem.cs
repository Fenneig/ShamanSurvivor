using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameMovementSystemGroup))]
    public partial struct StunSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            foreach (var stun in SystemAPI.Query<RefRW<Stun>>())
                stun.ValueRW.RemainingDuration = math.max(0f, stun.ValueRO.RemainingDuration - dt);
        }
    }
}
