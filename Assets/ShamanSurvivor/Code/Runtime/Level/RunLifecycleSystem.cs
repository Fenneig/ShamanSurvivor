using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(GameSimulationSystemGroup))]
    public partial struct RunLifecycleSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<RunState>();
            state.RequireForUpdate<GameFlowState>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var run = SystemAPI.GetSingletonRW<RunState>();
            var request = SystemAPI.GetSingletonRW<RunRequest>();
            var command = request.ValueRO.Command;
            request.ValueRW.Command = RunCommand.None;
            
            if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out var player) ||
                !SystemAPI.HasComponent<Health>(player)) return;
            
            if (run.ValueRO.Phase == RunPhase.Preparing)
                run.ValueRW.Phase = RunPhase.MainPhase;
            
            if (!RunTransitionUtility.IsActive(run.ValueRO.Phase)) 
                return;
            
            if (SystemAPI.GetComponent<Health>(player).Current <= 0f)
            {
                RunTransitionUtility.Finish(ref run.ValueRW, RunPhase.Defeat);
                return;
            }

            RunTransitionUtility.Apply(ref run.ValueRW, command, SystemAPI.GetSingleton<GameFlowState>().Phase != GamePhase.Playing);
        }
    }
}