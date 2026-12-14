using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public enum LightningShieldVisualKind : byte
    {
        Discharge,
        Overload
    }

    [InternalBufferCapacity(8)]
    public struct LightningShieldVisualEvent : IBufferElementData
    {
        public LightningShieldVisualKind Kind;
        public float2 From;
        public float2 To;
        public float Radius;
    }
}