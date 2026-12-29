using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Authoring
{
    public sealed class LevelAuthoring : MonoBehaviour
    {
        [SerializeField] private LevelConfig _config;
        private class Baker : Baker<LevelAuthoring>
        {
            public override void Bake(LevelAuthoring authoring)
            {
                var config = authoring._config;
                if (config == null) { Debug.LogError("LevelConfig is required", authoring); return; }
                DependsOn(config);
                var entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new LevelDefinition { MainPhaseDuration = Mathf.Max(0.01f, config.MainPhaseDuration) });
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
