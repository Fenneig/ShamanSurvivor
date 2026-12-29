using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameSpawnSystemGroup))]
    [UpdateBefore(typeof(EnemySpawnerSystem))]
    public partial struct RunTimedEventSystem : ISystem
    {
        private EntityQuery _wallQuery;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<RunTime>();
            state.RequireForUpdate<RunTimedEvent>();
            state.RequireForUpdate<LevelPhase>();
            state.RequireForUpdate<LevelPhaseState>();
            state.RequireForUpdate<LevelEventSpawnState>();
            state.RequireForUpdate<EnemySpawnSettings>();
            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<CameraBounds>();
            state.RequireForUpdate<PlayerTag>();
            _wallQuery = state.GetEntityQuery(ComponentType.ReadOnly<StoneWall>());
        }

        public void OnUpdate(ref SystemState state)
        {
            double elapsed = SystemAPI.GetSingleton<RunTime>().Elapsed;
            var events = SystemAPI.GetSingletonBuffer<RunTimedEvent>();
            bool due = false;
            
            for (int i = 0; i < events.Length; i++)
            {
                var item = events[i];
                if (item.Time > elapsed) break;
                if (!item.Fired && item.NextAttemptTime <= elapsed) { due = true; break; }
            }
            
            if (!due)
                return;

            var camera = SystemAPI.GetSingleton<CameraBounds>();
           
            if (!camera.Valid)
                return;
          
            var phases = SystemAPI.GetSingletonBuffer<LevelPhase>(true);
            int index = SystemAPI.GetSingleton<LevelPhaseState>().Index;
           
            if (index < 0 || index >= phases.Length) 
                return;
            
            float multiplier = phases[index].ExperienceMultiplier;
            var settings = SystemAPI.GetSingleton<EnemySpawnSettings>();
            var arena = SystemAPI.GetSingleton<ArenaBounds>();
            float2 origin = SystemAPI.GetComponent<LocalTransform>(SystemAPI.GetSingletonEntity<PlayerTag>()).Position.xy;
            var randomState = SystemAPI.GetSingletonRW<LevelEventSpawnState>();
            var random = new Random(math.max(1u, randomState.ValueRO.RandomState));
            using var walls = _wallQuery.ToComponentDataArray<StoneWall>(Allocator.Temp);
            using var ecb = new EntityCommandBuffer(Allocator.Temp);

            for (int i = 0; i < events.Length; i++)
            {
                var item = events[i];
                if (item.Time > elapsed) break;
                if (item.Fired || item.NextAttemptTime > elapsed) continue;
                if (!EnemySpawnUtility.TryPrepare(state.EntityManager, item.Prefab, multiplier, out var data))
                {
                    item.Fired = true;
                    events[i] = item;
                    continue;
                }
                int spawned = 0;
                
                if (item.Swarm)
                {
                    if (ArenaSpawnUtility.TryGetPosition(arena, camera, settings, origin, data.Radius, walls, ref random, out var position))
                    {
                        for (int j = 0; j < item.RemainingCount; j++) EnemySpawnUtility.Spawn(ecb, data, position);
                        spawned = item.RemainingCount;
                    }
                }
                else
                {
                    for (int j = 0; j < item.RemainingCount; j++)
                    {
                        if (!ArenaSpawnUtility.TryGetPosition(arena, camera, settings, origin, data.Radius, walls, ref random, out var position)) continue;
                        EnemySpawnUtility.Spawn(ecb, data, position);
                        spawned++;
                    }
                }
                
                item.RemainingCount -= spawned;
                item.Fired = item.RemainingCount <= 0;
                item.NextAttemptTime = elapsed + settings.EventRetryInterval;
                events[i] = item;
            }
            randomState.ValueRW.RandomState = random.state;
            ecb.Playback(state.EntityManager);
        }
    }
}
