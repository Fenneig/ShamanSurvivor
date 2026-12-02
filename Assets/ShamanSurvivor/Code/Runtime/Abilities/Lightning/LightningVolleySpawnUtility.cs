using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    public static class LightningVolleySpawnUtility
    {
        public static void Spawn(
            EntityCommandBuffer ecb,
            in LightningVolleyPending volley,
            in LocalTransform prefabTransform,
            float3 origin)
        {
            Entity entity = ecb.Instantiate(volley.ProjectilePrefab);

            LocalTransform transform = prefabTransform;
            transform.Position = origin;
            float angle = math.atan2(volley.Direction.y, volley.Direction.x);
            transform.Rotation = math.mul(quaternion.RotateZ(angle), prefabTransform.Rotation);
            ecb.SetComponent(entity, transform);

            ecb.SetComponent(entity, new Projectile
            {
                Source = volley.Source,
                Direction = volley.Direction,
                Speed = volley.ProjectileSpeed,
                Damage = volley.DamagePerShot,
                RemainingLifetime = volley.ProjectileLifetime,
                Element = volley.Element
            });

            ecb.SetComponent(entity, volley.Modifiers);
        }
    }
}