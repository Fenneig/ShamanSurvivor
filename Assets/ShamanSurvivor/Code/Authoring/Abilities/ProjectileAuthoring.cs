using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace ShamanSurvivor.Authoring
{
    public class ProjectileAuthoring : MonoBehaviour
    {
        [Min(0f)]
        [SerializeField] private float _hitRadius;
        
        [SerializeField] private ProjectileFlightMode _flightMode;
        [Min(0.01f)] [SerializeField] private float _maxTravelDistance = 10f;
        [Min(0f)] [SerializeField] private float _safetyTimeout = 0f;
        [SerializeField] private DamageElement _damageElement;

        public class Baker : Baker<ProjectileAuthoring>
        {
            public override void Bake(ProjectileAuthoring authoring)
            {
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                
                AddComponent(entity, new ProjectileTag());
                AddComponent(entity, new ProjectileFlight
                {
                    Mode = authoring._flightMode == ProjectileFlightMode.TravelDistance
                        ? ProjectileFlightMode.TravelDistance : ProjectileFlightMode.Lifetime,
                    MaxTravelDistance = math.max(0.01f, authoring._maxTravelDistance),
                    SafetyTimeout = authoring._safetyTimeout
                });
                AddComponent(entity, new ProjectileBody { HitRadius = authoring._hitRadius });
                AddComponent(entity,
                    new Projectile
                    {
                        Source = Entity.Null,
                        Direction = float2.zero,
                        Speed = 0f,
                        Damage = 0f,
                        RemainingLifetime = 0f,
                        Element = authoring._damageElement
                    });
                AddComponent(entity, new ProjectileModifierSnapshot
                {
                    SizeMultiplier = 1f,
                    DurationMultiplier = 1f,
                    EffectStrengthMultiplier = 1f,
                    DamageMultiplier = 1f
                });
            }
        }
    }
}