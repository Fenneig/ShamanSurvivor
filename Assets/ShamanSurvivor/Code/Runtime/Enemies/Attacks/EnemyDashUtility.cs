using Unity.Collections;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    // Straight dash: the same clipped centerline is used by the telegraph and hit test.
    public static class EnemyDashUtility
    {
        private const float Epsilon = 0.00001f;
        private const float Skin = 0.002f;

        public static float ClipDistance(float2 start, float2 direction, float length,
            float bodyRadius, in ArenaBounds arena, NativeArray<StoneWall> walls)
        {
            if (!ArenaBoundsUtility.Contains(arena, start, bodyRadius)) return 0f;
            float2 min = arena.Min + bodyRadius;
            float2 max = arena.Max - bodyRadius;
            float result = math.max(0f, length);
            for (int axis = 0; axis < 2; axis++)
            {
                float d = direction[axis];
                if (d > Epsilon) result = math.min(result, (max[axis] - start[axis]) / d);
                else if (d < -Epsilon) result = math.min(result, (min[axis] - start[axis]) / d);
            }
            for (int i = 0; i < walls.Length && result > Epsilon; i++)
            {
                var wall = walls[i];
                if (wall.RemainingDuration <= 0f) continue;
                float2 n = math.normalizesafe(wall.Normal, new float2(1f, 0f));
                float2 t = new float2(-n.y, n.x);
                float2 offset = start - wall.Position;
                float2 p = new float2(math.dot(offset, n), math.dot(offset, t));
                float2 d = new float2(math.dot(direction, n), math.dot(direction, t));
                float2 half = new float2(wall.HalfThickness, wall.HalfWidth) + bodyRadius;
                if (TryRayBox(p, d, half, out float enter))
                    result = math.min(result, math.max(0f, enter - Skin));
            }
            return math.max(0f, result);
        }

        private static bool TryRayBox(float2 p, float2 d, float2 half, out float enter)
        {
            enter = -float.MaxValue;
            float exit = float.MaxValue;
            for (int axis = 0; axis < 2; axis++)
            {
                if (math.abs(d[axis]) <= Epsilon)
                {
                    if (math.abs(p[axis]) >= half[axis]) return false;
                    continue;
                }
                float a = (-half[axis] - p[axis]) / d[axis];
                float b = (half[axis] - p[axis]) / d[axis];
                enter = math.max(enter, math.min(a, b));
                exit = math.min(exit, math.max(a, b));
                if (exit <= enter) return false;
            }
            if (exit <= Epsilon) return false;
            enter = math.max(0f, enter);
            return true;
        }

        public static bool HitsPlayer(float2 start, float2 end, float hitRadius,
            float2 playerPosition, float playerRadius)
        {
            float2 delta = end - start;
            float sq = math.lengthsq(delta);
            float t = sq > Epsilon * Epsilon ? math.saturate(math.dot(playerPosition - start, delta) / sq) : 0f;
            float radius = math.max(0f, hitRadius) + math.max(0f, playerRadius);
            return math.distancesq(playerPosition, start + delta * t) <= radius * radius;
        }
    }
}
