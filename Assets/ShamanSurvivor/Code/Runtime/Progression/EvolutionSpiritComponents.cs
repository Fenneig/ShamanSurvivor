using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct EliteTag : IComponentData { }

    public struct EvolutionSpiritReward : IComponentData
    {
        public float CollectRadius;
    }

    public struct EvolutionSpirit : IComponentData
    {
        public float CollectRadius;
    }
}
