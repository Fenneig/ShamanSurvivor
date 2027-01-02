using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace ShamanSurvivor.Runtime
{
    public struct EnemyAttackImpactEvent : IComponentData
    {
        public UnityObjectRef<GameObject> Prefab;
        public UnityObjectRef<ScriptableObject> TelegraphColors;
        public float2 Position;
        public float Radius;
        public double StartedAt;
        public double EndsAt;
    }
}
