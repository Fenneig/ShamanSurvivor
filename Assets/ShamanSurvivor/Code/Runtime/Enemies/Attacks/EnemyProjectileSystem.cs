using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(EnemyAttackSystem))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct EnemyProjectileSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EnemyProjectile>();
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            float2 playerPosition = SystemAPI.GetComponent<LocalTransform>(player).Position.xy;
            float playerRadius = SystemAPI.GetComponent<HitRadius>(player).Value;
            var damage = SystemAPI.GetBuffer<DamageEvent>(player);
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);

            foreach (var (transform, projectile, entity) in SystemAPI.Query<RefRW<LocalTransform>, RefRW<EnemyProjectile>>()
                         .WithEntityAccess())
            {
                ref var current = ref projectile.ValueRW;
                if (current.Flight.End.Reason != ProjectileEndReason.None) continue;
                float2 start = transform.ValueRO.Position.xy;
                var step = ProjectileFlightUtility.Plan(current.Flight, current.Motion, start, dt);
                if (EnemyDashUtility.HitsPlayer(start, step.End, current.HitRadius, playerPosition, playerRadius))
                {
                    if (current.Motion.Damage > 0f)
                        damage.Add(new DamageEvent
                        {
                            Source = current.Motion.Source,
                            Amount = current.Motion.Damage,
                            Element = current.Motion.Element
                        });
                    current.Flight.End = new ProjectileEndEvent
                    {
                        Reason = ProjectileEndReason.OnHit,
                        Position = start,
                        Direction = current.Motion.Direction
                    };
                    ecb.DestroyEntity(entity);
                    continue;
                }
                float3 position = transform.ValueRO.Position;
                position.xy = step.End;
                transform.ValueRW.Position = position;
                ProjectileFlightUtility.Commit(ref current.Flight, ref current.Motion, start, step);
                if (current.Flight.End.Reason != ProjectileEndReason.None)
                    ecb.DestroyEntity(entity);
            }
        }
    }
}
