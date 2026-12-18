using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public sealed class LightningEvolutionSettings
    {
        [Header("Piercing Lightning")]
        [Min(0f)] public float PiercingDamageMultiplier = 1f;
        [Min(0.01f)] public float PiercingSpeedMultiplier = 1.5f;
        [Min(0.01f)] public float PiercingLifetimeMultiplier = 1.5f;
        [Tooltip("Optional copy of the regular Lightning projectile prefab with a different visual.")]
        public GameObject PiercingProjectilePrefab;

        [Header("Overload")]
        [Min(0f)] public float OverloadDamageMultiplier = 0.75f;
        [Min(0.01f)] public float OverloadRadius = 1.5f;
    }
}
