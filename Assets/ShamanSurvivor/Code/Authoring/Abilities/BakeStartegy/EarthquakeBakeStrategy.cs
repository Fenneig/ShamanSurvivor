using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public sealed class EarthquakeBakeStrategy : AbilityBakeStrategy<EarthquakeConfig>
    {
        protected override void Bake(EarthquakeConfig config, IBaker baker, Entity catalog)
        {
            BakeBaseAbility(config, baker, catalog);
            BakeEpicenter(config, baker, catalog);
        }

        private static void BakeBaseAbility(EarthquakeConfig config, IBaker baker, Entity catalog)
        {
            baker.AddComponent(catalog, new EarthquakeDefinition
            {
                Ability = config.Ability,
                Radius = config.Radius,
                Duration = config.Duration,
                TickInterval = config.TickInterval,
                SlowAmount = config.SlowAmount
            });
        }
        
        private static void BakeEpicenter(EarthquakeConfig config, IBaker baker, Entity catalog)
        {
            EpicenterConfig epicenter = config.Epicenter ?? new EpicenterConfig();
            baker.AddComponent(catalog, new EpicenterDefinition
            {
                CenterDamageMultiplier = epicenter.CenterDamageMultiplier,
                CenterSlowMultiplier = epicenter.CenterSlowMultiplier
            });
        }
    }
}