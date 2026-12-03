using ShamanSurvivor.Configs;
using Unity.Entities;

namespace ShamanSurvivor.Authoring
{
    public interface IAbilityBakeStrategy
    {
        bool CanBake(AbilityConfig config);

        void Bake(AbilityConfig config, IBaker baker, Entity catalog);
    }
}