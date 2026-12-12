using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    internal static class TidalAuraWaveUtility
    {
        public static void Advance(DynamicBuffer<TidalAuraWave> waves, DynamicBuffer<TidalAuraWaveHit> hits,
            float dt, NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            ref ComponentLookup<Health> health, ref BufferLookup<DamageEvent> damage,
            ref ComponentLookup<Dead> dead, ref ComponentLookup<ForcedDisplacement> displacement)
        {
            if (waves.Length == 0) return;
            using NativeList<EnemySpatialEntry> targets = new(Allocator.Temp);
            for (int i = 0; i < waves.Length;)
            {
                var wave = waves[i];
                float next = math.min(wave.MaxRadius, wave.Radius + wave.Speed * dt);
                targets.Clear();
                SpatialQuery.CollectInRadius(grid, wave.Center, next, targets);
                foreach (var entry in targets)
                {
                    float distance = math.distance(wave.Center, entry.Position);
                    if (distance + entry.Radius < wave.Radius || distance - entry.Radius > next ||
                        WasHit(hits, wave.Id, entry.Entity) || !dead.HasComponent(entry.Entity)) continue;
                    if (!DamageUtility.TryAddDamage(entry.Entity, ref health, ref damage, ref dead,
                        new DamageEvent { Source = wave.Source, Amount = wave.Damage, Element = wave.Element })) continue;
                    hits.Add(new TidalAuraWaveHit { WaveId = wave.Id, Target = entry.Entity });
                    if (!dead.IsComponentEnabled(entry.Entity) && displacement.HasComponent(entry.Entity) && wave.KnockbackDistance > 0f)
                        displacement[entry.Entity] = new ForcedDisplacement
                        {
                            Direction = math.normalizesafe(entry.Position - wave.Center, new float2(1, 0)),
                            RemainingDistance = wave.KnockbackDistance,
                            Speed = wave.KnockbackSpeed
                        };
                }
                wave.Radius = next;
                if (next < wave.MaxRadius) { waves[i++] = wave; continue; }
                waves.RemoveAtSwapBack(i);
                for (int j = hits.Length - 1; j >= 0; j--)
                    if (hits[j].WaveId == wave.Id) hits.RemoveAtSwapBack(j);
            }
        }

        private static bool WasHit(DynamicBuffer<TidalAuraWaveHit> hits, int id, Entity target)
        {
            foreach (var hit in hits)
                if (hit.WaveId == id && hit.Target == target) return true;
            return false;
        }
    }
}
