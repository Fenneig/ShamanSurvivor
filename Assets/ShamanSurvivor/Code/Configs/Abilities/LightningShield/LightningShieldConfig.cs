using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(fileName = "Lightning Shield Config", menuName = "Shaman Survivor/Abilities/Lightning Shield")]
    public sealed class LightningShieldConfig : AbilityConfig
    {
        [Header("Orbit")]
        [Min(0.01f)] public float OrbitRadius = 2f;
        [Min(1)] public int BaseOrbCount = 1;
        [Header("Orb Collision")]
        [Min(0.01f)] public float OrbHitRadius = 0.4f;

        [Header("Electric Barrier")]
        [Min(1)] public int BarrierOrbMultiplier = 2;

        [Header("Orbital Discharge")]
        [Min(0.01f)] public float DischargeInterval = 3f;
        [Min(0f)] public float DischargeDamageMultiplier = 0.5f;
        [Min(0.01f)] public float DischargeRange = 4f;

        [Header("Shield Overload")]
        [Min(1)] public int OverloadHits = 5;
        [Min(0f)] public float OverloadDamageMultiplier = 1.5f;
        [Min(0.01f)] public float OverloadRadius = 1.5f;
    }
}