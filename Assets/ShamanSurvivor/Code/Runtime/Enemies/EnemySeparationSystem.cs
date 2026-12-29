using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameSeparationSystemGroup))]
    public partial struct EnemySeparationSystem : ISystem
    {
        private EntityQuery _wallQuery;
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArenaBounds>();
            _wallQuery = state.GetEntityQuery(ComponentType.ReadOnly<StoneWall>());
            state.RequireForUpdate<EnemySeparation>();
        }
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            var grid = gridSystem.Grid.AsReadOnly();
            JobHandle dependency = JobHandle.CombineDependencies(state.Dependency, gridSystem.BuildHandle);
            var walls = _wallQuery.ToComponentDataArray<StoneWall>(Allocator.TempJob);
            var job = new SeparationJob
            {
                Grid = grid,
                Walls = walls,
                Bounds = SystemAPI.GetSingleton<ArenaBounds>(),
                AttackLookup = SystemAPI.GetComponentLookup<EnemyAttackState>(true),
                DeltaTime = SystemAPI.Time.DeltaTime
            };
            JobHandle separationHandle = job.ScheduleParallel(dependency);
            state.Dependency = walls.Dispose(separationHandle);
            gridSystem.RegisterReader(separationHandle);
        }
        [BurstCompile]
        [WithAll(typeof(EnemyTag))]
        public partial struct SeparationJob : IJobEntity
        {
            [ReadOnly] public NativeArray<StoneWall> Walls;
            [ReadOnly] public ComponentLookup<EnemyAttackState> AttackLookup;
            public NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly Grid;
            public ArenaBounds Bounds;
            public float DeltaTime;
            private void Execute(Entity entity, ref LocalTransform transform, in HitRadius hitRadius, in EnemySeparation separation)
            {
                if (separation.Strength <= 0f || EnemyAttackStateUtility.LocksMovement(entity, AttackLookup))
                    return;
                float2 position = transform.Position.xy;
                float2 correction = SpatialQuery.CalculateSeparation(Grid, entity, position, hitRadius.Value, separation.SearchRadius, separation.PersonalSpace);
                float correctionSq = math.lengthsq(correction);
                if (correctionSq <= 0.000001f)
                    return;
                float alpha = 1f - math.exp(-separation.Strength * DeltaTime);
                position = StoneWallCollisionUtility.Resolve(position, correction * alpha, hitRadius.Value, Walls);
                float3 newPosition = transform.Position;
                newPosition.xy = ArenaBoundsUtility.Clamp(Bounds, position, hitRadius.Value);
                transform.Position = newPosition;
            }
        }
    }
}
