using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public sealed class WanderingRiftConfig
    {
        [Min(0f)] public float Speed = 2f;
        [Min(0.1f)] public float SearchRadius = 8f;
        [Min(0.05f)] public float RetargetInterval = 0.25f;
        [Min(0f)] public float DamageMultiplier = 1f;
        [Min(0.1f)] public float SizeMultiplier = 1f;
    }

    [Serializable]
    public sealed class StalagmiteFieldConfig
    {
        [Range(1, 32)] public int Count = 6;
        [Min(0.1f)] public float SizeMultiplier = 1.5f;
        [Range(0f, 1f)] public float SpawnRadiusFraction = 1f;
        public bool ScaleCountWithSize = true;
        [Range(1, 32)] public int MaxCount = 24;
        [Min(0f)] public float MinSpacing = 0.6f;
        [Range(1, 4096)] public int MaxSpawnAttempts = 512;
        public bool RandomRotation = true;
        [Range(0.85f, 1.15f)] public float MinVisualScale = 0.85f;
        [Range(0.85f, 1.15f)] public float MaxVisualScale = 1.15f;
        [Min(0.01f)] public float ObstacleRadius = 0.35f;
        [Min(0.01f)] public float ImpactRadius = 0.75f;
        [Min(0f)] public float DamageMultiplier = 1f;
        [Min(0f)] public float KnockbackDistance = 1f;
        [Min(0f)] public float KnockbackSpeed = 5f;
    }
}
