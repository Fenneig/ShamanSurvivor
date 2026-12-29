using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [Serializable]
    public struct LevelPhaseEnemyConfig
    {
        public GameObject EnemyPrefab;
        [Min(0f)] public float SpawnWeight;
    }

    [Serializable]
    public sealed class LevelPhaseConfig
    {
        [Tooltip("Seconds. Ignored for the last phase, which lasts until the run ends.")]
        [Min(0.01f)] public float Duration = 300f;
        public LevelPhaseEnemyConfig[] EnemyPool = Array.Empty<LevelPhaseEnemyConfig>();
        [Min(0.01f)] public float SpawnInterval = 1f;
        [Min(0)] public int SpawnCount = 3;
        [Min(0)] public int EnemyLimit = 100;
        [Min(0)] public int AttackBudget = 5;
        [Min(0f)] public float ExperienceMultiplier = 1f;
    }
}
