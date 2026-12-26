using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct ProjectileVisual : IComponentData
    {
        public AbilityId Ability;
        public EvolutionId Evolution;
        public byte Variant;
    }
}
