using System;
using UnityEngine;
namespace ShamanSurvivor.Configs
{
    [Serializable] public sealed class PetrificationSettings
    {
        [Min(0f)] public float Duration = 1.5f;
        [Min(0f)] public float DamageMultiplier = 1f;
    }
    [Serializable] public sealed class TectonicStrikeSettings
    {
        [Range(0f,180f)] public float SplitAngle = 90f;
        [Min(0.01f)] public float SizeMultiplier = 0.5f;
        [Min(0.01f)] public float DistanceMultiplier = 0.5f;
        [Min(0f)] public float DamageMultiplier = 1f;
        [Min(0.01f)] public float SpeedMultiplier = 1f;
    }
}
