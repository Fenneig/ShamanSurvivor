using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class EnemyAttackSelectionUtility
    {
        private const float MinTravel = 0.001f;

        public static bool TrySelect(DynamicBuffer<EnemyAttackDefinition> attacks,
            float2 position, float2 player, float bodyRadius, double now, in ArenaBounds arena,
            NativeArray<StoneWall> walls, ref Random random, out int index, out float2 direction,
            out float pathLength)
        {
            index = -1;
            pathLength = 0f;
            float2 toPlayer = player - position;
            float distance = math.length(toPlayer);
            direction = math.normalizesafe(toPlayer, new float2(1f, 0f));
            double total = 0d;
            for (int i = 0; i < attacks.Length; i++)
            {
                var definition = attacks[i];
                if (!math.isfinite(definition.Weight) || definition.Weight <= 0f ||
                    definition.NextReadyTime > now || distance < definition.MinRange || distance > definition.MaxRange)
                    continue;
                float length;
                if (definition.AttackType == EnemyAttackType.TargetedArea)
                {
                    if (definition.HitShape != EnemyAttackHitShape.Circle ||
                        !math.isfinite(definition.Radius) || definition.Radius <= 0f)
                        continue;
                    length = 0f;
                }
                else
                {
                    if (definition.HitShape != EnemyAttackHitShape.Capsule ||
                        (definition.AttackType != EnemyAttackType.Dash && definition.AttackType != EnemyAttackType.LineStrike &&
                         definition.AttackType != EnemyAttackType.Projectile))
                        continue;
                    if (distance <= MinTravel && definition.AttackType == EnemyAttackType.Dash)
                        continue;
                    length = definition.AttackType == EnemyAttackType.Projectile
                        ? definition.ProjectileRange
                        : EnemyDashUtility.ClipDistance(position, direction, definition.HitSize.x,
                            bodyRadius, arena, walls);
                    if (length <= MinTravel) continue;
                }
                total += definition.Weight;
                if (index < 0 || random.NextFloat() * total < definition.Weight)
                {
                    index = i;
                    pathLength = length;
                }
            }
            return index >= 0;
        }
    }
}
