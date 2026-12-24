using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class EarthquakeFieldUtility
    {
        public static void SpawnObstacles(EntityCommandBuffer ecb, ref EarthquakeZone zone,
            ref Random random, NativeArray<StoneWall> existing)
        {
            float radius = math.max(0.01f, zone.Field.ObstacleRadius);
            
            float bound = radius * math.sqrt(2f);
            float spacing = math.max(0f, zone.Field.MinSpacing);
            float centerRadius = zone.Radius * math.saturate(zone.Field.SpawnRadiusFraction) - bound;
            if (centerRadius < 0f) return;
            int attempts = math.clamp(zone.Field.MaxSpawnAttempts, 1, 4096);
            int count = math.clamp(zone.Field.Count, 1, 32);
            float minScale = math.clamp(zone.Field.MinVisualScale, 0.85f, 1.15f);
            float maxScale = math.clamp(zone.Field.MaxVisualScale, minScale, 1.15f);
            zone.FieldPositions.Clear();
            while (zone.FieldPositions.Length < count && attempts > 0)
            {
                bool found = false;
                float2 best = default;
                float bestScore = -1f;
                
                for (int i = 0; i < 8 && attempts > 0; i++, attempts--)
                {
                    float angle = random.NextFloat(0f, 2f * math.PI);
                    float distance = math.sqrt(random.NextFloat()) * centerRadius;
                    float2 candidate = zone.Position + new float2(math.cos(angle), math.sin(angle)) * distance;
                    float score = Clearance(candidate, zone.FieldPositions, existing, bound, spacing);
                    if (score < 0f || (found && score <= bestScore)) continue;
                    best = candidate;
                    bestScore = score;
                    found = true;
                }
                if (!found) continue;
                zone.FieldPositions.Add(best);
                float rotation = zone.Field.RandomRotation ? random.NextFloat(0f, 2f * math.PI) : 0f;
                Entity obstacle = ecb.CreateEntity();
                ecb.AddComponent(obstacle, new StoneWall
                {
                    IsStalagmite = true, Position = best,
                    Normal = new float2(math.cos(rotation), math.sin(rotation)),
                    VisualScale = math.lerp(minScale, maxScale, random.NextFloat()),
                    HalfWidth = radius, HalfThickness = radius,
                    Duration = zone.RemainingDuration, RemainingDuration = zone.RemainingDuration
                });
            }
        }

        private static float Clearance(float2 candidate, in FixedList512Bytes<float2> positions,
            NativeArray<StoneWall> existing, float bound, float spacing)
        {
            float score = float.MaxValue;
            for (int i = 0; i < positions.Length; i++)
            {
                float gap = math.distance(candidate, positions[i]) - 2f * bound - spacing;
                if (gap < 0f) return -1f;
                score = math.min(score, gap);
            }
            for (int i = 0; i < existing.Length; i++)
            {
                StoneWall wall = existing[i];
                if (wall.RemainingDuration <= 0f) continue;
                float2 tangent = new float2(-wall.Normal.y, wall.Normal.x);
                float2 delta = candidate - wall.Position;
                float2 local = new float2(math.dot(delta, wall.Normal), math.dot(delta, tangent));
                float2 outside = math.max(math.abs(local) - new float2(wall.HalfThickness, wall.HalfWidth), 0f);
                float gap = math.length(outside) - bound - spacing;
                if (gap < 0f) return -1f;
                score = math.min(score, gap);
            }
            return score;
        }
        
        public static void Impact(in EarthquakeZone zone,
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            NativeList<EnemySpatialEntry> targets, ref ComponentLookup<Health> health,
            ref BufferLookup<DamageEvent> damage, ref ComponentLookup<Dead> dead,
            ref ComponentLookup<ForcedDisplacement> displacement)
        {
            for (int i = 0; i < zone.FieldPositions.Length; i++)
            {
                float2 center = zone.FieldPositions[i];
                SpatialQuery.CollectInRadius(grid, center, math.max(0.01f, zone.Field.ImpactRadius), targets);
                foreach (var entry in targets)
                {
                    if (!DamageUtility.TryAddDamage(entry.Entity, ref health, ref damage, ref dead,
                            new DamageEvent
                            {
                                Source = zone.Source, Element = zone.DamageElement,
                                Amount = zone.DamagePerTick * math.max(0f, zone.Field.DamageMultiplier)
                            }))
                        continue;
                    
                    if (!displacement.HasComponent(entry.Entity) || dead.IsComponentEnabled(entry.Entity))
                        continue;
                    
                    var effect = displacement[entry.Entity];
                    effect.Direction = math.normalizesafe(entry.Position - center,
                        math.normalizesafe(center - zone.Position, new float2(1, 0)));
                    effect.RemainingDistance = math.max(0f, zone.Field.KnockbackDistance);
                    effect.Speed = math.max(0f, zone.Field.KnockbackSpeed);
                    displacement[entry.Entity] = effect;
                }
            }
        }

    }
}
