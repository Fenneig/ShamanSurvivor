using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameSimulationSystemGroup), OrderFirst = true)]
    [UpdateAfter(typeof(RunTimerSystem))]
    [UpdateBefore(typeof(GameInputSystemGroup))]
    public partial struct LevelPhaseSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<RunTime>();
            state.RequireForUpdate<RunState>();
            state.RequireForUpdate<LevelPhaseState>();
            state.RequireForUpdate<LevelPhase>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var phases = SystemAPI.GetSingletonBuffer<LevelPhase>(true);
           
            if (phases.Length == 0) 
                return;
            
            double elapsed = SystemAPI.GetSingleton<RunTime>().Elapsed;
            var current = SystemAPI.GetSingletonRW<LevelPhaseState>();
            int index = current.ValueRO.Index < 0 ? 0 : current.ValueRO.Index;
           
            while (index < phases.Length - 1 && elapsed >= phases[index].EndTime)
                index++;
            
            if (index == current.ValueRO.Index)
                return;
            
            current.ValueRW.Index = index;
            current.ValueRW.NextSpawnTime = elapsed;
            var run = SystemAPI.GetSingletonRW<RunState>();
            run.ValueRW.Phase = index == phases.Length - 1 ? RunPhase.FinalPhase : RunPhase.MainPhase;
        }
    }
}
