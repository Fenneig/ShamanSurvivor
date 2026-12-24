using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class EpicenterUtility
    {
        public static void ApplySnapshot(
            ref EarthquakeZone zone, 
            Entity player, 
            in ComponentLookup<EpicenterDefinition> definitions,
            in BufferLookup<EvolvedAbility> evolvedAbilities, 
            Entity catalog)
        {
            zone.IsEpicenter = false;
            zone.CenterDamageMultiplier = 1f;
            zone.CenterSlowMultiplier = 1f;

            if (!evolvedAbilities.HasBuffer(player) || AbilityEvolutionUtility.GetEvolution(evolvedAbilities[player], AbilityId.Earthquake) != EvolutionId.Earthquake_Epicenter)
                return;

            Entity owner = definitions.HasComponent(player) ? player : catalog;
            if (owner == Entity.Null || !definitions.HasComponent(owner))
                return;

            EpicenterDefinition definition = definitions[owner];
            zone.IsEpicenter = true;
            zone.CenterDamageMultiplier = math.max(1f, definition.CenterDamageMultiplier);
            zone.CenterSlowMultiplier = math.max(1f, definition.CenterSlowMultiplier);
        }
    }
}