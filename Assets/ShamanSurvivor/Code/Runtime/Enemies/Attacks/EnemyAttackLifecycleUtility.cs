using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class EnemyAttackLifecycleUtility
    {
        private const float MinTravel = 0.001f;

        public static void Start(ref EnemyAttackState state, in EnemyAttackDefinition definition,
            int index, float2 position, float2 direction, float length, float2 targetPosition)
        {
            state.Phase = EnemyAttackPhase.Windup;
            state.Index = index;
            state.Remaining = definition.WindupDuration;
            state.WindupDuration = definition.WindupDuration;
            state.Start = position;
            state.TargetPosition = definition.AttackType == EnemyAttackType.TargetedArea ? targetPosition : position;
            state.Direction = direction;
            state.PathLength = length;
            state.Travelled = 0f;
            state.HitRadius = definition.AttackType == EnemyAttackType.TargetedArea
                ? definition.Radius
                : definition.AttackType == EnemyAttackType.Projectile
                    ? definition.ProjectileHitRadius : definition.HitSize.y * 0.5f;
            state.TelegraphFillMode = definition.TelegraphFillMode;
            state.HitPlayer = false;
        }

        public static bool PathInvalid(in EnemyAttackState state, float2 position)
        {
            float2 expected = state.Start + state.Direction * state.Travelled;
            return math.distancesq(expected, position) > MinTravel * MinTravel;
        }

        public static void Finish(ref EnemyAttackState state, DynamicBuffer<EnemyAttackDefinition> attacks, double now)
        {
            if (state.Index >= 0 && state.Index < attacks.Length)
            {
                var definition = attacks[state.Index];
                definition.NextReadyTime = now + definition.Cooldown;
                attacks[state.Index] = definition;
            }
            state.Phase = EnemyAttackPhase.Idle;
            state.Index = -1;
            state.Remaining = 0f;
            state.WindupDuration = 0f;
            state.HitPlayer = false;

        }

        public static void Recover(ref EnemyAttackState state, DynamicBuffer<EnemyAttackDefinition> attacks,
            in EnemyAttackDefinition definition, double now)
        {
            state.Phase = EnemyAttackPhase.Recovery;
            state.Remaining = definition.RecoveryDuration;
            if (state.Remaining <= 0f) Finish(ref state, attacks, now);
        }
    }
}
