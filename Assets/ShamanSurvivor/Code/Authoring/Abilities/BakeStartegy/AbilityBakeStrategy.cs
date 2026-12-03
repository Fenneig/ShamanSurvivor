using ShamanSurvivor.Configs;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public abstract class AbilityBakeStrategy<TConfig> : IAbilityBakeStrategy where TConfig : AbilityConfig
    {
        public bool CanBake(AbilityConfig config) => config is TConfig;

        public void Bake(AbilityConfig config, IBaker baker, Entity catalog) => Bake((TConfig)config, baker, catalog);

        protected abstract void Bake(TConfig config, IBaker baker, Entity catalog);
    }
}