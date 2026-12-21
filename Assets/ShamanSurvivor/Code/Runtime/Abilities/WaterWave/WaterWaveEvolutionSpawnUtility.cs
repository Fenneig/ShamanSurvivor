using ShamanSurvivor.Shared;
using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public static class WaterWaveEvolutionSpawnUtility
    {
        public static void Apply(EntityCommandBuffer ecb, Entity entity, EvolutionId evolution, in WaterWaveEvolutionDefinition settings)
        {
            if (evolution == EvolutionId.None) return;
            ecb.AddComponent(entity, new WaterWaveEvolutionState { Settings = settings });
        }
    }
}
