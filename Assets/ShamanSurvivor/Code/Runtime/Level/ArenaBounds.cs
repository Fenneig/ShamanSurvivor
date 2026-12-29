using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct ArenaBounds : IComponentData
    {
        public float2 Min;
        public float2 Max;
    }
}
