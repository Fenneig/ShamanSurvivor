using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct LavaPool : IComponentData
    {
        public Entity Source;
        public float2 Position;
        public float Radius;
        public float RemainingDuration;
        public float TickInterval;
        public float TickTimer;
        public float DamagePerTick;
        public DamageElement Element;
    }
}