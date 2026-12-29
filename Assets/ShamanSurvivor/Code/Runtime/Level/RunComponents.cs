using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public enum RunPhase : byte
    {
        Preparing,
        MainPhase,
        FinalPhase,
        Victory,
        Defeat,
        Exited
    }

    public struct LevelDefinition : IComponentData { }

    public struct RunState : IComponentData
    {
        public RunPhase Phase;
        public bool Paused;
    }

    public struct RunTime : IComponentData
    {
        public double Elapsed;
    }

    public enum RunCommand : byte
    {
        None,
        Pause,
        Resume,
        Exit,
        Victory
    }

    public struct RunRequest : IComponentData
    {
        public RunCommand Command;
    }

    public struct RunTimedEvent : IBufferElementData
    {
        public int Id;
        public float Time;
        public Entity Prefab;
        public int Count;
        public int RemainingCount;
        public bool Swarm;
        public bool Fired;
        public double NextAttemptTime;
    }
}
