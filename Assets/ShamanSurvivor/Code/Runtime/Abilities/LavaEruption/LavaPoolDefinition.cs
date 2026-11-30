using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct LavaPoolDefinition : IComponentData
    {
        public float Radius;
        public float Duration;
        public float TickInterval;
        public float DamagePerTick;
    }
}