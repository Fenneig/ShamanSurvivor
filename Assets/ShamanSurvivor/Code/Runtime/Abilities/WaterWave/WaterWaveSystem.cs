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
            var visualLookup = SystemAPI.GetComponentLookup<ProjectileVisual>(true);
            var phaseLookup = SystemAPI.GetComponentLookup<WaterWaveEvolutionState>();
            var historyLookup = SystemAPI.GetBufferLookup<ProjectileHitHistory>();
            var displacementLookup = SystemAPI.GetComponentLookup<ForcedDisplacement>();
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
                var flight = flightRef.ValueRO;
                if (flight.End.Reason != ProjectileEndReason.None)
                    continue;

                var evolution = visualLookup.HasComponent(entity)
                    ? visualLookup[entity].Evolution : EvolutionId.None;
                bool hasState = phaseLookup.HasComponent(entity);
                var phase = hasState ? phaseLookup[entity] : default;
                var settings = hasState ? phase.Settings : WaterWaveEvolutionDefinition.Default;
                var modifiers = snapshot.ValueRO;
                var waveData = wave.ValueRO;
                float2 start = transform.ValueRO.Position.xy;
                if (!TryResolveDirection(state.EntityManager, ref p, phase, start, out float targetDistance))
                {
                    ecb.DestroyEntity(entity);
                    continue;
                }

                var movement = ProjectileFlightUtility.Plan(flight, p, start, deltaTime, targetDistance);
                bool split = evolution == EvolutionId.WaterWave_SplittingCurrent;
                transform.ValueRW.Scale = modifiers.SizeMultiplier;
                WaterWaveTargetUtility.Collect(grid, targets, ref phase, flight, p, waveData,
                    modifiers, settings, start, movement.End, split);
                projectile.ValueRW = p;
                phase.Elapsed += movement.Seconds;
                var history = historyLookup[entity];
                WaterWaveHitUtility.Apply(targets, history, entity, p, waveData, modifiers,
                    phase, settings, start, split, ref healthLookup, ref damageLookup,
                    ref deadLookup, ref displacementLookup, ref slowLookup);

                float3 position = transform.ValueRO.Position;
                position.xy = movement.End;
                transform.ValueRW.Position = position;
                ProjectileFlightUtility.Commit(ref flight, ref p, start, movement);
                projectile.ValueRW = p;
                if (flight.End.Reason != ProjectileEndReason.None)
                {
                    WaterWaveEndUtility.Handle(ecb, entity, evolution, ref phase, ref p,
                        ref flight, history, settings, modifiers, position);
                    projectile.ValueRW = p;
                }
                flightRef.ValueRW = flight;
                if (hasState) phaseLookup[entity] = phase;
            }
        }

        private static bool TryResolveDirection(EntityManager manager, ref Projectile p,
            in WaterWaveEvolutionState phase, float2 start, out float targetDistance)
        {
            targetDistance = 0f;
            if (!phase.Returning) return true;
            if (!manager.HasComponent<LocalTransform>(p.Source)) return false;
            float2 offset = manager.GetComponentData<LocalTransform>(p.Source).Position.xy - start;
            targetDistance = math.length(offset);
            p.Direction = math.normalizesafe(offset, p.Direction);
            return true;
        }
    }
}
