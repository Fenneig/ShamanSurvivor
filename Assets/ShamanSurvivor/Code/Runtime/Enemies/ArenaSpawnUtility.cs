using Unity.Collections;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class ArenaSpawnUtility
    {
        public static bool TryGetPosition(in ArenaBounds bounds, in CameraBounds camera,
            in EnemySpawnSettings settings, float2 origin, float radius, NativeArray<StoneWall> walls,
            ref Random random, out float2 position)
        {
            position = default;
            if (!camera.Valid) return false;
            radius = math.max(0f, radius);
            float2 min = math.max(bounds.Min + radius, origin - settings.MaxRadius);
            float2 max = math.min(bounds.Max - radius, origin + settings.MaxRadius);
            if (math.any(min >= max)) return false;

            float padding = radius + settings.CameraMargin;
            float2 viewMin = camera.Min;
            float2 viewMax = camera.Max;
            if (camera.FollowsPlayer)
            {
                viewMin = math.min(viewMin, origin + camera.FollowMinOffset);
                viewMax = math.max(viewMax, origin + camera.FollowMaxOffset);
            }
            viewMin -= padding;
            viewMax += padding;
            float minSq = settings.MinRadius * settings.MinRadius;
            float maxSq = settings.MaxRadius * settings.MaxRadius;

            for (int i = 0; i < settings.PositionAttempts; i++)
            {
                float2 candidate = random.NextFloat2(min, max);
                float distanceSq = math.distancesq(candidate, origin);
                if (distanceSq < minSq || distanceSq > maxSq) continue;
                if (math.all(candidate >= viewMin) && math.all(candidate <= viewMax)) continue;
                if (!ArenaBoundsUtility.Contains(bounds, candidate, radius)) continue;
                if (OverlapsWall(candidate, radius, walls)) continue;
                position = candidate;
                return true;
            }
            return false;
        }

        private static bool OverlapsWall(float2 position, float radius, NativeArray<StoneWall> walls)
        {
            for (int i = 0; i < walls.Length; i++)
            {
                StoneWall wall = walls[i];
                if (wall.RemainingDuration <= 0f) continue;
                float2 offset = position - wall.Position;
                float2 normal = math.normalizesafe(wall.Normal, new float2(1f, 0f));
                float2 tangent = new float2(-normal.y, normal.x);
                float2 local = new float2(math.dot(offset, normal), math.dot(offset, tangent));
                float2 half = new float2(wall.HalfThickness, wall.HalfWidth) + radius;
                if (math.all(math.abs(local) <= half)) return true;
            }
            return false;
        }
    }
}
