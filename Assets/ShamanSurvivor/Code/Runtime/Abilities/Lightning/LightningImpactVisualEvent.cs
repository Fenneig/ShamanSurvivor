using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public enum LightningImpactVisualKind : byte
    {
        PiercingHit,
        Overload
    }

    [InternalBufferCapacity(16)]
    public struct LightningImpactVisualEvent : IBufferElementData
    {
        public LightningImpactVisualKind Kind;
        public float2 Position;
        public float Radius;
    }
}
