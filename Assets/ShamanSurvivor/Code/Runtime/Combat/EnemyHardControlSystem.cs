using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(EarthWaveSystem))]
    [UpdateAfter(typeof(WaterWaveSystem))]
    [UpdateAfter(typeof(WaterWhirlpoolSystem))]
    [UpdateAfter(typeof(TidalAuraSystem))]
    [UpdateAfter(typeof(EarthquakeZoneSystem))]
    [UpdateBefore(typeof(ForcedDisplacementSystem))]
    [UpdateBefore(typeof(EnemyMovementSystem))]
    public partial struct EnemyHardControlSystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<ControlDiminishingReturns>();

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            state.Dependency.Complete();
            var resistanceLookup = SystemAPI.GetComponentLookup<ControlResistance>(true);
            var attackLookup = SystemAPI.GetComponentLookup<EnemyAttackState>(true);
            var definitionsLookup = SystemAPI.GetBufferLookup<EnemyAttackDefinition>(true);
            foreach (var (dr, stun, displacement, requests, entity) in SystemAPI.Query<RefRW<ControlDiminishingReturns>,
                         RefRW<Stun>, RefRW<ForcedDisplacement>, DynamicBuffer<HardControlRequest>>()
                         .WithAll<EnemyTag>().WithNone<Dead>().WithEntityAccess())
            {
                ref var control = ref dr.ValueRW;
                ref var petrification = ref stun.ValueRW;
                ref var forced = ref displacement.ValueRW;
                bool underControl = petrification.RemainingDuration > 0f ||
                    (forced.RemainingDistance > 0f && forced.Speed > 0f);
                bool protectedAttack = false;
                if (attackLookup.HasComponent(entity) && definitionsLookup.HasBuffer(entity))
                {
                    var attack = attackLookup[entity];
                    var definitions = definitionsLookup[entity];
                    protectedAttack = EnemyAttackStateUtility.OccupiesSlot(attack.Phase) &&
                        attack.Index >= 0 && attack.Index < definitions.Length && !definitions[attack.Index].Interruptible;
                }
                float resistance = StunUtility.GetResistance(entity, resistanceLookup);
                bool canReceive = !protectedAttack && resistance < 1f;
                HardControlUtility.Advance(ref control, dt, canReceive && (underControl || requests.Length > 0));
                if (HardControlUtility.IsImmune(control) || protectedAttack || resistance >= 1f)
                {
                    petrification = default;
                    forced = default;
                    requests.Clear();
                    continue;
                }
                HardControlRequest pull = default;
                float pullDuration = 0f;
                bool reachedImmunity = false;
                for (int i = 0; i < requests.Length; i++)
                {
                    var request = requests[i];
                    if (request.Kind == HardControlKind.Pull)
                    {
                        pullDuration = math.max(pullDuration, request.Duration);
                        if (request.Distance >= pull.Distance) pull = request;
                        continue;
                    }
                    if (Apply(request, resistance, ref control, ref petrification, ref forced, control.InstantGain))
                    {
                        reachedImmunity = true;
                        break;
                    }
                }
                if (!reachedImmunity && pullDuration > 0f)
                    reachedImmunity = Apply(pull, resistance, ref control, ref petrification, ref forced,
                        control.ContinuousGainPerSecond * math.min(dt, pullDuration));
                if (reachedImmunity)
                {
                    petrification = default;
                    forced = default;
                }
                requests.Clear();
            }
        }

        private static bool Apply(in HardControlRequest request, float resistance,
            ref ControlDiminishingReturns control, ref Stun stun, ref ForcedDisplacement forced, float gain)
        {
            float effectiveness = HardControlUtility.Effectiveness(resistance, control);
            if (effectiveness <= 0f) return false;
            float dynamicResistance = control.Enabled ? control.Value : 0f;
            if (HardControlUtility.Accumulate(ref control, gain)) return true;
            if (request.Kind == HardControlKind.Petrification)
            {
                float duration = request.Duration * effectiveness;
                if (duration <= 0f) return false;
                stun.RemainingDuration = math.max(stun.RemainingDuration, duration);
                stun.VisualKind = StunVisualKind.Petrification;
            }
            else
            {
                forced = new ForcedDisplacement { Direction = request.Direction, RemainingDistance = request.Distance,
                    Speed = request.Speed, DynamicResistance = dynamicResistance };
            }
            control.AppliedThisFrame = true;
            return false;
        }
    }
}
