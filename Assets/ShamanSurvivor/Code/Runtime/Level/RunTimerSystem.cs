using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameSimulationSystemGroup), OrderFirst = true)]
    [UpdateBefore(typeof(LevelPhaseSystem))]
    [UpdateBefore(typeof(GameInputSystemGroup))]
    public partial struct RunTimerSystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<RunTime>();

        public void OnUpdate(ref SystemState state)
        {
            var time = SystemAPI.GetSingletonRW<RunTime>();
            time.ValueRW.Elapsed += SystemAPI.Time.DeltaTime;
        }
    }
}
