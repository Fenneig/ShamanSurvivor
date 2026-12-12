using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(fileName = "Tidal Aura Config", menuName = "Shaman Survivor/Abilities/Tidal Aura")]
    public sealed class TidalAuraConfig : AbilityConfig
    {
        [Header("Ocean Storm")]
        [Min(1f)] public float OuterRadiusMultiplier = 2f;
        [Range(0f, 1f)] public float OuterDamageMultiplier = 0.5f;

        [Header("Tidal Wave")]
        [Min(1)] public int TicksPerWave = 10;
        [Min(1f)] public float WaveRadiusMultiplier = 2f;
        [Min(0f)] public float WaveDamageMultiplier = 1f;
        [Min(0.01f)] public float WaveSpeed = 8f;
        [Min(0f)] public float KnockbackDistance = 1.5f;
        [Min(0.01f)] public float KnockbackSpeed = 6f;

        [Header("Deep Pressure")]
        [Min(0f)] public float DamageBonusPerTick = 0.2f;
        [Min(0f)] public float MaxPressureBonus = 2f;
    }
}