using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct LavaEvolutionDefinition : IComponentData
    {
        public float RepeatDelay;
        public float RepeatDamageMultiplier;
        public float RepeatRadiusMultiplier;
        public float HellfireDamageMultiplier;
        public float HellfireRadiusMultiplier;

        public static LavaEvolutionDefinition Default => new()
        {
            RepeatDelay = 0.6f,
            RepeatDamageMultiplier = 1.5f,
            RepeatRadiusMultiplier = 1.5f,
            HellfireDamageMultiplier = 0.75f,
            HellfireRadiusMultiplier = 0.75f
        };
    }
}
