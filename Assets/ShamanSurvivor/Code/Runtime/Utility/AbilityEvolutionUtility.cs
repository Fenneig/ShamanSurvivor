using System.Collections.Generic;
using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public static class AbilityEvolutionUtility
    {
        public static bool IsUnlocked(DynamicBuffer<AbilityState> abilities, AbilityId ability)
        {
            foreach (var state in abilities)
                if (state.Ability == ability)
                    return true;
            return false;
        }

        public static bool IsEvolved(DynamicBuffer<EvolvedAbility> evolved, AbilityId ability)
        {
            foreach (var entry in evolved)
                if (entry.Ability == ability)
                    return true;
            return false;
        }

        public static EvolutionId GetEvolution(DynamicBuffer<EvolvedAbility> evolved, AbilityId ability)
        {
            foreach (var entry in evolved)
                if (entry.Ability == ability)
                    return entry.Evolution;
            return EvolutionId.None;
        }

        public static bool CanEvolve(AbilityEvolutionDefinition option,
            DynamicBuffer<AbilityState> abilities, DynamicBuffer<AbilityEvolutionDefinition> definitions,
            DynamicBuffer<EvolvedAbility> evolved)
        {
            if (option.Evolution == EvolutionId.None ||
                !IsUnlocked(abilities, option.Ability) || IsEvolved(evolved, option.Ability))
                return false;

            foreach (var definition in definitions)
                if (Matches(definition, option))
                    return true;
            return false;
        }

        public static void CollectAvailable(DynamicBuffer<AbilityState> abilities,
            DynamicBuffer<AbilityEvolutionDefinition> definitions, DynamicBuffer<EvolvedAbility> evolved,
            List<AbilityEvolutionDefinition> results)
        {
            results.Clear();
            foreach (var definition in definitions)
            {
                if (!CanEvolve(definition, abilities, definitions, evolved) || results.Contains(definition))
                    continue;
                results.Add(definition);
            }
        }

        public static bool TryEvolve(AbilityEvolutionDefinition option,
            DynamicBuffer<AbilityState> abilities, DynamicBuffer<AbilityEvolutionDefinition> definitions,
            DynamicBuffer<EvolvedAbility> evolved)
        {
            if (!CanEvolve(option, abilities, definitions, evolved))
                return false;
            evolved.Add(new EvolvedAbility { Ability = option.Ability, Evolution = option.Evolution });
            return true;
        }

        // Compatibility: old callers may select an ability only when it has exactly one branch.
        public static bool CanEvolve(AbilityId ability, DynamicBuffer<AbilityState> abilities,
            DynamicBuffer<AbilityEvolutionDefinition> definitions, DynamicBuffer<EvolvedAbility> evolved)
        {
            return TryGetSingleDefinition(ability, definitions, out var option) &&
                   CanEvolve(option, abilities, definitions, evolved);
        }

        public static bool TryEvolve(AbilityId ability, DynamicBuffer<AbilityState> abilities,
            DynamicBuffer<AbilityEvolutionDefinition> definitions, DynamicBuffer<EvolvedAbility> evolved)
        {
            return TryGetSingleDefinition(ability, definitions, out var option) &&
                   TryEvolve(option, abilities, definitions, evolved);
        }

        public static void CollectAvailable(DynamicBuffer<AbilityState> abilities,
            DynamicBuffer<AbilityEvolutionDefinition> definitions, DynamicBuffer<EvolvedAbility> evolved,
            List<AbilityId> results)
        {
            results.Clear();
            foreach (var definition in definitions)
                if (CanEvolve(definition.Ability, abilities, definitions, evolved) && !results.Contains(definition.Ability))
                    results.Add(definition.Ability);
        }

        private static bool Matches(AbilityEvolutionDefinition a, AbilityEvolutionDefinition b)
        {
            return a.Ability == b.Ability && a.Evolution == b.Evolution;
        }

        private static bool TryGetSingleDefinition(AbilityId ability,
            DynamicBuffer<AbilityEvolutionDefinition> definitions, out AbilityEvolutionDefinition result)
        {
            result = default;
            bool found = false;
            foreach (var definition in definitions)
            {
                if (definition.Ability != ability)
                    continue;
                if (found && !Matches(result, definition))
                    return false;
                result = definition;
                found = true;
            }
            return found;
        }
    }
}
