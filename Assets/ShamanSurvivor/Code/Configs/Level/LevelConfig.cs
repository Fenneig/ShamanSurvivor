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
        [Header("Arena")]
        public Vector2 ArenaCenter = Vector2.zero;
        public Vector2 ArenaSize = new Vector2(200f, 200f);

        [Header("Run")]
        [Min(0.01f)] public float MainPhaseDuration = 900f;
        public TimedEvent[] Events = {
            new TimedEvent { Time = 300f, Type = RunEventType.EliteSpawn },
            new TimedEvent { Time = 600f, Type = RunEventType.EliteSpawn },
            new TimedEvent { Time = 900f, Type = RunEventType.BossSpawn }
        };
    }
}
