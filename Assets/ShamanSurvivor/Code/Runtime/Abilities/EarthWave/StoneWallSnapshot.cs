using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct StoneWallSnapshot : IComponentData
    {
        public float Duration;
        public float WidthMultiplier;
        public float Thickness;
    }
}
