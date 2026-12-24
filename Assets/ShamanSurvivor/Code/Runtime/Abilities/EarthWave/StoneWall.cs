using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct StoneWall : IComponentData
    {
        public bool IsStalagmite;
        public float VisualScale;
        public float2 Position;
        public float2 Normal;
        public float HalfWidth;
        public float HalfThickness;
        public float RemainingDuration;
        public float Duration;
    }
}
