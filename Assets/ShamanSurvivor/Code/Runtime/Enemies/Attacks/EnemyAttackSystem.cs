using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(EnemyMovementSystem))]
    [UpdateBefore(typeof(ContactDamageSystem))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct EnemyAttackSystem : ISystem
    {
        private EntityQuery _wallQuery;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EnemyAttackState>();
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<RunTime>();
            state.RequireForUpdate<ArenaBounds>();
            _wallQuery = state.GetEntityQuery(ComponentType.ReadOnly<StoneWall>());
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            double now = SystemAPI.GetSingleton<RunTime>().Elapsed;
            var arena = SystemAPI.GetSingleton<ArenaBounds>();
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            float2 playerPosition = SystemAPI.GetComponent<LocalTransform>(player).Position.xy;
            float playerRadius = SystemAPI.GetComponent<HitRadius>(player).Value;
            var damage = SystemAPI.GetBuffer<DamageEvent>(player);
            var relocationLookup = SystemAPI.GetComponentLookup<EnemyRelocation>(true);
            var stunLookup = SystemAPI.GetComponentLookup<Stun>(true);
            var contactLookup = SystemAPI.GetComponentLookup<ContactDamage>();
            state.Dependency.Complete();
            using var walls = _wallQuery.ToComponentDataArray<StoneWall>(Allocator.Temp);

            foreach (var (transform, body, attack, definitions, entity) in
                     SystemAPI.Query<RefRW<LocalTransform>, RefRO<HitRadius>, RefRW<EnemyAttackState>, DynamicBuffer<EnemyAttackDefinition>>()
                         .WithAll<EnemyTag>().WithNone<Dead>().WithEntityAccess())
            {
                ref var current = ref attack.ValueRW;
                current.BlockContactThisFrame = false;
                float2 position = transform.ValueRO.Position.xy;
                float bodyRadius = math.max(0f, body.ValueRO.Value);
                if (relocationLookup.HasComponent(entity))
                {
                    double relocated = relocationLookup[entity].LastRelocatedTime;
                    if (relocated != current.LastSeenRelocationTime)
                    {
                        current.LastSeenRelocationTime = relocated;
                        if (current.Phase != EnemyAttackPhase.Idle)
                            EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                        continue;
                    }
                }
                if (current.Phase == EnemyAttackPhase.Idle)
                {
                    if (!StunUtility.IsActive(entity, stunLookup))
                        EnemyAttackLifecycleUtility.TryStart(ref current, definitions, position, playerPosition, bodyRadius, now, arena, walls);
                    continue;
                }
                if (current.Index < 0 || current.Index >= definitions.Length)
                {
                    EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                    continue;
                }
                var definition = definitions[current.Index];
                if ((current.Phase == EnemyAttackPhase.Windup || current.Phase == EnemyAttackPhase.Active) &&
                    EnemyAttackLifecycleUtility.PathInvalid(current, position))
                {
                    // The advertised line is no longer valid after actual external displacement.
                    current.BlockContactThisFrame = current.Phase == EnemyAttackPhase.Active;
                    EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                    continue;
                }
                switch (current.Phase)
                {
                    case EnemyAttackPhase.Windup:
                        current.PathLength = EnemyDashUtility.ClipDistance(position, current.Direction, current.PathLength, bodyRadius, arena, walls);
                        if (current.PathLength <= 0.001f)
                        {
                            EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                            break;
                        }
                        current.Remaining -= dt;
                        if (current.Remaining <= 0f)
                        {
                            current.Phase = EnemyAttackPhase.Active;
                            current.Remaining = definition.ActiveDuration;
                            current.BlockContactThisFrame = true;
                        }
                        break;
                    case EnemyAttackPhase.Active:
                        current.BlockContactThisFrame = true;
                        float timeStep = math.min(dt, math.max(0f, current.Remaining));
                        float remainingDistance = math.max(0f, current.PathLength - current.Travelled);
                        float requested = math.min(remainingDistance, current.PathLength * timeStep / definition.ActiveDuration);
                        // A wall created during the dash can shorten, never extend, the marked path.
                        float available = EnemyDashUtility.ClipDistance(position, current.Direction, remainingDistance, bodyRadius, arena, walls);
                        current.PathLength = current.Travelled + available;
                        float step = math.min(requested, available);
                        float2 end = position + current.Direction * step;
                        if (step > 0f)
                        {
                            float3 next = transform.ValueRO.Position;
                            next.xy = end;
                            transform.ValueRW.Position = next;
                            current.Travelled += step;
                            if (!current.HitPlayer && EnemyDashUtility.HitsPlayer(position, end, current.HitRadius, playerPosition, playerRadius))
                            {
                                current.HitPlayer = true;
                                if (definition.Damage > 0f)
                                {
                                    damage.Add(new DamageEvent { Source = entity, Amount = definition.Damage, Element = DamageElement.Physical });
                                    if (contactLookup.HasComponent(entity))
                                    {
                                        var contact = contactLookup[entity];
                                        contact.CooldownRemaining = math.max(contact.CooldownRemaining, contact.Interval + dt);
                                        contactLookup[entity] = contact;
                                    }
                                }
                            }
                        }
                        current.Remaining -= timeStep;
                        if (current.Remaining <= 0f || step < requested - 0.00001f || current.Travelled >= current.PathLength - 0.00001f)
                            EnemyAttackLifecycleUtility.Recover(ref current, definitions, definition, now);
                        break;
                    case EnemyAttackPhase.Recovery:
                        current.Remaining -= dt;
                        if (current.Remaining <= 0f)
                            EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                        break;
                }
            }
        }
    }
}
