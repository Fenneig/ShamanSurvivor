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
            var rift = config.WanderingRift ?? new WanderingRiftConfig();
            baker.AddComponent(catalog, new WanderingRiftDefinition
            {
                Speed = rift.Speed, SearchRadius = rift.SearchRadius,
                RetargetInterval = rift.RetargetInterval, DamageMultiplier = rift.DamageMultiplier,
                SizeMultiplier = rift.SizeMultiplier
            });
            var field = config.StalagmiteField ?? new StalagmiteFieldConfig();
            baker.AddComponent(catalog, new StalagmiteFieldDefinition
            {
                Count = field.Count, SpawnRadiusFraction = field.SpawnRadiusFraction,
                ScaleCountWithSize = field.ScaleCountWithSize, MaxCount = field.MaxCount,
                MinSpacing = field.MinSpacing, MaxSpawnAttempts = field.MaxSpawnAttempts,
                RandomRotation = field.RandomRotation, MinVisualScale = field.MinVisualScale,
                MaxVisualScale = field.MaxVisualScale,
                SizeMultiplier = field.SizeMultiplier,
                ObstacleRadius = field.ObstacleRadius, ImpactRadius = field.ImpactRadius,
                DamageMultiplier = field.DamageMultiplier, KnockbackDistance = field.KnockbackDistance,
                KnockbackSpeed = field.KnockbackSpeed
            });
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