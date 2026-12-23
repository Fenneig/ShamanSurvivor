using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    internal struct ChainLightningCast
    {
        public Entity Source;
        public EvolutionId Evolution;
        public ChainLightningDefinition Settings;
        public DamageElement Element;
        public float Damage, Interval, Remaining;
        public int MaxHits, Step;
        public FixedList4096Bytes<Entity> Visited;
        public FixedList512Bytes<EnemySpatialEntry> Front;
    }

    internal struct ChainLightningCastContext
    {
        public NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly Grid;
        public ComponentLookup<Health> Health;
        public ComponentLookup<Dead> Dead;
        public BufferLookup<DamageEvent> Damage;
        public ComponentLookup<LocalTransform> Transforms;
        public bool Show, ShowEvolution;
        public DynamicBuffer<ChainLightningVisualEvent> Visuals;
        public DynamicBuffer<ChainLightningEvolutionVisualEvent> EvolutionVisuals;

        public bool IsDamageable(Entity entity) => DamageUtility.IsDamageable(entity, ref Health, ref Damage, ref Dead);
        public float2 Position(EnemySpatialEntry entry) => IsDamageable(entry.Entity) && Transforms.HasComponent(entry.Entity)
            ? Transforms[entry.Entity].Position.xy : entry.Position;
        public bool Hit(Entity source, EnemySpatialEntry target, float2 from, int step, float damage, DamageElement element)
        {
            if (!DamageUtility.TryAddDamage(target.Entity, ref Health, ref Damage, ref Dead,
                new DamageEvent { Source = source, Amount = damage, Element = element })) return false;
            if (Show) Visuals.Add(new ChainLightningVisualEvent { From = from, To = target.Position, StepIndex = step });
            return true;
        }
        public void Effect(ChainLightningEffectKind kind, float2 position, int step, float radius = 0f)
        {
            if (ShowEvolution) EvolutionVisuals.Add(new ChainLightningEvolutionVisualEvent { Kind = kind, Position = position, StepIndex = step, Radius = radius });
        }
    }
}
