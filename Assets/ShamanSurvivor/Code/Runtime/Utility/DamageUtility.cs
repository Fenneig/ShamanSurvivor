using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class DamageUtility
    {
        public static bool TryAddDamage(Entity target,
            ref ComponentLookup<Health> healthLookup,
            ref BufferLookup<DamageEvent> damageLookup,
            ref ComponentLookup<Dead> deadLookup,
            in DamageEvent damageEvent)
        {
            if (!IsDamageable(target, ref healthLookup, ref damageLookup, ref deadLookup))
                return false;

            if (deadLookup.IsComponentEnabled(target))
                return false;

            DynamicBuffer<DamageEvent> damageBuffer = damageLookup[target];

            float remainingHealth = healthLookup[target].Current;

            for (int i = 0; i < damageBuffer.Length; i++) 
                remainingHealth -= math.max(0f, damageBuffer[i].Amount);

            damageBuffer.Add(damageEvent);

            remainingHealth -= math.max(0f, damageEvent.Amount);

            if (remainingHealth <= 0f) 
                deadLookup.SetComponentEnabled(target, true);

            return true;
        }
        
        public static bool WasAlreadyHit(DynamicBuffer<ProjectileHitHistory> history, Entity target)
        {
            for (int i = 0; i < history.Length; i++)
            {
                if (history[i].Entity == target)
                    return true;
            }

            return false;
        }
        
        public static bool IsDamageable(
            Entity target, 
            ref ComponentLookup<Health> healthLookup,
            ref BufferLookup<DamageEvent> damageLookup,
            ref ComponentLookup<Dead> deadLookup) =>
            healthLookup.HasComponent(target) && damageLookup.HasBuffer(target) &&
            (!deadLookup.HasComponent(target) || !deadLookup.IsComponentEnabled(target));
    }
}