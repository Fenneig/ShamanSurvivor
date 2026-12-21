using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct WaterWaveEvolutionDefinition : IComponentData
    {
        public float ReturnDamageMultiplier;
        public float ReturnSpeedMultiplier;
        public float WhirlpoolRadius;
        public float WhirlpoolDuration;
        public float WhirlpoolPullSpeed;
        public float WhirlpoolDamageMultiplier;
        public float WhirlpoolDamageInterval;
        public float SplitOpeningAngle;
        public float SplitInitialWidthMultiplier;
        public float SplitMaxWidthMultiplier;
        public float SplitFullExpansionDistanceFraction;
        public float SplitDamageMultiplier;
        public float SplitKnockbackDistanceMultiplier;
        public float SplitKnockbackSpeedMultiplier;
        public float SplitSlowAmount;
        public float SplitSlowDuration;
        
        public static WaterWaveEvolutionDefinition Default => new WaterWaveEvolutionDefinition
        {
            ReturnDamageMultiplier = 1f,
            ReturnSpeedMultiplier = 1f,
            WhirlpoolRadius = 2.5f,
            WhirlpoolDuration = 3f,
            WhirlpoolPullSpeed = 3f,
            WhirlpoolDamageMultiplier = 0.25f,
            WhirlpoolDamageInterval = 0.5f,
            SplitOpeningAngle = 140f,
            SplitInitialWidthMultiplier = 0.5f,
            SplitMaxWidthMultiplier = 3f,
            SplitFullExpansionDistanceFraction = 0.7f,
            SplitDamageMultiplier = 1f,
            SplitKnockbackDistanceMultiplier = 3f,
            SplitKnockbackSpeedMultiplier = 1.5f,
            SplitSlowAmount = 0.4f,
            SplitSlowDuration = 1f,
        };
    }
}
