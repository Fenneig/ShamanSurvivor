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
