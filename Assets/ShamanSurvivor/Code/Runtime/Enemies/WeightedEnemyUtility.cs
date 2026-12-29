using Unity.Entities;
using Random = Unity.Mathematics.Random;

namespace ShamanSurvivor.Runtime
{
    public static class WeightedEnemyUtility
    {
        public static Entity Select(in LevelPhase phase, DynamicBuffer<LevelPhaseEnemy> pool, ref Random random)
        {
            if (phase.PoolCount <= 0 || phase.TotalWeight <= 0d) return Entity.Null;
            double value = random.NextDouble() * phase.TotalWeight;
            Entity last = Entity.Null;
            int end = phase.PoolStart + phase.PoolCount;
            for (int i = phase.PoolStart; i < end; i++)
            {
                var item = pool[i];
                if (item.Weight <= 0f) continue;
                last = item.Prefab;
                if (value < item.Weight) return item.Prefab;
                value -= item.Weight;
            }
            return last;
        }
    }
}
