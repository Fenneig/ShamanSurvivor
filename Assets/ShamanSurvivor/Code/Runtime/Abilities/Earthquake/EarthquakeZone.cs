using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Collections;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct EarthquakeZone : IComponentData
    {
        public Entity Source;

        public DamageElement DamageElement;

        public float2 Position;

        public float Radius;

        public float DamagePerTick;

        public float RemainingDuration;

        public float TickInterval;
        public float TickTimer;
        public uint VisualTick;

        public float SlowAmount;

        public EvolutionId Evolution;
        public WanderingRiftDefinition Rift;
        public float2 RiftTarget;
        public float RiftTimer;
        public StalagmiteFieldDefinition Field;
        public bool FieldImpactDone;
        public FixedList512Bytes<float2> FieldPositions;
        public bool IsEpicenter;
        public float CenterDamageMultiplier;
        public float CenterSlowMultiplier;
    }
}