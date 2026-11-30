using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public static class EvolutionEconomyUtility
    {
        public static bool CanPay(in EvolutionEconomyComponents.EvolutionSettings settings, in EvolutionEconomyComponents.EvolutionCurrency currency)
        {
            if (!settings.Enabled)
                return false;

            if (!settings.RequireCurrency)
                return true;

            return settings.CurrencyCost > 0 &&
                   currency.Amount >= settings.CurrencyCost;
        }

        public static bool TryPurchaseEvolution(AbilityId ability,
            in EvolutionEconomyComponents.EvolutionSettings settings,
            ref EvolutionEconomyComponents.EvolutionCurrency currency,
            DynamicBuffer<AbilityState> abilities,
            DynamicBuffer<AbilityEvolutionDefinition> definitions,
            DynamicBuffer<EvolvedAbility> evolved)
        {
            if (!CanPay(settings, currency))
                return false;

            if (!AbilityEvolutionUtility.TryEvolve(
                    ability, abilities, definitions, evolved))
                return false;

            if (settings.RequireCurrency)
                currency.Amount -= settings.CurrencyCost;

            return true;
        }
    }
}