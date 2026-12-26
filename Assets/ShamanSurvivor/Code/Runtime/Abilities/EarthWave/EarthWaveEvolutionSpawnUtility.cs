using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
namespace ShamanSurvivor.Runtime
{
    public static class EarthWaveEvolutionSpawnUtility
    {
        public static void Split(EntityCommandBuffer ecb, EarthWaveEvolutionSnapshot evolution, LocalTransform prefabTransform,
            float3 position, Projectile projectile, ProjectileModifierSnapshot modifiers, ProjectileFlight flight)
        {
            evolution.Secondary = true;
            var settings = evolution.Settings;
            modifiers.SizeMultiplier *= settings.SizeMultiplier;
            projectile.Damage *= settings.DamageMultiplier;
            projectile.Speed *= settings.SpeedMultiplier;
            float2 original = projectile.Direction;
            for (int i = 0; i < 2; i++)
            {
                float angle = math.radians(settings.SplitAngle) * (i == 0 ? 1f : -1f);
                math.sincos(angle, out float sin, out float cos);
                projectile.Direction = new float2(original.x * cos - original.y * sin, original.x * sin + original.y * cos);
                var entity = ecb.Instantiate(evolution.Prefab);
                var transform = prefabTransform;
                transform.Position = position;
                transform.Rotation = math.mul(quaternion.RotateZ(math.atan2(projectile.Direction.y, projectile.Direction.x)), prefabTransform.Rotation);
                entity.Set(ecb, transform);
                ecb.SetComponent(entity, projectile);
                ecb.SetComponent(entity, modifiers);
                ecb.SetComponent(entity, new ProjectileFlight { Mode = ProjectileFlightMode.TravelDistance, MaxTravelDistance = flight.MaxTravelDistance * settings.DistanceMultiplier, SafetyTimeout = flight.SafetyTimeout });
                ecb.AddComponent(entity, evolution);
                ecb.AddComponent(entity, new ProjectileVisual { Ability = AbilityId.EarthWave, Evolution = EvolutionId.EarthWave_TectonicStrike, Variant = 1 });
            }
        }
    }
}
