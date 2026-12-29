using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class ArenaSpawnUtility
    {
        private const int MaxAttempts = 16;

        public static bool TryGetPosition(in ArenaBounds bounds, float2 origin, float radius,
            float minDistance, float maxDistance, ref Random random, out float2 position)
        {
            for (int i = 0; i < MaxAttempts; i++)
            {
                float angle = random.NextFloat(0f, 2f * math.PI);
                float distance = random.NextFloat(minDistance, maxDistance);
                position = origin + new float2(math.cos(angle), math.sin(angle)) * distance;
                if (ArenaBoundsUtility.Contains(bounds, position, radius))
                    return true;
            }

            position = default;
            return false;
        }
    }
}
