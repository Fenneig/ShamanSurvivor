using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    public static class EnemyProjectileSpawnUtility
    {
        public static void Spawn(EntityCommandBuffer ecb, Entity source, in EnemyAttackState attack,
            in EnemyAttackDefinition definition)
        {
            Entity entity = ecb.CreateEntity();
            ecb.AddComponent(entity, LocalTransform.FromPosition(new float3(attack.Start, 0f)));
            ecb.AddComponent(entity, new EnemyProjectile
            {
                Motion = new Projectile
                {
                    Source = source,
                    Direction = attack.Direction,
                    Speed = definition.ProjectileSpeed,
                    Damage = definition.Damage,
                    Element = DamageElement.Physical
                },
                Flight = new ProjectileFlight
                {
                    Mode = ProjectileFlightMode.TravelDistance,
                    MaxTravelDistance = attack.PathLength
                },
                HitRadius = attack.HitRadius
            });
            ecb.AddComponent(entity, new EnemyProjectileVisual { Prefab = definition.ProjectilePrefab });
        }
    }
}
