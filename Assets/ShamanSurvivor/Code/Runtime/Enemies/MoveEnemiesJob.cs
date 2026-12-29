using Unity.Collections;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [WithAll(typeof(EnemyTag))]
    public partial struct MoveEnemiesJob : IJobEntity
    {
        [ReadOnly] public ComponentLookup<ControlResistance> ResistanceLookup;
        [ReadOnly] public ComponentLookup<Stun> StunLookup;
        [ReadOnly] public ComponentLookup<EnemyAttackState> AttackLookup;
        [NativeDisableParallelForRestriction] public ComponentLookup<ForcedDisplacement> DisplacementLookup;
        [ReadOnly] public NativeArray<StoneWall> Walls;
        public ArenaBounds Bounds;
        public float DeltaTime;
        public float2 TargetPosition;
        public float TargetRadius;
        private void Execute(Entity entity, ref LocalTransform transform, in EnemyMovement movement,
            in HitRadius hitRadius, DynamicBuffer<Slow> slowEffects)
        {
            if (DeltaTime <= 0f)
                return;
            float2 position = transform.Position.xy;
            float2 toTarget = TargetPosition - position;
            float distance = math.length(toTarget);
            float remaining = math.max(0f, distance - TargetRadius - hitRadius.Value);
            float resistance = StunUtility.GetResistance(entity, ResistanceLookup);
            float speed = math.max(0f, movement.Speed * (1f - SlowUtility.GetStrongest(slowEffects) * (1f - resistance)));
            if (StunUtility.IsActive(entity, StunLookup) || EnemyAttackStateUtility.LocksMovement(entity, AttackLookup)) speed = 0f;
            float2 ownVelocity = math.normalizesafe(toTarget) * speed;
            float2 forcedVelocity = float2.zero;
            if (DisplacementLookup.HasComponent(entity))
            {
                var displacement = DisplacementLookup[entity];
                bool active = displacement.RemainingDistance > 0f && displacement.Speed > 0f && resistance < 1f;
                if (active)
                    ownVelocity *= resistance;
                forcedVelocity = EnemyDisplacementUtility.CalculateForcedVelocity(ref displacement, resistance, DeltaTime);
                displacement.BlocksContactDamage = active && math.lengthsq(forcedVelocity) > math.lengthsq(ownVelocity);
                DisplacementLookup[entity] = displacement;
            }
            float2 ownDelta = math.normalizesafe(ownVelocity) * math.min(math.length(ownVelocity) * DeltaTime, remaining);
            float2 delta = ownDelta + forcedVelocity * DeltaTime;
            float3 result = transform.Position;
            result.xy = StoneWallCollisionUtility.Resolve(position, delta, hitRadius.Value, Walls);
            result.xy = ArenaBoundsUtility.Clamp(Bounds, result.xy, hitRadius.Value);
            transform.Position = result;
        }
    }
}
