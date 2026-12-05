using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct EpicenterDefinition : IComponentData
    {
        public float CenterDamageMultiplier;
        public float CenterSlowMultiplier;
    }
}