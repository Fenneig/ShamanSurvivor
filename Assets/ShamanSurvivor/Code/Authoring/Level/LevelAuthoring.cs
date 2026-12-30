using System.Collections.Generic;
using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace ShamanSurvivor.Authoring
{
    public sealed class LevelAuthoring : MonoBehaviour
    {
        [SerializeField] private LevelConfig _config;

        private void OnDrawGizmosSelected()
        {
            if (_config == null) return;
            Vector2 center = _config.ArenaCenter;
            Vector2 size = _config.ArenaSize;
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(new Vector3(center.x, center.y, 0f),
                new Vector3(Mathf.Max(0.01f, size.x), Mathf.Max(0.01f, size.y), 0f));
        }

        private class Baker : Baker<LevelAuthoring>
        {
            public override void Bake(LevelAuthoring authoring)
            {
                var config = authoring._config;
                if (config == null) { Debug.LogError("LevelConfig is required", authoring); return; }
                DependsOn(config);
                if (config.Phases == null || config.Phases.Length == 0)
                {
                    Debug.LogError("LevelConfig requires at least one phase", authoring);
                    return;
                }

                var phases = new List<LevelPhase>();
                var pool = new List<LevelPhaseEnemy>();
                var events = new List<RunTimedEvent>();
                double end = 0d;
                for (int i = 0; i < config.Phases.Length; i++)
                {
                    var phase = config.Phases[i];
                    if (phase == null)
                    {
                        Debug.LogError($"Level phase {i} is null", authoring);
                        return;
                    }
                    int start = pool.Count;
                    double weight = 0d;
                    if (phase.EnemyPool != null)
                    {
                        foreach (var enemy in phase.EnemyPool)
                        {
                            if (enemy.SpawnWeight <= 0f || !math.isfinite(enemy.SpawnWeight)) continue;
                            if (enemy.EnemyPrefab == null)
                            {
                                Debug.LogWarning($"Missing enemy prefab in level phase {i}", authoring);
                                continue;
                            }
                            pool.Add(new LevelPhaseEnemy { Prefab = GetEntity(enemy.EnemyPrefab, TransformUsageFlags.Dynamic), Weight = enemy.SpawnWeight });
                            weight += enemy.SpawnWeight;
                        }
                    }
                    if (pool.Count == start && phase.SpawnCount > 0 && phase.EnemyLimit > 0)
                        Debug.LogWarning($"Level phase {i} has no valid enemies", authoring);

                    end += math.max(0.01f, phase.Duration);
                    phases.Add(new LevelPhase
                    {
                        EndTime = i == config.Phases.Length - 1 ? double.PositiveInfinity : end,
                        PoolStart = start,
                        PoolCount = pool.Count - start,
                        TotalWeight = weight,
                        SpawnInterval = math.max(0.01f, phase.SpawnInterval),
                        SpawnCount = math.max(0, phase.SpawnCount),
                        EnemyLimit = math.max(0, phase.EnemyLimit),
                        AttackBudget = math.max(0, phase.AttackBudget),
                        ExperienceMultiplier = math.max(0f, phase.ExperienceMultiplier)
                    });
                }

                if (config.Events != null)
                {
                    for (int i = 0; i < config.Events.Length; i++)
                    {
                        var item = config.Events[i];
                        if (item.EnemyPrefab == null || item.Count <= 0)
                        {
                            Debug.LogWarning($"Level event {i} requires a prefab and positive Count; skipped", authoring);
                            continue;
                        }
                        events.Add(new RunTimedEvent
                        {
                            Id = i, Time = math.max(0f, item.Time),
                            Prefab = GetEntity(item.EnemyPrefab, TransformUsageFlags.Dynamic),
                            Count = item.Count, RemainingCount = item.Count, Swarm = item.Swarm
                        });
                    }
                }
                events.Sort((a, b) => { int time = a.Time.CompareTo(b.Time); return time != 0 ? time : a.Id.CompareTo(b.Id); });

                var entity = GetEntity(TransformUsageFlags.None);
                float2 center = new float2(config.ArenaCenter.x, config.ArenaCenter.y);
                float2 half = math.max(new float2(0.01f), new float2(config.ArenaSize.x, config.ArenaSize.y)) * 0.5f;
                float minRadius = math.max(0f, config.MinSpawnRadius);
                uint seed = math.max(1u, config.RandomSeed);
                AddComponent(entity, new LevelDefinition());
                AddComponent(entity, new ArenaBounds { Min = center - half, Max = center + half });
                AddComponent(entity, new RunState { Phase = RunPhase.Preparing });
                AddComponent(entity, new RunRandomSeed
                {
                    RandomizeEachRun = config.RandomizeEachRun,
                    ConfiguredSeed = seed
                });
                AddComponent(entity, new RunTime());
                AddComponent(entity, new RunRequest());
                AddComponent(entity, new CameraBounds());
                AddComponent(entity, new EnemySpawnSettings
                {
                    MinRadius = minRadius,
                    MaxRadius = math.max(minRadius, config.MaxSpawnRadius),
                    CameraMargin = math.max(0f, config.CameraMargin),
                    PositionAttempts = math.max(1, config.SpawnPositionAttempts),
                    EventRetryInterval = math.max(0.01f, config.EventRetryInterval)
                });
                AddComponent(entity, new LevelPhaseState { Index = -1, RandomState = seed });
                AddComponent(entity, new LevelEventSpawnState { RandomState = math.max(1u, math.hash(new uint2(seed, 0x9E3779B9u))) });
                var phaseBuffer = AddBuffer<LevelPhase>(entity);
                foreach (var phase in phases) phaseBuffer.Add(phase);
                var poolBuffer = AddBuffer<LevelPhaseEnemy>(entity);
                foreach (var enemy in pool) poolBuffer.Add(enemy);
                var eventBuffer = AddBuffer<RunTimedEvent>(entity);
                foreach (var item in events) eventBuffer.Add(item);
            }
        }
    }
}
