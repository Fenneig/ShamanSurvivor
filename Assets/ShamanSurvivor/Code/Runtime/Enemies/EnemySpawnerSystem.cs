using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using Random = Unity.Mathematics.Random;
namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameSpawnSystemGroup))]
    public partial struct EnemySpawnerSystem : ISystem
    {
        private EntityQuery _enemyQuery;
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<EnemySpawner>();
            _enemyQuery = state.GetEntityQuery(ComponentType.ReadOnly<EnemyTag>());
        }
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
            float3 playerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position;
            float deltaTime = SystemAPI.Time.DeltaTime;
            ArenaBounds bounds = SystemAPI.GetSingleton<ArenaBounds>();
            int aliveEnemies = _enemyQuery.CalculateEntityCount();
            var ecb = new EntityCommandBuffer(Allocator.Temp);
            foreach (var enemySpawner in SystemAPI.Query<RefRW<EnemySpawner>>())
            {
                ref EnemySpawner spawner = ref enemySpawner.ValueRW;
                if (spawner.SpawnRate <= 0f)
                    continue;
                if (aliveEnemies >= spawner.MaxAlive)
                    continue;
                spawner.SpawnAccumulator += spawner.SpawnRate * deltaTime;
                int spawnCount = (int)math.floor(spawner.SpawnAccumulator);
                if (spawnCount <= 0)
                    continue;
                int availableSlots = spawner.MaxAlive - aliveEnemies;
                spawnCount = math.min(spawnCount, availableSlots);
                spawner.SpawnAccumulator -= spawnCount;
                uint seed = math.max(1u, spawner.RandomState);
                var random = new Random(seed);
                LocalTransform spawnTransform = SystemAPI.GetComponent<LocalTransform>(spawner.Prefab);
                float radius = SystemAPI.GetComponent<HitRadius>(spawner.Prefab).Value;
                int spawned = 0;
                for (int i = 0; i < spawnCount; i++)
                {
                    if (!ArenaSpawnUtility.TryGetPosition(bounds, playerPosition.xy, radius,
                            spawner.MinSpawnRadius, spawner.MaxSpawnRadius, ref random, out float2 spawnPosition))
                        continue;

                    spawned++;
                    Entity enemy = ecb.Instantiate(spawner.Prefab);
                    spawnTransform.Position = new float3(spawnPosition.x, spawnPosition.y, 0f);
                    enemy.Set(ecb, spawnTransform);
                }
                spawner.RandomState = random.state;
                aliveEnemies += spawned;
            }
            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
