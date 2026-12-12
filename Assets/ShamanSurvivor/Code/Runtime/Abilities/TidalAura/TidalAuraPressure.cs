using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    public struct TidalAuraPressure : IBufferElementData
    {
        public Entity Target;
        public float Bonus;
        public int Ticks;
        public float TargetRadius;

        public static void RemoveOutside(DynamicBuffer<TidalAuraPressure> entries,
            float2 center, float radius, ComponentLookup<LocalTransform> transforms,
            ComponentLookup<Dead> dead)
        {
            for (int i = entries.Length - 1; i >= 0; i--)
            {
                Entity target = entries[i].Target;
                if (!transforms.HasComponent(target) || !dead.HasComponent(target) ||
                    dead.IsComponentEnabled(target) ||
                    math.distancesq(center, transforms[target].Position.xy) > radius * radius)
                    entries.RemoveAtSwapBack(i);
            }
        }

        public static float Accumulate(DynamicBuffer<TidalAuraPressure> entries, Entity target,
            int ticks, float targetRadius, in TidalAuraDefinition settings)
        {
            int index = 0;
            while (index < entries.Length && entries[index].Target != target) index++;
            var entry = index < entries.Length ? entries[index] : new TidalAuraPressure { Target = target };
            entry.Ticks += ticks;
            entry.TargetRadius = targetRadius;
            float total = 0f;
            for (int i = 0; i < ticks; i++)
            {
                total += 1f + entry.Bonus;
                entry.Bonus = math.min(math.max(0f, settings.MaxPressureBonus),
                    entry.Bonus + math.max(0f, settings.DamageBonusPerTick));
            }
            if (index == entries.Length) entries.Add(entry);
            else entries[index] = entry;
            return total;
        }
    }
}