using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class WanderingRiftUtility
    {
        public static void Move(ref EarthquakeZone zone, float dt,
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            NativeList<EnemySpatialEntry> candidates, NativeList<EnemySpatialEntry> nearby,
            in ComponentLookup<Dead> dead)
        {
            zone.RiftTimer -= dt;
            if (zone.RiftTimer <= 0f)
            {
                zone.RiftTimer = math.max(0.05f, zone.Rift.RetargetInterval);
                zone.RiftTarget = FindTarget(zone, grid, candidates, nearby, dead);
            }
            float2 delta = zone.RiftTarget - zone.Position;
            zone.Position += math.normalizesafe(delta) * math.min(math.length(delta), math.max(0f, zone.Rift.Speed) * dt);
        }

        private static float2 FindTarget(in EarthquakeZone zone,
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            NativeList<EnemySpatialEntry> candidates, NativeList<EnemySpatialEntry> nearby,
            in ComponentLookup<Dead> dead)
        {
            float range = math.max(0.1f, zone.Rift.SearchRadius);
            SpatialQuery.CollectInRadius(grid, zone.Position, range, candidates);
            int bestCount = 0;
            float bestDistance = float.MaxValue;
            float2 best = zone.Position;
            // Bound density queries in large crowds; inspect evenly spaced candidates.
            int samples = math.min(32, candidates.Length);
            for (int i = 0; i < samples; i++)
            {
                var candidate = candidates[i * candidates.Length / samples];
                if (!Alive(candidate.Entity, dead)) continue;
                SpatialQuery.CollectInRadius(grid, candidate.Position, zone.Radius, nearby);
                int count = 0;
                float2 sum = float2.zero;
                foreach (var entry in nearby)
                {
                    if (!Alive(entry.Entity, dead) || math.distancesq(entry.Position, zone.Position) > range * range) continue;
                    count++;
                    sum += entry.Position;
                }
                if (count == 0) continue;
                float2 center = sum / count;
                float distance = math.distancesq(center, zone.Position);
                if (count < bestCount || (count == bestCount && distance >= bestDistance)) continue;
                bestCount = count;
                bestDistance = distance;
                best = center;
            }
            return best;
        }

        private static bool Alive(Entity entity, in ComponentLookup<Dead> dead)
            => dead.HasComponent(entity) && !dead.IsComponentEnabled(entity);
    }
}
