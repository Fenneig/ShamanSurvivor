using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct LightningRodDefinition : IComponentData
    {
        public int MaxMarks;
        public float ActivationRange;
        public float AdditionalChainDamageMultiplier;
    }
}