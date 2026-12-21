using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;
namespace ShamanSurvivor.Authoring
{
    public sealed class WaterWaveEvolutionBakeStrategy : AbilityBakeStrategy<WaterWaveConfig>
    {
        protected override void Bake(WaterWaveConfig config, IBaker baker, Entity catalog)
        {
            var s = config.Evolutions ?? new WaterWaveEvolutionSettings();
            baker.AddComponent(catalog, new WaterWaveEvolutionDefinition
            {
                ReturnDamageMultiplier = Mathf.Max(0f, s.ReturnDamageMultiplier),
                ReturnSpeedMultiplier = Mathf.Max(0.01f, s.ReturnSpeedMultiplier),
                WhirlpoolRadius = Mathf.Max(0f, s.WhirlpoolRadius),
                WhirlpoolDuration = Mathf.Max(0f, s.WhirlpoolDuration),
                WhirlpoolPullSpeed = Mathf.Max(0f, s.WhirlpoolPullSpeed),
                WhirlpoolDamageMultiplier = Mathf.Max(0f, s.WhirlpoolDamageMultiplier),
                WhirlpoolDamageInterval = Mathf.Max(0.01f, s.WhirlpoolDamageInterval),
                SplitOpeningAngle = Mathf.Clamp(s.SplitOpeningAngle, 1f, 179f),
                SplitInitialWidthMultiplier = Mathf.Max(0f, s.SplitInitialWidthMultiplier),
                SplitMaxWidthMultiplier = Mathf.Max(s.SplitInitialWidthMultiplier, s.SplitMaxWidthMultiplier),
                SplitFullExpansionDistanceFraction = Mathf.Clamp(s.SplitFullExpansionDistanceFraction, 0.01f, 1f),
                SplitDamageMultiplier = Mathf.Max(0f, s.SplitDamageMultiplier),
                SplitKnockbackDistanceMultiplier = Mathf.Max(0f, s.SplitKnockbackDistanceMultiplier),
                SplitKnockbackSpeedMultiplier = Mathf.Max(0f, s.SplitKnockbackSpeedMultiplier),
                SplitSlowAmount = Mathf.Clamp01(s.SplitSlowAmount),
                SplitSlowDuration = Mathf.Max(0f, s.SplitSlowDuration),
            });
        }
    }
}
