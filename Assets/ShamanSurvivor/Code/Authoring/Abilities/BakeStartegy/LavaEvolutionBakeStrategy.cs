using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Authoring
{
    public sealed class LavaEvolutionBakeStrategy : AbilityBakeStrategy<LavaEruptionConfig>
    {
        protected override void Bake(LavaEruptionConfig config, IBaker baker, Entity catalog)
        {
            LavaEvolutionSettings settings = config.Evolutions;
            LavaEvolutionDefinition definition = LavaEvolutionDefinition.Default;
            if (settings != null)
            {
                definition.RepeatDelay = math.max(0.01f, settings.RepeatDelay);
                definition.RepeatDamageMultiplier = math.max(0f, settings.RepeatDamageMultiplier);
                definition.RepeatRadiusMultiplier = math.max(0.01f, settings.RepeatRadiusMultiplier);
                definition.HellfireDamageMultiplier = math.max(0f, settings.HellfireDamageMultiplier);
                definition.HellfireRadiusMultiplier = math.max(0.01f, settings.HellfireRadiusMultiplier);
            }
            baker.AddComponent(catalog, definition);
        }
    }
}
