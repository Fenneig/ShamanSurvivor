using System.Collections.Generic;
using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public static class AbilityEvolutionUtility
    {
        public static bool IsUnlocked(DynamicBuffer<AbilityState> abilities, AbilityId ability)
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i].Ability == ability)
                    return true;
            }

            return false;
        }

        public static bool IsEvolved(DynamicBuffer<EvolvedAbility> evolved, AbilityId ability)
        {
            for (int i = 0; i < evolved.Length; i++)
            {
                if (evolved[i].Ability == ability)
                    return true;
            }

            return false;
        }

        public static bool CanEvolve(
            AbilityId ability, 
            DynamicBuffer<AbilityState> abilities,
            DynamicBuffer<AbilityEvolutionDefinition> definitions, 
            DynamicBuffer<EvolvedAbility> evolved)
        {
            if (!IsUnlocked(abilities, ability))
                return false;

            if (IsEvolved(evolved, ability))
                return false;

            for (int i = 0; i < definitions.Length; i++)
            {
                if (definitions[i].Ability == ability)
                    return true;
            }

            return false;
        }

        public static void CollectAvailable(
            DynamicBuffer<AbilityState> abilities,
            DynamicBuffer<AbilityEvolutionDefinition> definitions,
            DynamicBuffer<EvolvedAbility> evolved,
            List<AbilityId> results)
        {
            results.Clear();

            for (int i = 0; i < definitions.Length; i++)
            {
                AbilityId ability = definitions[i].Ability;

                if (!CanEvolve(
                        ability, abilities, definitions, evolved))
                    continue;

                if (!results.Contains(ability))
                    results.Add(ability);
            }
        }

        public static bool TryEvolve(
            AbilityId ability,
            DynamicBuffer<AbilityState> abilities,
            DynamicBuffer<AbilityEvolutionDefinition> definitions,
            DynamicBuffer<EvolvedAbility> evolved)
        {
            if (!CanEvolve(
                    ability, abilities, definitions, evolved))
                return false;

            evolved.Add(new EvolvedAbility
            {
                Ability = ability
            });

            return true;
        }
    }
}