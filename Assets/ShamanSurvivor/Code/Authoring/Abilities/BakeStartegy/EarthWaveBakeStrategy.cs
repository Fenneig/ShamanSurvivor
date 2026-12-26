using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Authoring
{
    public sealed class EarthWaveBakeStrategy : AbilityBakeStrategy<EarthWaveConfig>
    {
        protected override void Bake(EarthWaveConfig config, IBaker baker, Entity catalog)
        {
            var petrification = config.Petrification ?? new PetrificationSettings();
            var tectonic = config.TectonicStrike ?? new TectonicStrikeSettings();
            baker.AddComponent(catalog, new EarthWaveEvolutionDefinition
            {
                StunDuration = math.max(0f, petrification.Duration),
                PetrificationDamage = math.max(0f, petrification.DamageMultiplier),
                SplitAngle = math.clamp(tectonic.SplitAngle, 0f, 180f),
                SizeMultiplier = math.max(0.01f, tectonic.SizeMultiplier),
                DistanceMultiplier = math.max(0.01f, tectonic.DistanceMultiplier),
                DamageMultiplier = math.max(0f, tectonic.DamageMultiplier),
                SpeedMultiplier = math.max(0.01f, tectonic.SpeedMultiplier)
            });
            var settings = config.StoneWall;
            if (settings == null) return;
            baker.AddComponent(catalog, new StoneWallDefinition
            {
                Duration = math.max(0.01f, settings.Duration),
                WidthMultiplier = math.max(0.01f, settings.WidthMultiplier),
                Thickness = math.max(0.01f, settings.Thickness)
            });
        }
    }
}
