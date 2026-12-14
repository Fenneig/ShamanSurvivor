using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public sealed class LightningShieldBakeStrategy : AbilityBakeStrategy<LightningShieldConfig>
    {
        protected override void Bake(LightningShieldConfig config, IBaker baker, Entity catalog)
        {
            BakeBaseAbility(config, baker, catalog);
        }

        private static void BakeBaseAbility(LightningShieldConfig config, IBaker baker, Entity catalog)
        {
            baker.AddComponent(catalog, new LightningShieldDefinition
            {
                OrbitRadius = config.OrbitRadius,
                OrbHitRadius = config.OrbHitRadius,
                BaseOrbCount = config.BaseOrbCount,
                BarrierOrbMultiplier = config.BarrierOrbMultiplier,
                DischargeInterval = config.DischargeInterval,
                DischargeDamageMultiplier = config.DischargeDamageMultiplier,
                DischargeRange = config.DischargeRange,
                OverloadHits = config.OverloadHits,
                OverloadDamageMultiplier = config.OverloadDamageMultiplier,
                OverloadRadius = config.OverloadRadius
            });
        }
    }
}