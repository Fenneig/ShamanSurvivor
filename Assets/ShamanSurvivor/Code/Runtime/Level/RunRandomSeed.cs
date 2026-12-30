using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct RunRandomSeed : IComponentData
    {
        public bool RandomizeEachRun;
        public uint ConfiguredSeed;
        public uint Value;
    }

    public static class RunRandomUtility
    {
        public const uint SpawnStream = 0xA341316Cu;
        public const uint EventStream = 0x9E3779B9u;
        public const uint LevelUpStream = 0xC8013EA4u;
        public const uint EnemyAttackStream = 0xAD90777Du;
        public const uint RelocationStream = 0x7E95761Eu;
        public const uint EarthquakeStream = 0x4CF5AD43u;

        public static uint Generate()
        {
            uint first = (uint)UnityEngine.Random.Range(1, int.MaxValue);
            uint second = (uint)UnityEngine.Random.Range(1, int.MaxValue);
            return math.max(1u, math.hash(new uint2(first, second)));
        }

        public static uint Derive(uint seed, uint stream)
            => math.max(1u, math.hash(new uint2(seed, stream)));
    }
}
