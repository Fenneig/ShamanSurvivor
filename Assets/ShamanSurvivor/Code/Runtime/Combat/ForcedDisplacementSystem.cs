using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(WaterWaveSystem))]
    public partial struct ForcedDisplacementSystem : ISystem
    {
        private EntityQuery _wallQuery;
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArenaBounds>();
            _wallQuery = state.GetEntityQuery(ComponentType.ReadOnly<StoneWall>());
        }
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float deltaTime = SystemAPI.Time.DeltaTime;
            ArenaBounds bounds = SystemAPI.GetSingleton<ArenaBounds>();
            var playerLookup = SystemAPI.GetComponentLookup<PlayerTag>(true);
            using var walls = _wallQuery.ToComponentDataArray<StoneWall>(Allocator.Temp);
            var resistanceLookup = SystemAPI.GetComponentLookup<ControlResistance>(true);
            var enemyLookup = SystemAPI.GetComponentLookup<EnemyTag>(true);
            var radiusLookup = SystemAPI.GetComponentLookup<HitRadius>(true);
            foreach (var (transform, displacement, entity) in SystemAPI.Query<RefRW<LocalTransform>, RefRW<ForcedDisplacement>>()
                         .WithNone<EnemyTag>().WithEntityAccess())
            {
                if (displacement.ValueRO.RemainingDistance <= 0f)
                    continue;
                float resistance = resistanceLookup.HasComponent(entity) ? math.saturate(resistanceLookup[entity].Value) : 0f;
                if (resistance >= 1f)
                {
                    displacement.ValueRW.RemainingDistance = 0f;
                    displacement.ValueRW.Speed = 0f;
                    continue;
                }
                float distance = math.min(displacement.ValueRO.Speed * deltaTime, displacement.ValueRO.RemainingDistance);
                float3 position = transform.ValueRO.Position;
                float2 delta = displacement.ValueRO.Direction * distance * (1f - resistance);
                if (enemyLookup.HasComponent(entity) && radiusLookup.HasComponent(entity))
                    position.xy = StoneWallCollisionUtility.Resolve(position.xy, delta, radiusLookup[entity].Value, walls);
                else
                    position.xy += delta;
                if (playerLookup.HasComponent(entity))
                    position.xy = ArenaBoundsUtility.Clamp(bounds, position.xy, radiusLookup.HasComponent(entity) ? radiusLookup[entity].Value : 0f);

                transform.ValueRW.Position = position;
                displacement.ValueRW.RemainingDistance -= distance;
                if (displacement.ValueRW.RemainingDistance <= 0f)
                {
                    displacement.ValueRW.RemainingDistance = 0f;
                    displacement.ValueRW.Speed = 0f;
                }
            }
        }
    }
}
