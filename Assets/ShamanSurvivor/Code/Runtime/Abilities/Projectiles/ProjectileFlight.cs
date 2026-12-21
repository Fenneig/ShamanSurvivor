using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public enum ProjectileFlightMode : byte { Lifetime, TravelDistance, ReachTarget }
    public enum ProjectileEndReason : byte { None, Lifetime, TravelDistance, OnHit, ReachedTarget, SafetyTimeout, TargetLost }

    public struct ProjectileEndEvent
    {
        public ProjectileEndReason Reason;
        public float2 Position;
        public float2 Direction;
    }

    public struct ProjectileFlight : IComponentData
    {
        public ProjectileFlightMode Mode;
        public float MaxTravelDistance;
        public float Travelled;
        public float SafetyTimeout;
        public float Elapsed;
        public ProjectileEndEvent End;
    }

    public struct ProjectileFlightStep
    {
        public float2 End;
        public float Seconds;
        public ProjectileEndReason Reason;
    }

    public static class ProjectileFlightUtility
    {
        public static ProjectileFlightStep Plan(in ProjectileFlight flight, in Projectile projectile,
            float2 start, float deltaTime, float targetDistance = 0f)
        {
            float speed = math.max(0f, projectile.Speed);
            float seconds = math.max(0f, deltaTime);
            var reason = ProjectileEndReason.None;
            if (flight.SafetyTimeout > 0f)
                Limit(ref seconds, ref reason, math.max(0f, flight.SafetyTimeout - flight.Elapsed), ProjectileEndReason.SafetyTimeout);
            if (flight.Mode == ProjectileFlightMode.Lifetime)
                Limit(ref seconds, ref reason, math.max(0f, projectile.RemainingLifetime), ProjectileEndReason.Lifetime);
            else
            {
                float remaining = flight.Mode == ProjectileFlightMode.TravelDistance
                    ? math.max(0f, flight.MaxTravelDistance - flight.Travelled) : math.max(0f, targetDistance);
                var arrival = flight.Mode == ProjectileFlightMode.TravelDistance
                    ? ProjectileEndReason.TravelDistance : ProjectileEndReason.ReachedTarget;
                if (remaining == 0f) Limit(ref seconds, ref reason, 0f, arrival);
                else if (speed > 0f) Limit(ref seconds, ref reason, remaining / speed, arrival);
            }
            return new ProjectileFlightStep { End = start + projectile.Direction * speed * seconds, Seconds = seconds, Reason = reason };
        }

        private static void Limit(ref float seconds, ref ProjectileEndReason reason, float limit, ProjectileEndReason candidate)
        {
            if (limit > seconds) return;
            seconds = limit;
            reason = candidate;
        }

        public static void Commit(ref ProjectileFlight flight, ref Projectile projectile, float2 start, in ProjectileFlightStep step)
        {
            flight.Travelled += math.distance(start, step.End);
            flight.Elapsed += step.Seconds;
            if (flight.Mode == ProjectileFlightMode.Lifetime)
                projectile.RemainingLifetime = math.max(0f, projectile.RemainingLifetime - step.Seconds);
            if (step.Reason != ProjectileEndReason.None && flight.End.Reason == ProjectileEndReason.None)
                flight.End = new ProjectileEndEvent { Reason = step.Reason, Position = step.End, Direction = projectile.Direction };
        }

        public static void BeginReturn(ref ProjectileFlight flight)
        {
            flight.Mode = ProjectileFlightMode.ReachTarget;
            flight.Travelled = 0f;
            flight.Elapsed = 0f;
            flight.End = default;
        }
    }
}
