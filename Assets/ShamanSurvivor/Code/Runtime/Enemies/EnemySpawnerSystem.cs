using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameSpawnSystemGroup))]
    [UpdateAfter(typeof(RunTimedEventSystem))]
    public partial struct EnemySpawnerSystem : ISystem
    {
        private EntityQuery _enemyQuery;
        private EntityQuery _wallQuery;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<CameraBounds>();
            state.RequireForUpdate<EnemySpawnSettings>();
            state.RequireForUpdate<RunTime>();
            state.RequireForUpdate<LevelPhaseState>();
            state.RequireForUpdate<LevelPhase>();
            state.RequireForUpdate<LevelPhaseEnemy>();
            state.RequireForUpdate<PlayerTag>();
            _enemyQuery = state.GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<EnemyTag>() },
                None = new[] { ComponentType.ReadOnly<Dead>() }
            });
            _wallQuery = state.GetEntityQuery(ComponentType.ReadOnly<StoneWall>());
        }

        public void OnUpdate(ref SystemState state)
        {
            var phaseState = SystemAPI.GetSingletonRW<LevelPhaseState>();
            var phases = SystemAPI.GetSingletonBuffer<LevelPhase>(true);
            int index = phaseState.ValueRO.Index;
            if (index < 0 || index >= phases.Length) return;
            double elapsed = SystemAPI.GetSingleton<RunTime>().Elapsed;
            double next = phaseState.ValueRO.NextSpawnTime;
            if (elapsed < next) return;
            var camera = SystemAPI.GetSingleton<CameraBounds>();
            if (!camera.Valid) return;

            LevelPhase phase = phases[index];
            double interval = phase.SpawnInterval;
            phaseState.ValueRW.NextSpawnTime = next + (math.floor((elapsed - next) / interval) + 1d) * interval;
            if (phase.SpawnCount <= 0 || phase.PoolCount <= 0) return;
            int available = math.max(0, phase.EnemyLimit - _enemyQuery.CalculateEntityCount());
            int count = math.min(phase.SpawnCount, available);
            if (count <= 0) return;

            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            float2 origin = SystemAPI.GetComponent<LocalTransform>(player).Position.xy;
            var arena = SystemAPI.GetSingleton<ArenaBounds>();
            var settings = SystemAPI.GetSingleton<EnemySpawnSettings>();
            var pool = SystemAPI.GetSingletonBuffer<LevelPhaseEnemy>(true);
            var random = new Random(math.max(1u, phaseState.ValueRO.RandomState));
            using var walls = _wallQuery.ToComponentDataArray<StoneWall>(Allocator.Temp);
            using var ecb = new EntityCommandBuffer(Allocator.Temp);
            for (int i = 0; i < count; i++)
            {
                Entity prefab = WeightedEnemyUtility.Select(phase, pool, ref random);
                if (!EnemySpawnUtility.TryPrepare(state.EntityManager, prefab, phase.ExperienceMultiplier, out var data)) continue;
                if (!ArenaSpawnUtility.TryGetPosition(arena, camera, settings, origin, data.Radius, walls, ref random, out var position)) continue;
                EnemySpawnUtility.Spawn(ecb, data, position);
            }
            phaseState.ValueRW.RandomState = random.state;
            ecb.Playback(state.EntityManager);
        }
    }
}
