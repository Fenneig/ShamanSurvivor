using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;
namespace ShamanSurvivor.Authoring
{
    public sealed class ControlResistanceAuthoring : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _resistance;
        public sealed class Baker : Baker<ControlResistanceAuthoring>
        {
            public override void Bake(ControlResistanceAuthoring authoring)
            {
                AddComponent(GetEntity(TransformUsageFlags.Dynamic), new ControlResistance
                {
                    Value = Mathf.Clamp01(authoring._resistance)
                });
            }
        }
    }
}
