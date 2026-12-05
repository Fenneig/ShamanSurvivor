using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public sealed class EpicenterConfig
    {
        [Min(1f)] public float CenterDamageMultiplier = 2f;
        [Min(1f)] public float CenterSlowMultiplier = 2f;
    }
}