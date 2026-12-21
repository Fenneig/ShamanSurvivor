using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class EnemyDisplacementUtility
    {
        public static float2 CalculateForcedVelocity(ref ForcedDisplacement displacement,
            float resistance, float deltaTime)
        {
            if (displacement.RemainingDistance <= 0f || displacement.Speed <= 0f || resistance >= 1f)
            {
                displacement.RemainingDistance = 0f;
                displacement.Speed = 0f;
                return float2.zero;
            }

            float distance = math.min(displacement.Speed * deltaTime, displacement.RemainingDistance);
            float2 velocity = displacement.Direction * (distance / deltaTime) * (1f - resistance);
            displacement.RemainingDistance = math.max(0f, displacement.RemainingDistance - distance);
          
            if (displacement.RemainingDistance <= 0f)
                displacement.Speed = 0f;
            
            return velocity;
        }
    }
}
