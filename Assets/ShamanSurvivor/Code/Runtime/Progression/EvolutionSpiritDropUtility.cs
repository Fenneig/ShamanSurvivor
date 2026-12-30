using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    public static class EvolutionSpiritDropUtility
    {
        public static void Spawn(EntityCommandBuffer ecb, float3 position, in EvolutionSpiritReward reward)
        {
            Entity spirit = ecb.CreateEntity();
            ecb.AddComponent(spirit, new EvolutionSpirit { CollectRadius = reward.CollectRadius });
            ecb.AddComponent(spirit, LocalTransform.FromPosition(position));
            ecb.AddComponent(spirit, new LocalToWorld { Value = float4x4.Translate(position) });
        }
    }
}
