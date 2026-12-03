using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public sealed class LightningBakeStrategy : AbilityBakeStrategy<LightningConfig>
    {
        protected override void Bake(LightningConfig config, IBaker baker, Entity catalog)
        {
            BakeThunderVolley(config, baker, catalog);
        }

        private static void BakeThunderVolley(LightningConfig config, IBaker baker, Entity catalog)
        {
            LightningVolleySettings settings = config.LightningVolley;

            baker.AddComponent(catalog, new LightningVolleyDefinition
            {
                ProjectilesPerVolley = settings.ProjectilesPerVolley,
                VolleyDurationAsCooldownFraction = settings.VolleyDurationAsCooldownFraction,
                DamagePerShotFraction = settings.DamagePerShotFraction
            });
        }
    }
}