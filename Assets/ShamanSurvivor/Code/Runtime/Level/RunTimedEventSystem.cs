using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameSimulationSystemGroup), OrderFirst = true)]
    [UpdateAfter(typeof(RunTimerSystem))]
    [UpdateBefore(typeof(GameInputSystemGroup))]
    public partial struct RunTimedEventSystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<RunTime>();

        public void OnUpdate(ref SystemState state)
        {
            double elapsed = SystemAPI.GetSingleton<RunTime>().Elapsed;
            var events = SystemAPI.GetSingletonBuffer<RunTimedEvent>();
            for (int i = 0; i < events.Length; i++)
            {
                var item = events[i];
                if (item.Time > elapsed) break;
                if (item.Fired) continue;
                item.Fired = true;
                events[i] = item;
            }
        }
    }
}