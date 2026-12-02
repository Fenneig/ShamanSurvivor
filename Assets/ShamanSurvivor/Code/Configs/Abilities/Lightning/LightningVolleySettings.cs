using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public class LightningVolleySettings
    {
        [Min(1)] public int ProjectilesPerVolley = 3;
        [Tooltip("Total time from the first to the last bolt as a fraction of current Lightning cooldown.")]
        [Min(0.01f)] public float VolleyDurationAsCooldownFraction = 0.20f;
        [Min(0f)] public float DamagePerShotFraction = 0.55f;
    }
}