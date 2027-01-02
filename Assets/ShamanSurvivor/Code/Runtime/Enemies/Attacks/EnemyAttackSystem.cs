using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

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
        private Random _random;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EnemyAttackState>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<RunTime>();
            state.RequireForUpdate<RunRandomSeed>();
            state.RequireForUpdate<ArenaBounds>();
            state.RequireForUpdate<LevelPhaseState>();
            state.RequireForUpdate<LevelPhase>();
            _wallQuery = state.GetEntityQuery(ComponentType.ReadOnly<StoneWall>());
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            double now = SystemAPI.GetSingleton<RunTime>().Elapsed;
            var arena = SystemAPI.GetSingleton<ArenaBounds>();
            var phaseState = SystemAPI.GetSingleton<LevelPhaseState>();
            var phases = SystemAPI.GetSingletonBuffer<LevelPhase>(true);
            int budget = phaseState.Index >= 0 && phaseState.Index < phases.Length
                ? math.max(0, phases[phaseState.Index].AttackBudget) : 0;
            if (_random.state == 0)
                _random = new Random(RunRandomUtility.Derive(SystemAPI.GetSingleton<RunRandomSeed>().Value, RunRandomUtility.EnemyAttackStream));

            state.Dependency.Complete();
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            float2 playerPosition = SystemAPI.GetComponent<LocalTransform>(player).Position.xy;
            float playerRadius = SystemAPI.GetComponent<HitRadius>(player).Value;
            var damage = SystemAPI.GetBuffer<DamageEvent>(player);
            var relocationLookup = SystemAPI.GetComponentLookup<EnemyRelocation>(true);
            var stunLookup = SystemAPI.GetComponentLookup<Stun>(true);
            var controlLookup = SystemAPI.GetComponentLookup<ControlDiminishingReturns>(true);
            var displacementLookup = SystemAPI.GetComponentLookup<ForcedDisplacement>(true);
            var contactLookup = SystemAPI.GetComponentLookup<ContactDamage>();
            var bossLookup = SystemAPI.GetComponentLookup<FinalBossTag>(true);
            using var walls = _wallQuery.ToComponentDataArray<StoneWall>(Allocator.Temp);

            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            int occupied = 0;
            foreach (var (transform, body, health, attack, definitions, entity) in
                     SystemAPI.Query<RefRW<LocalTransform>, RefRO<HitRadius>, RefRO<Health>, RefRW<EnemyAttackState>, DynamicBuffer<EnemyAttackDefinition>>()
                         .WithAll<EnemyTag>().WithNone<Dead>().WithEntityAccess())
            {
                ref var current = ref attack.ValueRW;
                current.BlockContactThisFrame = false;
                current.BlockStartThisFrame = current.Phase != EnemyAttackPhase.Idle;
                if (health.ValueRO.Current <= 0f) continue;
                if (relocationLookup.HasComponent(entity))
                {
                    double relocated = relocationLookup[entity].LastRelocatedTime;
                    if (relocated != current.LastSeenRelocationTime)
                    {
                        current.LastSeenRelocationTime = relocated;
                        current.BlockStartThisFrame = true;
                        if (current.Phase != EnemyAttackPhase.Idle)
                            EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                        continue;
                    }
                }
                bool controlled = controlLookup.HasComponent(entity) && controlLookup[entity].AppliedThisFrame;
                if (controlled)
                {
                    current.BlockStartThisFrame = true;
                    if (EnemyAttackStateUtility.OccupiesSlot(current.Phase) &&
                        current.Index >= 0 && current.Index < definitions.Length && definitions[current.Index].Interruptible)
                    {
                        current.BlockContactThisFrame = current.Phase == EnemyAttackPhase.Active;
                        EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                        continue;
                    }
                }
                if (current.Phase != EnemyAttackPhase.Idle)
                    EnemyAttackExecutionUtility.Advance(entity, ref current, ref transform.ValueRW, definitions,
                        math.max(0f, body.ValueRO.Value), playerPosition, playerRadius, dt, now, arena, walls, damage, ref contactLookup, ecb);
                if (!bossLookup.HasComponent(entity) && EnemyAttackStateUtility.OccupiesSlot(current.Phase)) occupied++;
            }

            foreach (var (transform, body, health, attack, definitions, entity) in
                     SystemAPI.Query<RefRO<LocalTransform>, RefRO<HitRadius>, RefRO<Health>, RefRW<EnemyAttackState>, DynamicBuffer<EnemyAttackDefinition>>()
                         .WithAll<EnemyTag>().WithNone<Dead>().WithEntityAccess())
            {
                bool isBoss = bossLookup.HasComponent(entity);
                if (!isBoss && occupied >= budget) continue;
                ref var current = ref attack.ValueRW;
                if (health.ValueRO.Current <= 0f || current.Phase != EnemyAttackPhase.Idle ||
                    current.BlockStartThisFrame || StunUtility.IsActive(entity, stunLookup) ||
                    HardControlUtility.HasDisplacement(entity, displacementLookup)) continue;
                float2 position = transform.ValueRO.Position.xy;
                if (!EnemyAttackSelectionUtility.TrySelect(definitions, position, playerPosition,
                    math.max(0f, body.ValueRO.Value), now, arena, walls, ref _random,
                    out int index, out float2 direction, out float pathLength)) continue;
                EnemyAttackLifecycleUtility.Start(ref current, definitions[index], index, position, direction, pathLength, playerPosition);
                if (!isBoss) occupied++;
            }
        }
    }
}
