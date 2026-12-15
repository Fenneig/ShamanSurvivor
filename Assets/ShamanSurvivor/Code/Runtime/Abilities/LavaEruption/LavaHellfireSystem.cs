using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(LavaImpactSystem))]
    [UpdateAfter(typeof(ContactDamageSystem))]
    [UpdateAfter(typeof(EarthWaveSystem))]
    [UpdateAfter(typeof(EarthquakeZoneSystem))]
    [UpdateAfter(typeof(WaterWaveSystem))]
    [UpdateAfter(typeof(LightningOrbDamageSystem))]
    [UpdateAfter(typeof(TidalAuraSystem))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct LavaHellfireSystem : ISystem
    {
        private EntityQuery _eventsQuery;
        private EntityQuery _deadQuery;
        private NativeParallelHashSet<Entity> _processed;
        private Entity _owner;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<AbilityCatalogTag>();
            _eventsQuery = LavaBlastUtility.CreateEventsQuery(ref state);
            _deadQuery = state.GetEntityQuery(ComponentType.ReadOnly<EnemyTag>(),
                ComponentType.ReadOnly<Dead>(), ComponentType.ReadOnly<Burning>(),
                ComponentType.ReadOnly<LocalTransform>());
            _processed = new NativeParallelHashSet<Entity>(128, Allocator.Persistent);
        }

        public void OnDestroy(ref SystemState state)
        {
            if (_processed.IsCreated)
                _processed.Dispose();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            state.Dependency.Complete();
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            Entity catalog = SystemAPI.GetSingletonEntity<AbilityCatalogTag>();
            EntityManager em = state.EntityManager;
            if (!IsActive(em, player))
            {
                _processed.Clear();
                _owner = Entity.Null;
                return;
            }
            if (_owner != player)
            {
                _processed.Clear();
                _owner = player;
            }
            if (!TryBuildBlast(em, player, catalog, out var blast))
                return;

            var damage = LavaDamageContext.Create(ref state);
            PruneProcessed(damage.Dead);
            using var queue = new NativeList<Entity>(Allocator.Temp);
            CollectDeaths(queue, damage.Burning);
            if (queue.Length == 0)
                return;

            var gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref var gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            gridSystem.BuildHandle.Complete();
            var grid = gridSystem.Grid.AsReadOnly();
            var transforms = SystemAPI.GetComponentLookup<LocalTransform>(true);
            var enemies = SystemAPI.GetComponentLookup<EnemyTag>(true);
            var events = LavaBlastUtility.GetEvents(em, _eventsQuery);
            ProcessQueue(queue, blast, grid, transforms, enemies, ref damage, events);
        }

        private static bool IsActive(EntityManager em, Entity player)
        {
            return em.HasBuffer<EvolvedAbility>(player) &&
                   AbilityEvolutionUtility.GetEvolution(em.GetBuffer<EvolvedAbility>(player, true), AbilityId.LavaEruption)
                   == EvolutionId.LavaEruption_Hellfire;
        }

        private static bool TryBuildBlast(EntityManager em, Entity player, Entity catalog, out LavaBlast blast)
        {
            blast = default;
            if (!em.HasBuffer<AbilityDefinition>(catalog) ||
                !em.HasBuffer<ProjectileAbilityDefinition>(catalog) || !em.HasBuffer<UpgradeProgress>(player))
                return false;

            var definitions = em.GetBuffer<AbilityDefinition>(catalog, true);
            var projectiles = em.GetBuffer<ProjectileAbilityDefinition>(catalog, true);
            if (!TryFindAbility(definitions, out var ability) || !TryFindImpact(em, projectiles, out var impact))
                return false;

            var upgrades = em.GetBuffer<UpgradeProgress>(player, true);
            var snapshot = new ProjectileModifierSnapshot
            {
                DamageMultiplier = 1f + UpgradeProgressUtility.GetBonus(upgrades, AbilityId.LavaEruption, UpgradeKey.Damage),
                SizeMultiplier = 1f + UpgradeProgressUtility.GetBonus(upgrades, AbilityId.LavaEruption, UpgradeKey.Size),
                DurationMultiplier = 1f + UpgradeProgressUtility.GetBonus(upgrades, AbilityId.LavaEruption, UpgradeKey.Duration)
            };
            var projectile = new Projectile { Source = player, Damage = ability.Damage, Element = ability.DamageElement };
            var settings = em.HasComponent<LavaEvolutionDefinition>(catalog)
                ? em.GetComponentData<LavaEvolutionDefinition>(catalog) : LavaEvolutionDefinition.Default;
            blast = LavaBlast.FromImpact(projectile, impact, snapshot, default);
            blast.Damage *= settings.HellfireDamageMultiplier;
            blast.Radius *= settings.HellfireRadiusMultiplier;
            return true;
        }

        private static bool TryFindAbility(DynamicBuffer<AbilityDefinition> definitions, out AbilityDefinition ability)
        {
            foreach (var definition in definitions)
            {
                if (definition.Ability != AbilityId.LavaEruption)
                    continue;
                ability = definition;
                return true;
            }
            ability = default;
            return false;
        }

        private static bool TryFindImpact(EntityManager em, DynamicBuffer<ProjectileAbilityDefinition> definitions,
            out LavaImpact impact)
        {
            foreach (var definition in definitions)
            {
                if (definition.Ability != AbilityId.LavaEruption || !em.HasComponent<LavaImpact>(definition.ProjectilePrefab))
                    continue;
                impact = em.GetComponentData<LavaImpact>(definition.ProjectilePrefab);
                return true;
            }
            impact = default;
            return false;
        }

        private void PruneProcessed(ComponentLookup<Dead> dead)
        {
            using var previous = _processed.ToNativeArray(Allocator.Temp);
            foreach (Entity entity in previous)
                if (!dead.HasComponent(entity) || !dead.IsComponentEnabled(entity))
                    _processed.Remove(entity);
        }

        private void CollectDeaths(NativeList<Entity> queue, ComponentLookup<Burning> burning)
        {
            using var entities = _deadQuery.ToEntityArray(Allocator.Temp);
            foreach (Entity entity in entities)
            {
                if (burning[entity].RemainingDuration > 0f && _processed.Add(entity))
                    queue.Add(entity);
            }
        }

        private void ProcessQueue(NativeList<Entity> queue, LavaBlast blast,
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            ComponentLookup<LocalTransform> transforms, ComponentLookup<EnemyTag> enemies,
            ref LavaDamageContext damage, DynamicBuffer<LavaImpactVisualEvent> events)
        {
            using var targets = new NativeList<EnemySpatialEntry>(Allocator.Temp);
            for (int i = 0; i < queue.Length; i++)
            {
                Entity dead = queue[i];
                if (!transforms.HasComponent(dead))
                    continue;
                blast.Position = transforms[dead].Position.xy;
                LavaBlastUtility.Emit(events, blast, LavaImpactVisualKind.Hellfire);
                targets.Clear();
                SpatialQuery.CollectInRadius(grid, blast.Position, blast.Radius, targets);
                foreach (var entry in targets)
                {
                    Entity target = entry.Entity;
                    if (!enemies.HasComponent(target) || !damage.IsAlive(target))
                        continue;
                    HitTarget(target, blast, queue, ref damage);
                }
            }
        }

        private void HitTarget(Entity target, in LavaBlast blast, NativeList<Entity> queue,
            ref LavaDamageContext damage)
        {
            bool wasBurning = damage.IsBurning(target);
            if (!damage.TryDamage(target, blast, blast.Damage))
                return;

            // Only survivors receive new burn. A previously burning lethal target can chain.
            if (!damage.IsDead(target))
            {
                damage.ApplyBurn(target, blast);
                return;
            }
            if (wasBurning && _processed.Add(target))
                queue.Add(target);
        }
    }
}
