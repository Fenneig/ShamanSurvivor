using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct TidalAuraVisualState : IComponentData
    {
        public Entity Owner;
        public EvolutionId Evolution;
        public float InnerRadius;
        public float OuterRadius;
        public float CooldownPhase;
        public int WaveTicks;
        public int TicksPerWave;
    }
}