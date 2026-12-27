using Unity.Collections;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    internal static class WaterWaveTargetUtility
    {
        public static void Collect(NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            NativeList<EnemySpatialEntry> targets, ref WaterWaveEvolutionState phase,
            in ProjectileFlight flight, in Projectile projectile, in WaterWave wave,
            in ProjectileModifierSnapshot modifiers, in WaterWaveEvolutionDefinition settings,
            float2 start, float2 end, bool split)
        {
            targets.Clear();
            if (split)
            {
                if (!phase.SplitInitialized)
                {
                    phase.SplitOrigin = start;
                    phase.SplitInitialized = true;
                }
                float oldDistance = flight.Travelled;
                float newDistance = oldDistance + math.distance(start, end);
                float oldWidth = WaterWaveSplitUtility.HalfWidth(wave.HalfWidth, oldDistance, flight.MaxTravelDistance, modifiers.SizeMultiplier, settings);
                phase.SplitHalfWidth = WaterWaveSplitUtility.HalfWidth(wave.HalfWidth, newDistance, flight.MaxTravelDistance, modifiers.SizeMultiplier, settings);
                WaterWaveSplitUtility.Collect(grid, start, end, projectile.Direction, oldWidth, phase.SplitHalfWidth, wave.HalfDepth * modifiers.SizeMultiplier, settings.SplitOpeningAngle, phase.SplitOrigin, targets);
            }
            else
                SpatialQuery.CollectSweptEllipseHits(grid, start, end, projectile.Direction, wave.HalfWidth * modifiers.SizeMultiplier, wave.HalfDepth * modifiers.SizeMultiplier, targets);
        }
    }
}
