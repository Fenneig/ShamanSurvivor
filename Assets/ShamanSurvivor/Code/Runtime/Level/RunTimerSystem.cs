using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameSimulationSystemGroup), OrderFirst = true)]
    [UpdateBefore(typeof(GameInputSystemGroup))]
    public partial struct RunTimerSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<RunTime>();
            state.RequireForUpdate<LevelDefinition>();
        }
        
        public void OnUpdate(ref SystemState state)
        {
            var time = SystemAPI.GetSingletonRW<RunTime>();
            time.ValueRW.Elapsed += SystemAPI.Time.DeltaTime;
            var run = SystemAPI.GetSingletonRW<RunState>();
            
            if (run.ValueRO.Phase == RunPhase.MainPhase &&
                time.ValueRO.Elapsed >= SystemAPI.GetSingleton<LevelDefinition>().MainPhaseDuration)
                run.ValueRW.Phase = RunPhase.FinalPhase;
        }
    }
}