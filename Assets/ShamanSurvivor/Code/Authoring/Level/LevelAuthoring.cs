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
            if (_config == null)
                return;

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
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new LevelDefinition { MainPhaseDuration = Mathf.Max(0.01f, config.MainPhaseDuration) });
                float2 center = new float2(config.ArenaCenter.x, config.ArenaCenter.y);
                float2 half = math.max(new float2(0.01f), new float2(config.ArenaSize.x, config.ArenaSize.y)) * 0.5f;
                AddComponent(entity, new ArenaBounds { Min = center - half, Max = center + half });
                AddComponent(entity, new RunState { Phase = RunPhase.Preparing });
                AddComponent(entity, new RunTime());
                AddComponent(entity, new RunRequest());
                var events = AddBuffer<RunTimedEvent>(entity);
                if (config.Events == null) return;
                for (int i = 0; i < config.Events.Length; i++)
                {
                    var item = config.Events[i];
                    events.Add(new RunTimedEvent { Id = i, Time = Mathf.Max(0, item.Time), Type = item.Type });
                }
                // Stable chronological order, retaining original IDs.
                for (int i = 1; i < events.Length; i++)
                {
                    var item = events[i];
                    int j = i - 1;
                    while (j >= 0 && events[j].Time > item.Time) { events[j + 1] = events[j]; j--; }
                    events[j + 1] = item;
                }
            }
        }
    }
}
