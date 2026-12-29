using System;
using ShamanSurvivor.Shared;
using UnityEngine;

namespace ShamanSurvivor.Configs
{
    [CreateAssetMenu(menuName = "Shaman Survivor/Level Config")]
    public sealed class LevelConfig : ScriptableObject
    {
        [Serializable]
        public struct TimedEvent
        {
            [Min(0)] public float Time;
            public RunEventType Type;
        }
        [Min(0.01f)] public float MainPhaseDuration = 900f;
        public TimedEvent[] Events = {
            new TimedEvent { Time = 300f, Type = RunEventType.EliteSpawn },
            new TimedEvent { Time = 600f, Type = RunEventType.EliteSpawn },
            new TimedEvent { Time = 900f, Type = RunEventType.BossSpawn }
        };
    }
}
