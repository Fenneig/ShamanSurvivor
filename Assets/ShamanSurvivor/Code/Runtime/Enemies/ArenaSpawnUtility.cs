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

            GetExcludedView(camera, origin, radius + settings.CameraMargin, out float2 viewMin, out float2 viewMax);
            float minSq = settings.MinRadius * settings.MinRadius;
            float maxSq = settings.MaxRadius * settings.MaxRadius;

            for (int i = 0; i < settings.PositionAttempts; i++)
            {
                float2 candidate = random.NextFloat2(min, max);
                float distanceSq = math.distancesq(candidate, origin);
                if (distanceSq < minSq || distanceSq > maxSq) continue;
                if (!IsAllowed(bounds, candidate, radius, viewMin, viewMax, walls)) continue;
                position = candidate;
                return true;
            }
            return false;
        }

        // Relocation uses its own exact distance instead of the normal spawn annulus.
        public static bool TryGetPositionAtDistance(in ArenaBounds bounds, in CameraBounds camera,
            in EnemySpawnSettings settings, float2 origin, float radius, float distance,
            NativeArray<StoneWall> walls, ref Random random, out float2 position)
        {
            position = default;
            if (!camera.Valid || distance <= 0f) return false;
            radius = math.max(0f, radius);
            GetExcludedView(camera, origin, radius + settings.CameraMargin, out float2 viewMin, out float2 viewMax);

            for (int i = 0; i < settings.PositionAttempts; i++)
            {
                float angle = random.NextFloat(0f, 2f * math.PI);
                float2 direction = new float2(math.cos(angle), math.sin(angle));
                float2 candidate = origin + direction * distance;
                if (!IsAllowed(bounds, candidate, radius, viewMin, viewMax, walls)) continue;
                position = candidate;
                return true;
            }
            return false;
        }

        public static bool IsOutsideCamera(in CameraBounds camera, float2 origin, float2 position,
            float radius, float margin)
        {
            if (!camera.Valid) return false;
            GetExcludedView(camera, origin, math.max(0f, radius) + margin, out float2 min, out float2 max);
            return IsOutsideView(position, min, max);
        }

        private static void GetExcludedView(in CameraBounds camera, float2 origin, float padding,
            out float2 min, out float2 max)
        {
            min = camera.Min;
            max = camera.Max;
            if (camera.FollowsPlayer)
            {
                min = math.min(min, origin + camera.FollowMinOffset);
                max = math.max(max, origin + camera.FollowMaxOffset);
            }
            min -= padding;
            max += padding;
        }

        private static bool IsOutsideView(float2 position, float2 min, float2 max)
        {
            return math.any(position < min) || math.any(position > max);
        }

        private static bool IsAllowed(in ArenaBounds bounds, float2 position, float radius,
            float2 viewMin, float2 viewMax, NativeArray<StoneWall> walls)
        {
            return IsOutsideView(position, viewMin, viewMax) &&
                   ArenaBoundsUtility.Contains(bounds, position, radius) &&
                   !OverlapsWall(position, radius, walls);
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
