using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using ShamanSurvivor.Shared;

namespace ShamanSurvivor.Runtime
{
    public static class EnemyAttackLifecycleUtility
    {
        private const float MinTravel = 0.001f;

        // Stage 5: first eligible entry, not weighted selection or attack budget.
        public static void TryStart(ref EnemyAttackState state, DynamicBuffer<EnemyAttackDefinition> attacks,
            float2 position, float2 player, float bodyRadius, double now, in ArenaBounds arena,
            NativeArray<StoneWall> walls)
        {
            float2 toPlayer = player - position;
            float distance = math.length(toPlayer);
            if (distance <= MinTravel) return;
            for (int i = 0; i < attacks.Length; i++)
            {
                var definition = attacks[i];
                if (definition.AttackType != EnemyAttackType.Dash || definition.HitShape != EnemyAttackHitShape.Capsule ||
                    definition.Weight <= 0f || definition.NextReadyTime > now || distance < definition.MinRange || distance > definition.MaxRange)
                    continue;
                float2 direction = toPlayer / distance;
                float length = EnemyDashUtility.ClipDistance(position, direction, definition.HitSize.x, bodyRadius, arena, walls);
                if (length <= MinTravel) continue;
                state.Phase = EnemyAttackPhase.Windup;
                state.Index = i;
                state.Remaining = definition.WindupDuration;
                state.WindupDuration = definition.WindupDuration;
                state.Start = position;
                state.Direction = direction;
                state.PathLength = length;
                state.Travelled = 0f;
                state.HitRadius = definition.HitSize.y * 0.5f;
                state.TelegraphFillMode = definition.TelegraphFillMode;
                state.HitPlayer = false;
                return;
            }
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
            // BlockContactThisFrame is deliberately retained through the end of a dash.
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
