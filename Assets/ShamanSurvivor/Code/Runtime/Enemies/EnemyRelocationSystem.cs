using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameSpawnSystemGroup))]
    [UpdateAfter(typeof(EnemySpawnerSystem))]
    public partial struct EnemyRelocationSystem : ISystem
    {
        private EntityQuery _wallQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EnemyRelocation>();
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<CameraBounds>();
            state.RequireForUpdate<EnemySpawnSettings>();
            state.RequireForUpdate<RunTime>();
            state.RequireForUpdate<RunRandomSeed>();
            _wallQuery = state.GetEntityQuery(ComponentType.ReadOnly<StoneWall>());
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var camera = SystemAPI.GetSingleton<CameraBounds>();
            if (!camera.Valid)
                return;

            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            float2 origin = SystemAPI.GetComponent<LocalTransform>(player).Position.xy;
            var settings = SystemAPI.GetSingleton<EnemySpawnSettings>();
            var walls = _wallQuery.ToComponentDataArray<StoneWall>(Allocator.TempJob);

            var job = new RelocateEnemiesJob
            {
                Arena = SystemAPI.GetSingleton<ArenaBounds>(),
                Camera = camera,
                Settings = settings,
                Origin = origin,
                Elapsed = SystemAPI.GetSingleton<RunTime>().Elapsed,
                Seed = RunRandomUtility.Derive(SystemAPI.GetSingleton<RunRandomSeed>().Value, RunRandomUtility.RelocationStream),
                Walls = walls
            };
            state.Dependency = job.ScheduleParallel(state.Dependency);
            state.Dependency = walls.Dispose(state.Dependency);
        }

        [BurstCompile]
        [WithAll(typeof(EnemyTag))]
        [WithNone(typeof(Dead))]
        private partial struct RelocateEnemiesJob : IJobEntity
        {
            public ArenaBounds Arena;
            public CameraBounds Camera;
            public EnemySpawnSettings Settings;
            public float2 Origin;
            public double Elapsed;
            public uint Seed;
            [ReadOnly] public NativeArray<StoneWall> Walls;

            private void Execute(Entity entity, ref LocalTransform transform,
                ref EnemyRelocation relocation, in HitRadius hitRadius, in Health health)
            {
                if (!relocation.Enabled || health.Current <= 0f || Elapsed < relocation.NextAttemptTime)
                    return;

                float2 position = transform.Position.xy;
                float distanceSq = math.distancesq(Origin, position);
                if (distanceSq <= relocation.Distance * relocation.Distance)
                    return;

                float radius = math.max(0f, hitRadius.Value);
                if (!ArenaSpawnUtility.IsOutsideCamera(Camera, Origin, position, radius, Settings.CameraMargin))
                    return;

                relocation.NextAttemptTime = Elapsed + relocation.Cooldown;
                uint seed = math.hash(new uint4(Seed, (uint)entity.Index, (uint)entity.Version, math.asuint((float)Elapsed)));
                var random = new Random(math.max(1u, seed));

                if (!ArenaSpawnUtility.TryGetPositionAtDistance(Arena, Camera, Settings, Origin,
                        radius, relocation.SpawnDistance, Walls, ref random, out float2 destination))
                    return;

                float3 result = transform.Position;
                result.xy = destination;
                transform.Position = result;
                relocation.LastRelocatedTime = Elapsed;
            }
        }
    }
}
