using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct TidalAuraWave : IBufferElementData
    {
        public Entity Source;
        public float2 Center;
        public float Radius, MaxRadius, Speed, Damage, KnockbackDistance, KnockbackSpeed;
        public DamageElement Element;
        public int Id;
    }

    public struct TidalAuraWaveHit : IBufferElementData
    {
        public int WaveId;
        public Entity Target;
    }
}