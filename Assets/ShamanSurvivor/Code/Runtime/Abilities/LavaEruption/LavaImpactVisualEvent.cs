using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public enum LavaImpactVisualKind : byte
    {
        Base = 0,
        RepeatCharge = 1,
        RepeatBlast = 2,
        Hellfire = 3
    }

    [InternalBufferCapacity(8)]
    public struct LavaImpactVisualEvent : IBufferElementData
    {
        public float2 Position;
        public float Radius;
        public LavaImpactVisualKind Kind;
        public float Duration;
        public uint Id;
    }
}
