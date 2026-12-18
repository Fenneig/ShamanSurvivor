using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct LightningPiercingSystem : ISystem
    {
        private EntityQuery _eventsQuery;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<LightningPiercingTag>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            _eventsQuery = LightningCombatContext.CreateEventsQuery(ref state);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var combat = LightningCombatContext.Create(ref state, _eventsQuery);
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            float dt = SystemAPI.Time.DeltaTime;
            using var targets = new NativeList<EnemySpatialEntry>(Allocator.Temp);

            foreach (var (transform, projectile, body, snapshot, history, entity) in
                     SystemAPI.Query<RefRW<LocalTransform>, RefRW<Projectile>, RefRO<ProjectileBody>,
                         RefRO<ProjectileModifierSnapshot>, DynamicBuffer<ProjectileHitHistory>>()
                     .WithAll<LightningPiercingTag, PiercingProjectile>().WithEntityAccess())
            {
                bool expired = Advance(ref transform.ValueRW, ref projectile.ValueRW,
                    body.ValueRO, snapshot.ValueRO, history, dt, targets, ref combat);
                if (expired)
                    ecb.DestroyEntity(entity);
            }
        }

        private static bool Advance(ref LocalTransform transform, ref Projectile projectile,
            in ProjectileBody body, in ProjectileModifierSnapshot snapshot,
            DynamicBuffer<ProjectileHitHistory> history, float dt, NativeList<EnemySpatialEntry> targets,
            ref LightningCombatContext combat)
        {
            float step = math.min(math.max(0f, dt), math.max(0f, projectile.RemainingLifetime));
            if (step <= 0f)
                return projectile.RemainingLifetime <= 0f;

            float2 start = transform.Position.xy;
            float2 direction = math.normalizesafe(projectile.Direction, new float2(1f, 0f));
            float2 end = start + direction * projectile.Speed * step;
            SpatialQuery.CollectSegmentHits(combat.Grid, start, end, body.HitRadius, targets);
            ApplyHits(projectile, snapshot.DamageMultiplier, history, targets, ref combat);

            transform.Position = new float3(end, transform.Position.z);
            projectile.RemainingLifetime -= step;
            return projectile.RemainingLifetime <= 0f;
        }

        private static void ApplyHits(in Projectile projectile, float multiplier,
            DynamicBuffer<ProjectileHitHistory> history, NativeList<EnemySpatialEntry> targets,
            ref LightningCombatContext combat)
        {
            float damage = projectile.Damage * multiplier;
            foreach (EnemySpatialEntry entry in targets)
            {
                if (DamageUtility.WasAlreadyHit(history, entry.Entity))
                    continue;
                if (!combat.TryDamage(entry.Entity, projectile, damage))
                    continue;

                history.Add(new ProjectileHitHistory { Entity = entry.Entity });
                combat.Emit(LightningImpactVisualKind.PiercingHit, entry.Position, math.max(0.15f, entry.Radius));
            }
        }
    }
}
