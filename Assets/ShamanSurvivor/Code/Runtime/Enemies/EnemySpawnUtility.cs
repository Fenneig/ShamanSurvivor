using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Runtime
{
    public struct EnemySpawnData
    {
        public Entity Prefab;
        public LocalTransform Transform;
        public float Radius;
        public bool HasReward;
        public ExperienceReward Reward;
    }

    public static class EnemySpawnUtility
    {
        public static bool TryPrepare(EntityManager manager, Entity prefab, float experienceMultiplier, out EnemySpawnData data)
        {
            data = default;
            if (prefab == Entity.Null || !manager.Exists(prefab) ||
                !manager.HasComponent<EnemyTag>(prefab) || !manager.HasComponent<HitRadius>(prefab) ||
                !manager.HasComponent<LocalTransform>(prefab) || !manager.HasComponent<LocalToWorld>(prefab))
                return false;

            data.Prefab = prefab;
            data.Transform = manager.GetComponentData<LocalTransform>(prefab);
            data.Radius = math.max(0f, manager.GetComponentData<HitRadius>(prefab).Value);
            data.HasReward = manager.HasComponent<ExperienceReward>(prefab);
            if (data.HasReward)
            {
                var reward = manager.GetComponentData<ExperienceReward>(prefab);
                double scaled = (double)math.max(0, reward.Value) * math.max(0f, experienceMultiplier);
                reward.Value = (int)math.min((double)int.MaxValue, math.floor(scaled + 0.5d));
                data.Reward = reward;
            }
            return true;
        }

        public static void Spawn(EntityCommandBuffer ecb, in EnemySpawnData data, float2 position)
        {
            Entity enemy = ecb.Instantiate(data.Prefab);
            LocalTransform transform = data.Transform;
            transform.Position = new float3(position.x, position.y, 0f);
            enemy.Set(ecb, transform);
            if (data.HasReward) ecb.SetComponent(enemy, data.Reward);
        }
    }
}
