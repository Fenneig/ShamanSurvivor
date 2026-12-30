using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(ForcedDisplacementSystem))]
    [UpdateBefore(typeof(ContactDamageSystem))]
    public partial struct EnemyMovementSystem : ISystem
    {
        private EntityQuery _wallQuery;
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArenaBounds>();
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
                Bounds = SystemAPI.GetSingleton<ArenaBounds>(),
                StunLookup = SystemAPI.GetComponentLookup<Stun>(true),
                ResistanceLookup = SystemAPI.GetComponentLookup<ControlResistance>(true),
                AttackLookup = SystemAPI.GetComponentLookup<EnemyAttackState>(true),
                BehaviorLookup = SystemAPI.GetComponentLookup<EnemyCombatBehavior>(true),
                DisplacementLookup = SystemAPI.GetComponentLookup<ForcedDisplacement>(),
                Walls = walls,
                DeltaTime = SystemAPI.Time.DeltaTime,
                TargetPosition = playerPosition.xy,
                TargetRadius = playerHitRadius.Value
            };
            state.Dependency = job.ScheduleParallel(state.Dependency);
            state.Dependency = walls.Dispose(state.Dependency);
        }
    }
}
