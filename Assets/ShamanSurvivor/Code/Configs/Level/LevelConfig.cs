using System;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(menuName = "Shaman Survivor/Level Config")]
    public sealed class LevelConfig : ScriptableObject
    {
        [Serializable]
        public struct TimedEvent
        {
            [Min(0f)] public float Time;
            public GameObject EnemyPrefab;
            [Min(1)] public int Count;
            public bool Swarm;
        }

        [Header("Arena")]
        public Vector2 ArenaCenter = Vector2.zero;
        public Vector2 ArenaSize = new Vector2(200f, 200f);

        [Header("Spawn position")]
        [Min(0f)] public float MinSpawnRadius = 7f;
        [Min(0f)] public float MaxSpawnRadius = 18f;
        [Min(0f)] public float CameraMargin = 0.5f;
        [Min(1)] public int SpawnPositionAttempts = 32;
        public bool RandomizeEachRun = true;
        [Min(1)] public uint RandomSeed = 1;
        [Min(0.01f)] public float EventRetryInterval = 0.25f;

        [Header("Phases (last phase is unlimited)")]
        public LevelPhaseConfig[] Phases = {
            new LevelPhaseConfig(),
            new LevelPhaseConfig(),
            new LevelPhaseConfig(),
            new LevelPhaseConfig { SpawnInterval = 3f, SpawnCount = 2, EnemyLimit = 50, AttackBudget = 3, ExperienceMultiplier = 0.1f }
        };

        [Header("Events")]
        public TimedEvent[] Events = Array.Empty<TimedEvent>();
    }
}
