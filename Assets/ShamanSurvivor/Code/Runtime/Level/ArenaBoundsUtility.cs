using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class ArenaBoundsUtility
    {
        public static bool Contains(in ArenaBounds bounds, float2 position, float radius = 0f)
        {
            radius = math.max(0f, radius);
            return math.all(position >= bounds.Min + radius) && math.all(position <= bounds.Max - radius);
        }

        public static float2 Clamp(in ArenaBounds bounds, float2 position, float radius = 0f)
        {
            float2 center = (bounds.Min + bounds.Max) * 0.5f;
            float2 half = math.max(float2.zero, (bounds.Max - bounds.Min) * 0.5f - math.max(0f, radius));
            return math.clamp(position, center - half, center + half);
        }
    }
}
