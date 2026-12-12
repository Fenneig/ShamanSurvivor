using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    [System.Serializable]
    public struct AbilityEvolutionDefinition : IBufferElementData
    {
        public AbilityId Ability;
        public EvolutionId Evolution;
    }

    public struct EvolvedAbility : IBufferElementData
    {
        public AbilityId Ability;
        public EvolutionId Evolution;
    }
}