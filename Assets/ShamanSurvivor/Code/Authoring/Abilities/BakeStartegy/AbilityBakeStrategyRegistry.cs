using ShamanSurvivor.Configs;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public static class AbilityBakeStrategyRegistry
    {
        private static readonly IAbilityBakeStrategy[] Strategies =
        {
            new ProjectileAbilityBakeStrategy(),

            new LightningBakeStrategy(),
            new LightningEvolutionBakeStrategy(),
            new LavaEruptionBakeStrategy(),
            new LavaEvolutionBakeStrategy(),
            new ChainLightningBakeStrategy(),
            new EarthquakeBakeStrategy(),
            new LightningShieldBakeStrategy(),
            new EarthWaveBakeStrategy(),
            new WaterWaveEvolutionBakeStrategy(),
            new TidalAuraBakeStrategy()
        };

        public static void Bake(AbilityConfig config, IBaker baker, Entity catalog)
        {
            foreach (IAbilityBakeStrategy strategy in Strategies)
            {
                if (!strategy.CanBake(config))
                    continue;

                strategy.Bake(config, baker, catalog);
            }
        }
    }
}
