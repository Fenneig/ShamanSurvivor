using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameMovementSystemGroup))]
    [UpdateAfter(typeof(PlayerMoveSystem))]
    public partial struct EnemyMovementSystem : ISystem
    {
        private EntityQuery _wallQuery;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _wallQuery = state.GetEntityQuery(ComponentType.ReadOnly<StoneWall>());
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<EnemyTag>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
            float3 playerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position;
            HitRadius playerHitRadius = SystemAPI.GetComponent<HitRadius>(playerEntity);

            var walls = _wallQuery.ToComponentDataArray<StoneWall>(Allocator.TempJob);
            var job = new MoveEnemiesJob
            {
                Walls = walls,
                DeltaTime = SystemAPI.Time.DeltaTime,
                TargetPosition = playerPosition.xy,
                TargetRadius = playerHitRadius.Value
            };

            state.Dependency = walls.Dispose(job.ScheduleParallel(state.Dependency));
        }
    }
}