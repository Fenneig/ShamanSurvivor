using Unity.Entities;
namespace ShamanSurvivor.Runtime
{
    public struct EarthWaveEvolutionDefinition : IComponentData
    {
        public float StunDuration, PetrificationDamage, SplitAngle, SizeMultiplier, DistanceMultiplier, DamageMultiplier, SpeedMultiplier;
    }
    public struct EarthWaveEvolutionSnapshot : IComponentData
    {
        public EarthWaveEvolutionDefinition Settings;
        public Entity Prefab;
        public bool Petrification;
        public bool Secondary;
    }
}
