using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public static class EvolutionSelectionUtility
    {
        public static bool TrySelect(EntityManager em, Entity player, Entity catalog,
            AbilityId ability, TidalAuraEvolutionKind kind = TidalAuraEvolutionKind.None)
        {
            var evolved = em.GetBuffer<EvolvedAbility>(player);
            if (AbilityEvolutionUtility.IsEvolved(evolved, ability)) return false;
            if (ability == AbilityId.TidalAura)
            {
                if (kind != TidalAuraEvolutionKind.OceanStorm && kind != TidalAuraEvolutionKind.TidalWave &&
                    kind != TidalAuraEvolutionKind.DeepPressure) return false;
                if (!em.HasComponent<TidalAuraDefinition>(catalog) || em.HasComponent<TidalAuraEvolution>(player)) return false;
            }
            else if (kind != TidalAuraEvolutionKind.None) return false;

            var abilities = em.GetBuffer<AbilityState>(player, true);
            var definitions = em.GetBuffer<AbilityEvolutionDefinition>(catalog, true);
            if (!AbilityEvolutionUtility.TryEvolve(ability, abilities, definitions, evolved)) return false;
            if (ability == AbilityId.TidalAura)
                em.AddComponentData(player, new TidalAuraEvolution { Kind = kind });
            return true;
        }
    }
}