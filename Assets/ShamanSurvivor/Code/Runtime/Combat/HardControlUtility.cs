using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class HardControlUtility
    {
        public static void QueueDisplacement(DynamicBuffer<HardControlRequest> requests, float2 direction, float distance, float speed)
        {
            if (distance <= 0f || speed <= 0f || math.lengthsq(direction) <= 0f) return;
            requests.Add(new HardControlRequest { Kind = HardControlKind.Displacement,
                Direction = math.normalizesafe(direction), Distance = distance, Speed = speed });
        }

        public static void QueuePull(DynamicBuffer<HardControlRequest> requests, float2 direction, float distance, float speed, float duration)
        {
            if (distance <= 0f || speed <= 0f || duration <= 0f || math.lengthsq(direction) <= 0f) return;
            requests.Add(new HardControlRequest { Kind = HardControlKind.Pull,
                Direction = math.normalizesafe(direction), Distance = distance, Speed = speed, Duration = duration });
        }

        public static void QueuePetrification(DynamicBuffer<HardControlRequest> requests, float duration)
        {
            if (duration > 0f) requests.Add(new HardControlRequest { Kind = HardControlKind.Petrification, Duration = duration });
        }

        public static bool HasDisplacement(Entity entity, ComponentLookup<ForcedDisplacement> lookup)
            => lookup.HasComponent(entity) && lookup[entity].RemainingDistance > 0f && lookup[entity].Speed > 0f;

        public static bool IsImmune(in ControlDiminishingReturns dr)
            => dr.Enabled && (dr.ImmunityRemaining > 0f || dr.Value >= 1f);

        public static float Effectiveness(float resistance, in ControlDiminishingReturns dr)
            => (1f - math.saturate(resistance)) * (1f - (dr.Enabled ? math.saturate(dr.Value) : 0f));

        public static void Advance(ref ControlDiminishingReturns dr, float dt, bool underControl)
        {
            dr.AppliedThisFrame = false;
            if (!dr.Enabled)
            {
                dr.Value = 0f;
                dr.DelayRemaining = 0f;
                dr.ImmunityRemaining = 0f;
                dr.Recovering = false;
                return;
            }
            if (dr.ImmunityRemaining > 0f)
            {
                float consumed = math.min(dt, dr.ImmunityRemaining);
                dr.ImmunityRemaining -= consumed;
                dt -= consumed;
                if (dr.ImmunityRemaining > 0f) return;
                dr.Recovering = true;
            }
            if (dr.Recovering)
            {
                dr.Value = math.max(0f, dr.Value - dt / dr.RecoveryDuration);
                if (dr.Value <= 0f) dr.Recovering = false;
                return;
            }
            if (underControl)
            {
                dr.DelayRemaining = dr.RecoveryDelay;
                return;
            }
            float delay = math.min(dt, dr.DelayRemaining);
            dr.DelayRemaining -= delay;
            dr.Value = math.max(0f, dr.Value - (dt - delay) / dr.RecoveryDuration);
        }

        public static bool Accumulate(ref ControlDiminishingReturns dr, float gain)
        {
            if (!dr.Enabled || dr.Recovering) return false;
            dr.DelayRemaining = dr.RecoveryDelay;
            dr.Value = math.saturate(dr.Value + math.max(0f, gain));
            if (dr.Value < 0.999999f) return false;
            dr.Value = 1f;
            dr.ImmunityRemaining = dr.ImmunityDuration;
            dr.Recovering = dr.ImmunityDuration <= 0f;
            return true;
        }
    }
}
