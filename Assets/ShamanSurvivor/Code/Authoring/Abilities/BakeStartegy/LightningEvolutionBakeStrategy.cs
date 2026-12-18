using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Authoring
{
    public sealed class LightningEvolutionBakeStrategy : AbilityBakeStrategy<LightningConfig>
    {
        protected override void Bake(LightningConfig config, IBaker baker, Entity catalog)
        {
            LightningEvolutionSettings settings = config.Evolutions;
            if (settings == null)
                settings = new LightningEvolutionSettings();

            Entity prefab = Entity.Null;
            if (settings.PiercingProjectilePrefab != null)
                prefab = baker.GetEntity(settings.PiercingProjectilePrefab, TransformUsageFlags.Dynamic);

            baker.AddComponent(catalog, new LightningEvolutionDefinition
            {
                PiercingDamageMultiplier = Mathf.Max(0f, settings.PiercingDamageMultiplier),
                PiercingSpeedMultiplier = Mathf.Max(0.01f, settings.PiercingSpeedMultiplier),
                PiercingLifetimeMultiplier = Mathf.Max(0.01f, settings.PiercingLifetimeMultiplier),
                PiercingProjectilePrefab = prefab,
                OverloadDamageMultiplier = Mathf.Max(0f, settings.OverloadDamageMultiplier),
                OverloadRadius = Mathf.Max(0.01f, settings.OverloadRadius)
            });
        }
    }
}
