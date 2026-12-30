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
            state.RequireForUpdate<RunRequest>();
            state.RequireForUpdate<GameFlowState>();
            state.RequireForUpdate<RunRandomSeed>();
            state.RequireForUpdate<LevelPhaseState>();
            state.RequireForUpdate<LevelEventSpawnState>();
            state.RequireForUpdate<LevelUpState>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var run = SystemAPI.GetSingletonRW<RunState>();
            var request = SystemAPI.GetSingletonRW<RunRequest>();
            var command = request.ValueRO.Command;
            request.ValueRW.Command = RunCommand.None;

            if (!SystemAPI.TryGetSingletonEntity<PlayerTag>(out var player) ||
                !SystemAPI.HasComponent<Health>(player))
                return;

            if (run.ValueRO.Phase == RunPhase.Preparing)
            {
                var seed = SystemAPI.GetSingletonRW<RunRandomSeed>();
                uint value = seed.ValueRO.RandomizeEachRun
                    ? RunRandomUtility.Generate()
                    : seed.ValueRO.ConfiguredSeed;
                seed.ValueRW.Value = Unity.Mathematics.math.max(1u, value);
                uint root = seed.ValueRO.Value;

                var spawn = SystemAPI.GetSingletonRW<LevelPhaseState>();
                spawn.ValueRW.RandomState = RunRandomUtility.Derive(root, RunRandomUtility.SpawnStream);
                var events = SystemAPI.GetSingletonRW<LevelEventSpawnState>();
                events.ValueRW.RandomState = RunRandomUtility.Derive(root, RunRandomUtility.EventStream);
                var levelUp = SystemAPI.GetSingletonRW<LevelUpState>();
                levelUp.ValueRW.RandomState = RunRandomUtility.Derive(root, RunRandomUtility.LevelUpStream);
                run.ValueRW.Phase = RunPhase.MainPhase;
            }

            if (!RunTransitionUtility.IsActive(run.ValueRO.Phase))
                return;

            RunTransitionUtility.Apply(ref run.ValueRW, command,
                SystemAPI.GetSingleton<GameFlowState>().Phase != GamePhase.Playing);
        }
    }
}
