using System;
using UnityEngine;
namespace ShamanSurvivor.Configs
{
    [Serializable]
    public sealed class WaterWaveEvolutionSettings
    {
        [Min(0f)] public float ReturnDamageMultiplier = 1f;
        [Min(0f)] public float ReturnSpeedMultiplier = 1f;
        [Min(0f)] public float WhirlpoolRadius = 2.5f;
        [Min(0f)] public float WhirlpoolDuration = 3f;
        [Min(0f)] public float WhirlpoolPullSpeed = 3f;
        [Min(0f)] public float WhirlpoolDamageMultiplier = 0.25f;
        [Min(0f)] public float WhirlpoolDamageInterval = 0.5f;
        [Range(1f, 179f)] public float SplitOpeningAngle = 140f;
        [Min(0f)] public float SplitInitialWidthMultiplier = 0.5f;
        [Min(0f)] public float SplitMaxWidthMultiplier = 3f;
        [Range(0.01f, 1f)] public float SplitFullExpansionDistanceFraction = 0.7f;
        [Min(0f)] public float SplitDamageMultiplier = 1f;
        [Min(0f)] public float SplitKnockbackDistanceMultiplier = 3f;
        [Min(0f)] public float SplitKnockbackSpeedMultiplier = 1.5f;
        [Range(0f, 1f)] public float SplitSlowAmount = 0.4f;
        [Min(0f)] public float SplitSlowDuration = 1f;
    }
}
