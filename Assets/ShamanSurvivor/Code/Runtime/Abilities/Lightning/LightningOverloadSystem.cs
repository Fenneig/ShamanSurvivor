using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct LightningOverloadSystem : ISystem
    {
        private EntityQuery _eventsQuery;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<LightningOverloadSnapshot>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            _eventsQuery = LightningCombatContext.CreateEventsQuery(ref state);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var combat = LightningCombatContext.Create(ref state, _eventsQuery);
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            using var targets = new NativeList<EnemySpatialEntry>(Allocator.Temp);

            foreach (var (projectile, hit, snapshot, overload, entity) in
                     SystemAPI.Query<RefRO<Projectile>, RefRO<ProjectileHitEvent>,
                         RefRO<ProjectileModifierSnapshot>, RefRO<LightningOverloadSnapshot>>()
                     .WithNone<PiercingProjectile>().WithEntityAccess())
            {
                if (ApplyImpact(projectile.ValueRO, hit.ValueRO, snapshot.ValueRO,
                        overload.ValueRO, targets, ref combat))
                    ecb.DestroyEntity(entity);
                else
                    ecb.RemoveComponent<ProjectileHitEvent>(entity);
            }
        }

        private static bool ApplyImpact(in Projectile projectile, in ProjectileHitEvent hit,
            in ProjectileModifierSnapshot snapshot, in LightningOverloadSnapshot overload,
            NativeList<EnemySpatialEntry> targets, ref LightningCombatContext combat)
        {
            float damage = projectile.Damage * snapshot.DamageMultiplier;
            // Preserve the regular projectile rule: if the primary target is already dead, resume flight.
            if (!combat.TryDamage(hit.Target, projectile, damage))
                return false;

            float blastDamage = damage * overload.DamageMultiplier;
            // The surviving primary target receives the bonus once, even for large enemy colliders.
            combat.TryDamage(hit.Target, projectile, blastDamage);
            SpatialQuery.CollectInRadius(combat.Grid, hit.Position, overload.Radius, targets);
            foreach (EnemySpatialEntry entry in targets)
            {
                if (entry.Entity != hit.Target)
                    combat.TryDamage(entry.Entity, projectile, blastDamage);
            }

            combat.Emit(LightningImpactVisualKind.Overload, hit.Position, overload.Radius);
            return true;
        }
    }
}
