using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;
namespace ShamanSurvivor.Authoring
{
    public sealed class KnockbackResistanceAuthoring : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _resistance;
        public sealed class Baker : Baker<KnockbackResistanceAuthoring>
        {
            public override void Bake(KnockbackResistanceAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new KnockbackResistance
                {
                    Value = Mathf.Clamp01(authoring._resistance)
                });
            }
        }
    }
}
