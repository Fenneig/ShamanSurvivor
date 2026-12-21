using Unity.Entities;
using Unity.Mathematics;
using ShamanSurvivor.Shared;
namespace ShamanSurvivor.Runtime
{
    public struct WaterWaveEvolutionState : IComponentData
    {
        public WaterWaveEvolutionDefinition Settings;
        public bool Returning;
        public float Elapsed;
        public bool SplitInitialized;
        public float2 SplitOrigin;
        public float SplitHalfWidth;
    }
    public struct WaterWhirlpool : IComponentData
    {
        public float Radius;
        public float Remaining;
        public float PullSpeed;
        public Entity Source;
        public DamageElement Element;
        public float Damage;
        public float DamageInterval;
        public float TickElapsed;
    }
}
