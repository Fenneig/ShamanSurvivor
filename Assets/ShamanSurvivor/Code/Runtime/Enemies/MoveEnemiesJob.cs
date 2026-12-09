using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [WithAll(typeof(EnemyTag))]
    public partial struct MoveEnemiesJob : IJobEntity
    {
        [ReadOnly] public NativeArray<StoneWall> Walls;
        public float DeltaTime;
        public float2 TargetPosition;
        public float TargetRadius;
        
        private void Execute(Entity entity, ref LocalTransform transform, in EnemyMovement movement, in HitRadius hitRadius, DynamicBuffer<Slow> slowEffects)
        {
            float2 position = StoneWallCollisionUtility.Resolve(transform.Position.xy, float2.zero, hitRadius.Value, Walls);
            transform.Position.xy = position;
            float2 toTarget = TargetPosition - position;
            
            float distanceSq = math.lengthsq(toTarget);
            float stopDistance = TargetRadius + hitRadius.Value;
            float stopDistanceSq = stopDistance * stopDistance;
            
            if (distanceSq <= math.max(stopDistanceSq, 0.000001f))
                return;
            
            float slowAmount = 0f;
            
            slowAmount = SlowUtility.GetStrongest(slowEffects);
            
            float distance = math.sqrt(distanceSq);
            float2 direction = toTarget / distance;
            float remainingDistance = distance - stopDistance;
            float effectiveSpeed = movement.Speed * (1f - slowAmount);
            float movementDistance = math.min(effectiveSpeed * DeltaTime, remainingDistance);
            transform.Position.xy = StoneWallCollisionUtility.Resolve(position, direction * movementDistance, hitRadius.Value, Walls);
        }
    }
}