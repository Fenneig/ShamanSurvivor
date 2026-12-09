using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct StoneWallDefinition : IComponentData
    {
        public float Duration;
        public float WidthMultiplier;
        public float Thickness;
    }
}
