using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public sealed class ChainLightningBakeStrategy : AbilityBakeStrategy<ChainLightningConfig>
    {
        protected override void Bake(ChainLightningConfig config, IBaker baker, Entity catalog)
        {
            BakeBaseAbility(config, baker, catalog);
        }

        private static void BakeBaseAbility(ChainLightningConfig config, IBaker baker, Entity catalog)
        {
            baker.AddComponent(catalog, new ChainLightningDefinition
            {
                Ability = config.Ability,
                JumpRange = config.JumpRange,
                BaseJumps = config.BaseJumps
            });
        }
    }
}