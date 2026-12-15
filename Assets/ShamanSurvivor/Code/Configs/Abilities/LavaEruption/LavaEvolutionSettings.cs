using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public sealed class LavaEvolutionSettings
    {
        [Header("Repeat Eruption")]
        [Min(0.01f)] public float RepeatDelay = 0.6f;
        [Min(0f)] public float RepeatDamageMultiplier = 1.5f;
        [Min(0.01f)] public float RepeatRadiusMultiplier = 1.5f;

        [Header("Hellfire")]
        [Min(0f)] public float HellfireDamageMultiplier = 0.75f;
        [Min(0.01f)] public float HellfireRadiusMultiplier = 0.75f;
    }
}
