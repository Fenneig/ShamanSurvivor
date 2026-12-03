using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public sealed class ProjectileAbilityBakeStrategy : AbilityBakeStrategy<ProjectileAbilityConfig>
    {
        protected override void Bake(ProjectileAbilityConfig config, IBaker baker, Entity catalog)
        {
            Entity prefabEntity = baker.GetEntity(config.ProjectilePrefab, TransformUsageFlags.Dynamic);

            baker.AppendToBuffer(catalog, new ProjectileAbilityDefinition
            {
                Ability = config.Ability,
                ProjectilePrefab = prefabEntity,
                ProjectileLifetime = config.ProjectileLifetime,
                ProjectileSpeed = config.ProjectileSpeed
            });
        }
    }
}