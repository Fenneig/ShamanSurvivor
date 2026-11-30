using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class LavaPoolSpawnUtility
    {
        public static void Spawn(
            EntityCommandBuffer ecb,
            Entity source,
            float2 impactPosition,
            in LavaPoolDefinition definition,
            in ProjectileModifierSnapshot modifiers,
            DamageElement element)
        {
            float tickInterval = math.max(0.05f, definition.TickInterval);
            float radius = math.max(0.01f, definition.Radius * math.max(0.01f, modifiers.SizeMultiplier));
            float duration = math.max(0.01f, definition.Duration * math.max(0.01f, modifiers.DurationMultiplier));
            float damage = math.max(0f, definition.DamagePerTick * modifiers.DamageMultiplier);

            Entity zone = ecb.CreateEntity();
            ecb.AddComponent(zone, new LavaPool
            {
                Source = source,
                Position = impactPosition,
                Radius = radius,
                RemainingDuration = duration,
                TickInterval = tickInterval,
                TickTimer = tickInterval,
                DamagePerTick = damage,
                Element = element
            });
        }
    }
}