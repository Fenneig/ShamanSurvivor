using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public sealed class TidalAuraBakeStrategy : AbilityBakeStrategy<TidalAuraConfig>
    {
        protected override void Bake(TidalAuraConfig config, IBaker baker, Entity catalog)
        {
            baker.AddComponent(catalog, new TidalAuraDefinition
            {
                OuterRadiusMultiplier = config.OuterRadiusMultiplier,
                OuterDamageMultiplier = config.OuterDamageMultiplier,
                TicksPerWave = config.TicksPerWave,
                WaveRadiusMultiplier = config.WaveRadiusMultiplier,
                WaveDamageMultiplier = config.WaveDamageMultiplier,
                WaveSpeed = config.WaveSpeed,
                KnockbackDistance = config.KnockbackDistance,
                KnockbackSpeed = config.KnockbackSpeed,
                DamageBonusPerTick = config.DamageBonusPerTick,
                MaxPressureBonus = config.MaxPressureBonus
            });
        }
    }
}
