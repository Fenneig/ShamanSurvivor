using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct ControlDiminishingReturns : IComponentData
    {
        public bool Enabled;
        public float InstantGain;
        public float ContinuousGainPerSecond;
        public float RecoveryDelay;
        public float ImmunityDuration;
        public float RecoveryDuration;
        public float Value;
        public float DelayRemaining;
        public float ImmunityRemaining;
        public bool Recovering;
        public bool AppliedThisFrame;
    }

    public enum HardControlKind : byte { Displacement, Pull, Petrification }

    [InternalBufferCapacity(2)]
    public struct HardControlRequest : IBufferElementData
    {
        public HardControlKind Kind;
        public float2 Direction;
        public float Distance;
        public float Speed;
        public float Duration;
    }
}
