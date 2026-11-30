using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public class EvolutionEconomyComponents
    {
        public struct EvolutionSettings : IComponentData
        {
            public bool Enabled;
            public bool RequireCurrency;
            public int CurrencyCost;
        }

        public struct EvolutionCurrency : IComponentData
        {
            public int Amount;
        } 
    }
}