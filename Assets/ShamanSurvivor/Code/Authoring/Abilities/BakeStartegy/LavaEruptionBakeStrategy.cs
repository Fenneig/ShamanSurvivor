using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public sealed class LavaEruptionBakeStrategy : AbilityBakeStrategy<LavaEruptionConfig>
    {
        protected override void Bake(LavaEruptionConfig config, IBaker baker, Entity catalog)
        {
            BakeLavaPool(config, baker, catalog);
        }

        private static void BakeLavaPool(LavaEruptionConfig config, IBaker baker, Entity catalog)
        {
            baker.AddComponent(catalog, new LavaPoolDefinition
            {
                Radius = config.LavaPool.PoolRadius,
                Duration = config.LavaPool.PoolDuration,
                TickInterval = config.LavaPool.PoolTickInterval,
                DamagePerTick = config.LavaPool.PoolDamagePerTick
            });
        }
    }
}