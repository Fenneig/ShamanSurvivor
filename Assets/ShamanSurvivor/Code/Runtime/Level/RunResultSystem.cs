using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(GameSimulationSystemGroup))]
    [UpdateBefore(typeof(GameMetaSystemGroup))]
    [UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]
    public partial struct RunResultSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<RunState>();
            state.RequireForUpdate<PlayerTag>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var run = SystemAPI.GetSingletonRW<RunState>();
            if (!RunTransitionUtility.IsActive(run.ValueRO.Phase))
                return;

            foreach (var health in SystemAPI.Query<RefRO<Health>>().WithAll<FinalBossTag>())
            {
                if (health.ValueRO.Current > 0f)
                    continue;

                RunTransitionUtility.Finish(ref run.ValueRW, RunPhase.Victory);
                return;
            }

            if (SystemAPI.TryGetSingletonEntity<PlayerTag>(out var player) &&
                SystemAPI.HasComponent<Health>(player) && SystemAPI.GetComponent<Health>(player).Current <= 0f)
                RunTransitionUtility.Finish(ref run.ValueRW, RunPhase.Defeat);
        }
    }
}
