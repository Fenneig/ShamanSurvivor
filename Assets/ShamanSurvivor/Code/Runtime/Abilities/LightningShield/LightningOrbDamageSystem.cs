using System;
using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct LightningOrbDamageSystem : ISystem
    {
        private const double TWO_PI = Math.PI * 2.0;
        private EntityQuery _visualEventsQuery;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<LightningOrb>();
            state.RequireForUpdate<LightningShieldDefinition>();
            _visualEventsQuery = state.GetEntityQuery(
                ComponentType.ReadOnly<PresentationEventQueueTag>(),
                ComponentType.ReadWrite<LightningShieldVisualEvent>());
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            JobHandle.CombineDependencies(state.Dependency, gridSystem.BuildHandle).Complete();
            state.EntityManager.CompleteDependencyBeforeRW<Dead>();
            state.EntityManager.CompleteDependencyBeforeRW<DamageEvent>();
            var grid = gridSystem.Grid.AsReadOnly();
            var settings = SystemAPI.GetSingleton<LightningShieldDefinition>();
            float dt = SystemAPI.Time.DeltaTime;
            DynamicBuffer<LightningShieldVisualEvent> events = default;
            
            if (_visualEventsQuery.CalculateEntityCount() == 1)
                events = state.EntityManager.GetBuffer<LightningShieldVisualEvent>(_visualEventsQuery.GetSingletonEntity());
            
            ComponentLookup<Health> healthLookup = SystemAPI.GetComponentLookup<Health>(true);
            BufferLookup<DamageEvent> damageLookup = SystemAPI.GetBufferLookup<DamageEvent>();
            ComponentLookup<Dead> deadLookup = SystemAPI.GetComponentLookup<Dead>();

            using NativeList<EnemySpatialEntry> targets = new(Allocator.Temp);

            using NativeList<EnemySpatialEntry> evolutionTargets = new(Allocator.Temp);

            foreach (var (orbRef, hits, evolutionRef) in SystemAPI.Query<RefRO<LightningOrb>, DynamicBuffer<LightningOrbHit>, RefRW<LightningOrbEvolutionState>>()
                         .WithAll<LightningOrbActive>())
            {
                LightningOrb orb = orbRef.ValueRO;
                var evolution = evolutionRef.ValueRO;
                LightningOrbEvolutionUtility.Initialize(ref evolution, orb.Evolution, settings);

                DynamicBuffer<LightningOrbHit> history = hits;

                for (int i = history.Length - 1; i >= 0; i--)
                {
                    if (orb.FromAngle - history[i].LastHitAngle >= TWO_PI || !healthLookup.HasComponent(history[i].Target))
                        history.RemoveAtSwapBack(i);
                }

                double angleDelta = orb.ToAngle - orb.FromAngle;

                int angleSteps = Math.Max(1, (int)Math.Ceiling(angleDelta / 0.15));
                float playerTravel = math.distance(orb.FromCenter, orb.ToCenter);
                int movementSteps = Math.Max(1, (int)Math.Ceiling(playerTravel / math.max(0.5f, orb.HitRadius)));
                int steps = Math.Max(angleSteps, movementSteps);

                for (int step = 0; step < steps; step++)
                {
                    float t0 = step / (float)steps;
                    float t1 = (step + 1) / (float)steps;

                    float2 start = GetPosition(orb, t0);
                    float2 end = GetPosition(orb, t1);

                    targets.Clear();
                    SpatialQuery.CollectSegmentHits(grid, start, end, orb.HitRadius, targets);

                    double hitAngle = orb.FromAngle + angleDelta * t1;

                    for (int i = 0; i < targets.Length; i++)
                    {
                        Entity target = targets[i].Entity;

                        if (!deadLookup.HasComponent(target) || WasHitRecently(history, target, hitAngle))
                            continue;

                        bool applied = DamageUtility.TryAddDamage(target, ref healthLookup, ref damageLookup, ref deadLookup,
                                new DamageEvent
                                {
                                    Source = orb.Owner,
                                    Amount = orb.Damage,
                                    Element = orb.Element
                                });

                        if (!applied)
                            continue;

                        history.Add(new LightningOrbHit
                        {
                            Target = target,
                            LastHitAngle = hitAngle
                        });

                        if (orb.Evolution == EvolutionId.LightningShield_ShieldOverload)
                            LightningOrbEvolutionUtility.OnContact(ref evolution, orb, end, settings, grid,
                                evolutionTargets, ref healthLookup, ref damageLookup, ref deadLookup, events);
                    }
                }

                if (orb.Evolution == EvolutionId.LightningShield_OrbitalDischarge)
                    LightningOrbEvolutionUtility.UpdateDischarge(ref evolution, orb, GetPosition(orb, 1f), dt,
                        settings, grid, evolutionTargets, ref healthLookup, ref damageLookup, ref deadLookup, events);

                evolutionRef.ValueRW = evolution;
            }
        }

        private float2 GetPosition(in LightningOrb orb, float t)
        {
            float2 center = math.lerp(orb.FromCenter, orb.ToCenter, t);
            double angle = orb.FromAngle + (orb.ToAngle - orb.FromAngle) * t + TWO_PI * orb.Slot / orb.OrbCount;

            return center + new float2((float)Math.Cos(angle), (float)Math.Sin(angle)) * orb.OrbitRadius;
        }

        private bool WasHitRecently(DynamicBuffer<LightningOrbHit> history, Entity target, double currentAngle)
        {
            for (int i = 0; i < history.Length; i++)
            {
                if (history[i].Target != target)
                    continue;

                return currentAngle - history[i].LastHitAngle < TWO_PI;
            }

            return false;
        }
    }
}