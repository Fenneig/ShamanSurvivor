using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    [InternalBufferCapacity(0)]
    public struct DamageNumberVisualEvent : IBufferElementData
    {
        public float3 Position;
        public float Amount;
        public DamageElement Element;
    }
}