using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct AbilityEvolutionDefinition : IBufferElementData
    {
        public AbilityId Ability;
    }

    public struct EvolvedAbility : IBufferElementData
    {
        public AbilityId Ability;
    }
}