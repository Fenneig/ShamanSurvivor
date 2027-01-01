using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Runtime
{
    public struct EnemyProjectile : IComponentData
    {
        public Projectile Motion;
        public ProjectileFlight Flight;
        public float HitRadius;
    }

    public struct EnemyProjectileVisual : IComponentData
    {
        public UnityObjectRef<GameObject> Prefab;
    }
}
