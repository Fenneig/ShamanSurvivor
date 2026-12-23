using Unity.Entities;
using Unity.Mathematics;
namespace ShamanSurvivor.Runtime
{
    public enum ChainLightningEffectKind : byte { Split, Strike }
    public struct ChainLightningEvolutionVisualEvent : IBufferElementData
    {
        public float2 Position;
        public float Radius;
        public int StepIndex;
        public ChainLightningEffectKind Kind;
    }
}
