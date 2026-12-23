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
            BakeLightningRod(config, baker, catalog);
        }

        private static void BakeBaseAbility(ChainLightningConfig config, IBaker baker, Entity catalog)
        {
            baker.AddComponent(catalog, new ChainLightningDefinition
            {
                Ability = config.Ability,
                JumpRange = config.JumpRange,
                BaseJumps = config.BaseJumps,
                JumpInterval = UnityEngine.Mathf.Max(0.001f, config.JumpInterval),
                ForkFirstBranchStep = UnityEngine.Mathf.Max(1, config.ForkFirstBranchStep),
                ForkBranchInterval = UnityEngine.Mathf.Max(1, config.ForkBranchInterval),
                ForkAdditionalJumps = UnityEngine.Mathf.Clamp(config.ForkAdditionalJumps, 0, 32),
                ForkMaxBranches = UnityEngine.Mathf.Clamp(config.ForkMaxBranches, 1, 8),
                ForkDamageMultiplier = UnityEngine.Mathf.Max(0f, config.ForkDamageMultiplier),
                StrikeDamageMultiplier = UnityEngine.Mathf.Max(0f, config.StrikeDamageMultiplier),
                StrikeRadius = UnityEngine.Mathf.Max(0f, config.StrikeRadius)
            });
        }
        
        private static void BakeLightningRod(ChainLightningConfig config, IBaker baker, Entity catalog)
        {
            LightningRodConfig rodConfig = config.LightningRod ?? new LightningRodConfig();

            baker.AddComponent(catalog, new LightningRodDefinition
            {
                MaxMarks = rodConfig.MaxMarks,
                ActivationRange = rodConfig.ActivationRange,
                AdditionalChainDamageMultiplier = rodConfig.AdditionalChainDamageMultiplier
            });
        }
    }
}