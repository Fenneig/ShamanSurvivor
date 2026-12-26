using Unity.Entities;
using Unity.Mathematics;
namespace ShamanSurvivor.Runtime
{
    public static class StunUtility
    {
        public static float GetResistance(Entity entity, ComponentLookup<ControlResistance> lookup)
            => lookup.HasComponent(entity) ? math.saturate(lookup[entity].Value) : 0f;
        public static bool IsActive(Entity entity, ComponentLookup<Stun> lookup)
            => lookup.HasComponent(entity) && lookup[entity].RemainingDuration > 0f;
        public static void Apply(Entity entity, float duration, ref ComponentLookup<Stun> lookup, ComponentLookup<ControlResistance> resistance, StunVisualKind visualKind = StunVisualKind.None)
        {
            duration *= 1f - GetResistance(entity, resistance);
            if (duration <= 0f || !lookup.HasComponent(entity)) return;
            lookup[entity] = new Stun { RemainingDuration = math.max(duration, lookup[entity].RemainingDuration), VisualKind = visualKind };
        }
    }
}
