using Unity.Entities;

namespace ShamanSurvivor.Runtime
{
    public struct TidalAuraDefinition : IComponentData
    {
        public float OuterRadiusMultiplier, OuterDamageMultiplier;
        public int TicksPerWave;
        public float WaveRadiusMultiplier, WaveDamageMultiplier, WaveSpeed;
        public float KnockbackDistance, KnockbackSpeed;
        public float DamageBonusPerTick, MaxPressureBonus;
    }
}