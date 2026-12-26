using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    [UpdateBefore(typeof(EnemyMovementSystem))]
    public partial struct EarthWaveSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EarthWave>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            JobHandle.CombineDependencies(state.Dependency, gridSystem.BuildHandle).Complete();
            state.EntityManager.CompleteDependencyBeforeRW<Dead>();
            state.EntityManager.CompleteDependencyBeforeRW<Slow>();
            state.EntityManager.CompleteDependencyBeforeRW<DamageEvent>();
            state.EntityManager.CompleteDependencyBeforeRO<Health>();
            var grid = gridSystem.Grid.AsReadOnly();

            ComponentLookup<Health> healthLookup = SystemAPI.GetComponentLookup<Health>(true);
            BufferLookup<DamageEvent> damageLookup = SystemAPI.GetBufferLookup<DamageEvent>();
            ComponentLookup<Dead> deadLookup = SystemAPI.GetComponentLookup<Dead>();
            BufferLookup<Slow> slowLookup = SystemAPI.GetBufferLookup<Slow>();
            EntityCommandBuffer ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);

            float deltaTime = SystemAPI.Time.DeltaTime;
            state.EntityManager.CompleteDependencyBeforeRW<Stun>();
            var stun = SystemAPI.GetComponentLookup<Stun>();
            var resistance = SystemAPI.GetComponentLookup<ControlResistance>(true);
            var evolutions = SystemAPI.GetComponentLookup<EarthWaveEvolutionSnapshot>(true);
            var prefabTransforms = SystemAPI.GetComponentLookup<LocalTransform>(true);
            var walls = SystemAPI.GetComponentLookup<StoneWallSnapshot>(true);

            bool hasQueue = SystemAPI.TryGetSingletonEntity<PresentationEventQueueTag>(out var queue) && SystemAPI.HasBuffer<TectonicSplitVisualEvent>(queue);
            using NativeList<EnemySpatialEntry> targets = new(Allocator.Temp);

            foreach (var (transform,
                         projectile,
                         snapshot,
                         wave, flightRef,
                         entity)
                     in SystemAPI.Query<
                             RefRW<LocalTransform>,
                             RefRW<Projectile>,
                             RefRO<ProjectileModifierSnapshot>,
                             RefRO<EarthWave>, RefRW<ProjectileFlight>>()
                         .WithEntityAccess())
            {
                var flight = flightRef.ValueRO;
                if (flight.End.Reason != ProjectileEndReason.None) continue;
                var p = projectile.ValueRO;
                float2 direction = math.normalizesafe(p.Direction, new float2(1f, 0f));
                p.Direction = direction;
                float2 start = transform.ValueRO.Position.xy;
                var movement = ProjectileFlightUtility.Plan(flight, p, start, deltaTime);
                float2 end = movement.End;
                float halfWidth = wave.ValueRO.HalfWidth * snapshot.ValueRO.SizeMultiplier;
                float halfDepth = wave.ValueRO.HalfDepth * snapshot.ValueRO.SizeMultiplier;

                targets.Clear();
                SpatialQuery.CollectSweptEllipseHits(grid, start, end, direction, halfWidth, halfDepth, targets);
                DynamicBuffer<ProjectileHitHistory> history = SystemAPI.GetBuffer<ProjectileHitHistory>(entity);

                for (int i = 0; i < targets.Length; i++)
                {
                    Entity target = targets[i].Entity;

                    if (!deadLookup.HasComponent(target) || deadLookup.IsComponentEnabled(target))
                        continue;

                    if (DamageUtility.WasAlreadyHit(history, target))
                        continue;

                    if (!damageLookup.HasBuffer(target))
                        continue;

                    history.Add(new ProjectileHitHistory { Entity = target });

                    float damage = projectile.ValueRO.Damage * snapshot.ValueRO.DamageMultiplier;

                    DamageUtility.TryAddDamage(target, ref healthLookup, ref damageLookup, ref deadLookup, new DamageEvent
                        {
                            Source = projectile.ValueRO.Source,
                            Amount = damage,
                            Element = projectile.ValueRO.Element
                        });
                    
                    if (deadLookup.IsComponentEnabled(target))
                        continue;

                    if (evolutions.HasComponent(entity) && evolutions[entity].Petrification)
                    {
                        StunUtility.Apply(target, evolutions[entity].Settings.StunDuration * snapshot.ValueRO.DurationMultiplier, ref stun, resistance, StunVisualKind.Petrification);
                        continue;
                    }
                    if (!slowLookup.HasBuffer(target))
                        continue;

                    float slowAmount = wave.ValueRO.SlowAmount * snapshot.ValueRO.EffectStrengthMultiplier;
                    float slowDuration = wave.ValueRO.SlowDuration * snapshot.ValueRO.DurationMultiplier;
                    DynamicBuffer<Slow> slowEffects = slowLookup[target];
                    SlowUtility.ApplyOrRefresh(slowEffects, entity, math.clamp(slowAmount, 0f, SlowUtility.UPPER_BOUND), slowDuration);
                }

                float3 newPosition = transform.ValueRO.Position;
                newPosition.xy = end;
                transform.ValueRW.Position = newPosition;

                ProjectileFlightUtility.Commit(ref flight, ref p, start, movement);
                projectile.ValueRW = p;
                flightRef.ValueRW = flight;
                if (flight.End.Reason != ProjectileEndReason.None)
                {
                    if (flight.End.Reason == ProjectileEndReason.TravelDistance && walls.HasComponent(entity))
                    {
                        var settings = walls[entity];
                        Entity wall = ecb.CreateEntity();
                        ecb.AddComponent(wall, new StoneWall
                        {
                            Position = end,
                            Normal = direction,
                            HalfWidth = math.max(0.01f, halfWidth * settings.WidthMultiplier),
                            HalfThickness = math.max(0.005f, settings.Thickness * snapshot.ValueRO.SizeMultiplier * 0.5f),
                            Duration = settings.Duration,
                            RemainingDuration = settings.Duration
                        });
                    }
                    if (flight.End.Reason == ProjectileEndReason.TravelDistance && evolutions.HasComponent(entity))
                    {
                        var evolution = evolutions[entity];
                        if (!evolution.Petrification && !evolution.Secondary && prefabTransforms.HasComponent(evolution.Prefab))
                            {
                            EarthWaveEvolutionSpawnUtility.Split(ecb, evolution, prefabTransforms[evolution.Prefab], newPosition, p, snapshot.ValueRO, flight);
                            if (hasQueue)
                                ecb.AppendToBuffer(queue, new TectonicSplitVisualEvent { Position = end, Size = snapshot.ValueRO.SizeMultiplier });
                        }
                    }
                    ecb.DestroyEntity(entity);
                }
            }
        }
    }
}