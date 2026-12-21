using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [WithAll(typeof(ProjectileTag))]
    [WithNone(typeof(ProjectileHitEvent),typeof(PiercingProjectile))]
    public partial struct MoveProjectileJob : IJobEntity
    {
        [ReadOnly] public NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly Grid;
        [ReadOnly] public ComponentLookup<Dead> DeadLookup;

        public EntityCommandBuffer.ParallelWriter ECB;

        public float DeltaTime;

        private void Execute(
            [ChunkIndexInQuery] int sortKey,
            Entity entity,
            ref LocalTransform transform,
            ref Projectile projectile,
            in ProjectileBody body, ref ProjectileFlight flight)
        {
            bool distanceMode = flight.Mode == ProjectileFlightMode.TravelDistance;
            float2 start = transform.Position.xy;
            ProjectileFlightStep movement = default;
            float2 end;
            if (distanceMode)
            {
                if (flight.End.Reason == ProjectileEndReason.OnHit)
                    flight.End = default;
                
                if (flight.End.Reason != ProjectileEndReason.None) 
                    return;
                
                movement = ProjectileFlightUtility.Plan(flight, projectile, start, DeltaTime);
                end = movement.End;
            }
            else
            {
                projectile.RemainingLifetime -= DeltaTime;
                if (projectile.RemainingLifetime <= 0f)
                {
                    ECB.DestroyEntity(sortKey, entity);
                    return;
                }
                end = start + projectile.Direction * projectile.Speed * DeltaTime;
            }
            bool hit = SpatialQuery.TryFindFirstDamageableHit(Grid, start, end, body.HitRadius, DeadLookup, out float hitT ,out Entity hitEntity);
            if (hit) 
            {
                float2 hitPosition = math.lerp(start, end, hitT);

                float3 position = transform.Position;
                position.xy = hitPosition;
                transform.Position = position;

                if (distanceMode)
                {
                    movement.End = hitPosition;
                    movement.Seconds *= math.saturate(hitT);
                    movement.Reason = ProjectileEndReason.OnHit;
                    ProjectileFlightUtility.Commit(ref flight, ref projectile, start, movement);
                }

                ECB.AddComponent(sortKey, entity, new ProjectileHitEvent
                {
                    Target = hitEntity,
                    Position = hitPosition
                });

                return;
            }

            float3 newPosition = transform.Position;
            newPosition.xy = end;
            transform.Position = newPosition;
            if (distanceMode)
            {
                ProjectileFlightUtility.Commit(ref flight, ref projectile, start, movement);
                if (flight.End.Reason != ProjectileEndReason.None)
                    ECB.DestroyEntity(sortKey, entity);
            }
        }
    }
}
