using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct LavaBlast
    {
        public Entity Source;
        public float2 Position;
        public float Radius;
        public float Damage;
        public float BurningTargetDamageMultiplier;
        public float BurnDamage;
        public float BurnDuration;
        public float BurnTickInterval;
        public DamageElement Element;

        public static LavaBlast FromImpact(in Projectile projectile, in LavaImpact impact,
            in ProjectileModifierSnapshot snapshot, float2 position)
        {
            return new LavaBlast
            {
                Source = projectile.Source,
                Position = position,
                Radius = impact.ExplosionRadius * snapshot.SizeMultiplier,
                Damage = projectile.Damage * snapshot.DamageMultiplier,
                BurningTargetDamageMultiplier = impact.BurningTargetDamageMultiplier,
                BurnDamage = impact.BurnDamagePerTick * snapshot.DamageMultiplier,
                BurnDuration = impact.BurnDuration * snapshot.DurationMultiplier,
                BurnTickInterval = impact.BurnTickInterval,
                Element = projectile.Element
            };
        }
    }

    public struct PendingLavaBlast
    {
        public LavaBlast Blast;
        public float RemainingDelay;
        public uint VisualId;
    }
}
