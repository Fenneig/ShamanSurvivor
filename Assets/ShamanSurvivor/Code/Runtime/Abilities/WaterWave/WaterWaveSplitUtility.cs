using Unity.Collections;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class WaterWaveSplitUtility
    {
        public static float Slope(float openingAngle)
            => 1f / math.tan(math.radians(math.clamp(openingAngle, 1f, 179f) * 0.5f));

        public static float HalfWidth(float baseWidth, float travelled, float maxDistance,
            float size, in WaterWaveEvolutionDefinition settings)
        {
            float expansionDistance = math.max(0.0001f,
                maxDistance * math.clamp(settings.SplitFullExpansionDistanceFraction, 0.01f, 1f));
            float progress = math.saturate(travelled / expansionDistance);
            float desired = math.max(0f, baseWidth * size * math.lerp(
                settings.SplitInitialWidthMultiplier, settings.SplitMaxWidthMultiplier, progress));
            // Preserve the opening angle without letting the endpoints trail behind the origin.
            return math.min(desired, math.max(0f, travelled) / Slope(settings.SplitOpeningAngle));
        }

        public static void Collect(NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            float2 start, float2 end, float2 direction, float oldWidth, float newWidth,
            float thickness, float openingAngle, float2 origin, NativeList<EnemySpatialEntry> targets)
        {
            float2 side = new float2(-direction.y, direction.x);
            float2 center = (start + end) * 0.5f;
            float slope = Slope(openingAngle);
            float radius = math.distance(start, end) * 0.5f + math.max(oldWidth, newWidth) * math.sqrt(1f + slope * slope) + thickness;
            SpatialQuery.CollectInRadius(grid, center, radius + 2f, targets);
            for (int i = targets.Length - 1; i >= 0; i--)
            {
                var target = targets[i];
                // Reject targets whose centers are behind the fixed launch plane.
                if (math.dot(target.Position - origin, direction) < 0f)
                {
                    targets.RemoveAtSwapBack(i);
                    continue;
                }
                float r = thickness + target.Radius;
                bool hit = false;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float2 a = start + (side * sign - direction * slope) * oldWidth;
                    float2 b = end + (side * sign - direction * slope) * newWidth;
                    hit |= TriangleHit(target.Position, start, a, b, r) ||
                           TriangleHit(target.Position, start, b, end, r);
                }

                if (!hit) targets.RemoveAtSwapBack(i);
            }
        }

        private static bool TriangleHit(float2 p, float2 a, float2 b, float2 c, float r)
        {
            float x = Cross(b - a, p - a), y = Cross(c - b, p - b), z = Cross(a - c, p - c);
            if (math.abs(Cross(b - a, c - a)) > 0.000001f &&
                ((x >= 0 && y >= 0 && z >= 0) || (x <= 0 && y <= 0 && z <= 0))) return true;
            return DistanceSq(p, a, b) <= r * r || DistanceSq(p, b, c) <= r * r || DistanceSq(p, c, a) <= r * r;
        }

        private static float Cross(float2 a, float2 b) => a.x * b.y - a.y * b.x;

        private static float DistanceSq(float2 p, float2 a, float2 b)
        {
            float2 d = b - a;
            return math.distancesq(p,
                a + d * math.saturate(math.dot(p - a, d) / math.max(0.000001f, math.lengthsq(d))));
        }
    }
}