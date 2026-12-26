using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct WaterWaveSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        public void OnUpdate(ref SystemState state)
        {
            state.Dependency.Complete();
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);

            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);

            ComponentLookup<Dead> deadLookup = SystemAPI.GetComponentLookup<Dead>();
            ComponentLookup<Health> healthLookup = SystemAPI.GetComponentLookup<Health>(true);
            BufferLookup<DamageEvent> damageLookup = SystemAPI.GetBufferLookup<DamageEvent>();
            
            
            var slowLookup = SystemAPI.GetBufferLookup<Slow>();
            gridSystem.BuildHandle.Complete();

            var grid = gridSystem.Grid.AsReadOnly();
            float deltaTime = SystemAPI.Time.DeltaTime;

            using NativeList<EnemySpatialEntry> targets = new(Allocator.Temp);

            foreach (var (transform,
                         projectile,
                         wave,
                         snapshot, flightRef,
                         entity) in SystemAPI.Query<
                             RefRW<LocalTransform>,
                             RefRW<Projectile>,
                             RefRO<WaterWave>,
                             RefRO<ProjectileModifierSnapshot>, RefRW<ProjectileFlight>>()
                         .WithAll<PiercingProjectile>()
                         .WithEntityAccess())
            {
                var p = projectile.ValueRO;
                var modifiers = snapshot.ValueRO;
                var evolution = SystemAPI.HasComponent<ProjectileVisual>(entity)
                    ? SystemAPI.GetComponent<ProjectileVisual>(entity).Evolution : EvolutionId.None;
                bool hasState = SystemAPI.HasComponent<WaterWaveEvolutionState>(entity);
                var phase = hasState ? SystemAPI.GetComponent<WaterWaveEvolutionState>(entity) : default;
                var settings = hasState ? phase.Settings : WaterWaveEvolutionDefinition.Default;
                float2 start = transform.ValueRO.Position.xy;
                var flight = flightRef.ValueRO;
                if (flight.End.Reason != ProjectileEndReason.None) continue;
                float targetDistance = 0f;
                if (phase.Returning)
                {
                    if (!SystemAPI.HasComponent<LocalTransform>(p.Source)) { ecb.DestroyEntity(entity); continue; }
                    float2 offset = SystemAPI.GetComponent<LocalTransform>(p.Source).Position.xy - start;
                    targetDistance = math.length(offset);
                    p.Direction = math.normalizesafe(offset, p.Direction);
                }
                var movement = ProjectileFlightUtility.Plan(flight, p, start, deltaTime, targetDistance);
                float step = movement.Seconds;
                float2 end = movement.End;
                targets.Clear();
                transform.ValueRW.Scale = modifiers.SizeMultiplier;
                bool split = evolution == EvolutionId.WaterWave_SplittingCurrent;
                if (split)
                {
                    if (!phase.SplitInitialized)
                    {
                        phase.SplitOrigin = start;
                        phase.SplitInitialized = true;
                    }
                    float oldDistance = flight.Travelled;
                    float newDistance = oldDistance + math.distance(start, end);
                    float oldWidth = WaterWaveSplitUtility.HalfWidth(wave.ValueRO.HalfWidth,
                        oldDistance, flight.MaxTravelDistance, modifiers.SizeMultiplier, settings);
                    phase.SplitHalfWidth = WaterWaveSplitUtility.HalfWidth(wave.ValueRO.HalfWidth,
                        newDistance, flight.MaxTravelDistance, modifiers.SizeMultiplier, settings);
                    WaterWaveSplitUtility.Collect(grid, start, end, p.Direction,
                        oldWidth, phase.SplitHalfWidth, wave.ValueRO.HalfDepth * modifiers.SizeMultiplier,
                        settings.SplitOpeningAngle, phase.SplitOrigin, targets);
                }
                else
                    SpatialQuery.CollectSweptEllipseHits(grid, start, end, p.Direction,
                        wave.ValueRO.HalfWidth * modifiers.SizeMultiplier, wave.ValueRO.HalfDepth * modifiers.SizeMultiplier, targets);
                projectile.ValueRW = p;
                phase.Elapsed += step;
                DynamicBuffer<ProjectileHitHistory> history = SystemAPI.GetBuffer<ProjectileHitHistory>(entity);

                for (int i = 0; i < targets.Length; i++)
                {
                    EnemySpatialEntry target = targets[i];

                    if (DamageUtility.WasAlreadyHit(history, target.Entity))
                        continue;

                    if (!SystemAPI.HasBuffer<DamageEvent>(target.Entity))
                        continue;

                    history.Add(new ProjectileHitHistory { Entity = target.Entity });

                    float damage = p.Damage * modifiers.DamageMultiplier;
                    if (split) damage *= settings.SplitDamageMultiplier;
                    if (phase.Returning) damage *= settings.ReturnDamageMultiplier;

                    bool applied = DamageUtility.TryAddDamage(target.Entity, ref healthLookup, ref damageLookup, ref deadLookup,
                        new DamageEvent
                        {
                            Source = projectile.ValueRO.Source,
                            Amount = damage,
                            Element = projectile.ValueRO.Element
                        });

                    if (applied && !phase.Returning && SystemAPI.HasComponent<ForcedDisplacement>(target.Entity))
                    {
                        float effectiveKnockback = wave.ValueRO.KnockbackDistance * snapshot.ValueRO.EffectStrengthMultiplier;
                        
                        ForcedDisplacement displacement = SystemAPI.GetComponent<ForcedDisplacement>(target.Entity);

                        displacement.Direction = p.Direction;
                        
                        if (split)
                        {
                            effectiveKnockback *= settings.SplitKnockbackDistanceMultiplier;
                            float2 side = new float2(-p.Direction.y, p.Direction.x);
                            float lateral = math.dot(target.Position - start, side);
                            float sign = math.abs(lateral) <= 0.0001f
                                ? ((target.Entity.Index & 1) == 0 ? 1f : -1f)
                                : math.sign(lateral);
                            float slope = WaterWaveSplitUtility.Slope(settings.SplitOpeningAngle);
                            displacement.Direction = math.normalizesafe(side * sign - p.Direction * slope, p.Direction);
                        }
                        
                        displacement.RemainingDistance = effectiveKnockback;
                        displacement.Speed = wave.ValueRO.KnockbackSpeed * (split ? settings.SplitKnockbackSpeedMultiplier : 1f);
                        
                        SystemAPI.SetComponent(target.Entity, displacement);
                        if (split && settings.SplitSlowAmount > 0f && settings.SplitSlowDuration > 0f && slowLookup.HasBuffer(target.Entity))
                            SlowUtility.ApplyOrRefresh(slowLookup[target.Entity], entity,
                                math.clamp(settings.SplitSlowAmount * modifiers.EffectStrengthMultiplier, 0f, SlowUtility.UPPER_BOUND),
                                settings.SplitSlowDuration * modifiers.DurationMultiplier);
                    }
                }

                float3 position = transform.ValueRO.Position;
                position.xy = end;
                transform.ValueRW.Position = position;
                ProjectileFlightUtility.Commit(ref flight, ref p, start, movement);
                projectile.ValueRW = p;
                if (flight.End.Reason != ProjectileEndReason.None)
                {
                    if (evolution == EvolutionId.WaterWave_ReturnWave && !phase.Returning && flight.End.Reason == ProjectileEndReason.TravelDistance)
                    {
                        phase.Returning = true;
                        p.Speed *= settings.ReturnSpeedMultiplier;
                        projectile.ValueRW = p;
                        ProjectileFlightUtility.BeginReturn(ref flight);
                        history.Clear();
                    }
                    else
                    {
                        if (evolution == EvolutionId.WaterWave_Whirlpool && flight.End.Reason == ProjectileEndReason.TravelDistance)
                        {
                            Entity zone = ecb.CreateEntity();
                            ecb.AddComponent(zone, LocalTransform.FromPosition(position));
                            ecb.AddComponent(zone, new WaterWhirlpool
                            {
                                Radius = settings.WhirlpoolRadius * modifiers.SizeMultiplier,
                                Remaining = settings.WhirlpoolDuration * modifiers.DurationMultiplier,
                                PullSpeed = settings.WhirlpoolPullSpeed * modifiers.EffectStrengthMultiplier,
                                Source = p.Source, Element = p.Element,
                                Damage = p.Damage * modifiers.DamageMultiplier * settings.WhirlpoolDamageMultiplier,
                                DamageInterval = settings.WhirlpoolDamageInterval
                            });
                        }
                        ecb.DestroyEntity(entity);
                    }
                }
                flightRef.ValueRW = flight;
                if (hasState) SystemAPI.SetComponent(entity, phase);
            }
        }
    }
}
