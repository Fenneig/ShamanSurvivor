using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameAbilitySystemGroup))]
    public partial struct ProjectileAbilitySystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<AbilityCatalogTag>();
            state.RequireForUpdate<BeginInitializationEntityCommandBufferSystem.Singleton>();
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<ProjectileAbilityDefinition>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();

            float deltaTime = SystemAPI.Time.DeltaTime;

            DynamicBuffer<AbilityState> abilities = SystemAPI.GetBuffer<AbilityState>(player);
            DynamicBuffer<UpgradeProgress> upgrades = SystemAPI.GetBuffer<UpgradeProgress>(player);
            DynamicBuffer<EvolvedAbility> evolvedAbilities = SystemAPI.GetBuffer<EvolvedAbility>(player);

            Entity catalogEntity = SystemAPI.GetSingletonEntity<AbilityCatalogTag>();
            bool hasVolley = SystemAPI.HasComponent<LightningVolleyDefinition>(catalogEntity);
            LightningVolleyDefinition volleyConfig = default;
            if (hasVolley)
                volleyConfig = SystemAPI.GetComponent<LightningVolleyDefinition>(catalogEntity);

            LightningEvolutionDefinition lightningSettings = LightningEvolutionDefinition.Default;
            if (SystemAPI.HasComponent<LightningEvolutionDefinition>(catalogEntity))
                lightningSettings = SystemAPI.GetComponent<LightningEvolutionDefinition>(catalogEntity);

            WaterWaveEvolutionDefinition waterSettings = WaterWaveEvolutionDefinition.Default;
            if (SystemAPI.HasComponent<WaterWaveEvolutionDefinition>(catalogEntity))
                waterSettings = SystemAPI.GetComponent<WaterWaveEvolutionDefinition>(catalogEntity);

            StoneWallDefinition wallDefinition = default;
            bool hasWallDefinition = SystemAPI.HasComponent<StoneWallDefinition>(catalogEntity);
            if (hasWallDefinition)
                wallDefinition = SystemAPI.GetComponent<StoneWallDefinition>(catalogEntity);

            DynamicBuffer<AbilityDefinition> definitions = SystemAPI.GetBuffer<AbilityDefinition>(catalogEntity);
            DynamicBuffer<ProjectileAbilityDefinition> projectileDefinitions = SystemAPI.GetBuffer<ProjectileAbilityDefinition>(catalogEntity);

            EntityCommandBuffer ecb = SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);

            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            gridSystem.BuildHandle.Complete();
            var grid = gridSystem.Grid.AsReadOnly();
            float3 playerPosition = SystemAPI.GetComponent<LocalTransform>(player).Position;

            for (int i = 0; i < abilities.Length; i++)
            {
                AbilityState ability = abilities[i];

                if (!TryGetProjectileDefinition(projectileDefinitions, ability.Ability, out ProjectileAbilityDefinition projectileDefinition))
                    continue;
                if (!TryGetDefinition(definitions, ability.Ability, out AbilityDefinition definition))
                    continue;

                ability.CooldownRemaining -= deltaTime;

                if (ability.CooldownRemaining > 0f)
                {
                    abilities[i] = ability;
                    continue;
                }

                float quantityBonus = UpgradeProgressUtility.GetBonus(upgrades, definition.Ability, UpgradeKey.Quantity);
                int projectileCount = 1 + (int)quantityBonus;
                using NativeList<EnemySpatialEntry> targets = new NativeList<EnemySpatialEntry>(projectileCount, Allocator.Temp);
                SpatialQuery.CollectNearest(grid, playerPosition.xy, definition.Range, projectileCount, targets);

                if (targets.Count == 0)
                {
                    abilities[i] = ability;
                    continue;
                }

                float frequencyBonus = UpgradeProgressUtility.GetBonus(upgrades, ability.Ability, UpgradeKey.Frequency);
                float cooldownDuration = definition.AttackInterval / (1f + frequencyBonus);

                EvolutionId evolution = AbilityEvolutionUtility.GetEvolution(evolvedAbilities, definition.Ability);
                if (hasVolley && evolution == EvolutionId.Lightning_ThunderVolley)
                {
                    FireLightningVolleys(player, playerPosition, definition, projectileDefinition,
                        upgrades, ecb, targets, projectileCount, cooldownDuration, in volleyConfig, ref state);
                }
                else
                {
                    bool isStoneWall = hasWallDefinition && evolution == EvolutionId.EarthWave_StoneWall;
                    Fire(player, playerPosition, definition, projectileDefinition, upgrades, ecb, targets,
                        projectileCount, isStoneWall, in wallDefinition, evolution, in lightningSettings, in waterSettings, ref state);
                }

                ability.CooldownRemaining = cooldownDuration;
                ability.CooldownDuration = cooldownDuration;
                abilities[i] = ability;
            }
        }

        private void FireLightningVolleys(
            Entity player,
            float3 playerPosition,
            in AbilityDefinition definition,
            in ProjectileAbilityDefinition projectileDefinition,
            DynamicBuffer<UpgradeProgress> upgrades,
            EntityCommandBuffer ecb,
            NativeList<EnemySpatialEntry> targets,
            int volleyCount,
            float cooldownDuration,
            in LightningVolleyDefinition volleyDefinition,
            ref SystemState state)
        {
            LocalTransform prefabTransform = SystemAPI.GetComponent<LocalTransform>(projectileDefinition.ProjectilePrefab);

            ProjectileModifierSnapshot snapshot = GetModifiers(upgrades, definition.Ability);

            int shotsPerVolley = math.max(1, volleyDefinition.ProjectilesPerVolley);
            float totalVolleyDuration = cooldownDuration * math.max(0.01f, volleyDefinition.VolleyDurationAsCooldownFraction);

            float interval = shotsPerVolley > 1
                ? totalVolleyDuration / (shotsPerVolley - 1)
                : 0f;

            for (int i = 0; i < volleyCount; i++)
            {
                float2 direction = math.normalizesafe(targets[i % targets.Length].Position - playerPosition.xy);
                if (math.lengthsq(direction) < 0.000001f)
                    direction = new float2(1f, 0f);

                LightningVolleyPending pending = new LightningVolleyPending
                {
                    Source = player,
                    ProjectilePrefab = projectileDefinition.ProjectilePrefab,
                    Direction = direction,
                    ShotInterval = interval,
                    TimeUntilNextShot = interval,
                    ShotsRemaining = shotsPerVolley - 1,
                    DamagePerShot = definition.Damage * math.max(0f, volleyDefinition.DamagePerShotFraction),
                    ProjectileSpeed = projectileDefinition.ProjectileSpeed,
                    ProjectileLifetime = projectileDefinition.ProjectileLifetime,
                    Element = definition.DamageElement,
                    Modifiers = snapshot
                };

                LightningVolleySpawnUtility.Spawn(ecb, in pending, in prefabTransform, playerPosition);

                if (pending.ShotsRemaining > 0)
                {
                    Entity pendingEntity = ecb.CreateEntity();
                    ecb.AddComponent(pendingEntity, pending);
                }
            }
        }

        private void Fire(Entity player, float3 playerPosition, in AbilityDefinition definition,
            in ProjectileAbilityDefinition projectileDefinition, DynamicBuffer<UpgradeProgress> upgrades,
            EntityCommandBuffer ecb, NativeList<EnemySpatialEntry> targets, int projectileCount,
            bool isStoneWall, in StoneWallDefinition wallDefinition, EvolutionId evolution,
            in LightningEvolutionDefinition lightningSettings, in WaterWaveEvolutionDefinition waterSettings, ref SystemState state)
        {
            Entity prefab = projectileDefinition.ProjectilePrefab;
            if (evolution == EvolutionId.Lightning_PiercingLightning &&
                lightningSettings.PiercingProjectilePrefab != Entity.Null)
                prefab = lightningSettings.PiercingProjectilePrefab;

            LocalTransform prefabTransform = SystemAPI.GetComponent<LocalTransform>(prefab);
            ProjectileModifierSnapshot snapshot = GetModifiers(upgrades, definition.Ability);

            for (int i = 0; i < projectileCount; i++)
            {
                float2 direction = GetDirection(playerPosition.xy, targets[i % targets.Length].Position);
                Entity entity = ecb.Instantiate(prefab);
                SetSpawnTransform(ecb, entity, prefabTransform, playerPosition, direction);

                if (isStoneWall)
                    AddStoneWall(ecb, entity, wallDefinition, snapshot.DurationMultiplier);

                Projectile projectile = new Projectile
                {
                    Source = player,
                    Direction = direction,
                    Speed = projectileDefinition.ProjectileSpeed,
                    Damage = definition.Damage,
                    RemainingLifetime = projectileDefinition.ProjectileLifetime,
                    Element = definition.DamageElement
                };

                if (definition.Ability == AbilityId.Lightning)
                    LightningEvolutionSpawnUtility.Apply(ecb, entity, evolution, lightningSettings, ref projectile);

                ecb.AddComponent(entity, new ProjectileVisual { Ability = definition.Ability, Evolution = evolution });

                if (definition.Ability == AbilityId.WaterWave)
                    WaterWaveEvolutionSpawnUtility.Apply(ecb, entity, evolution, waterSettings);

                if (evolution == EvolutionId.EarthWave_Petrification || evolution == EvolutionId.EarthWave_TectonicStrike)
                {
                    Entity catalog = SystemAPI.GetSingletonEntity<AbilityCatalogTag>();
                    if (SystemAPI.HasComponent<EarthWaveEvolutionDefinition>(catalog))
                    {
                        var settings = SystemAPI.GetComponent<EarthWaveEvolutionDefinition>(catalog);
                        bool petrification = evolution == EvolutionId.EarthWave_Petrification;
                        if (petrification) projectile.Damage *= settings.PetrificationDamage;
                        ecb.AddComponent(entity, new EarthWaveEvolutionSnapshot { Settings = settings, Prefab = prefab, Petrification = petrification });
                    }
                }
                ecb.SetComponent(entity, projectile);
                ecb.SetComponent(entity, snapshot);
            }
        }

        private static ProjectileModifierSnapshot GetModifiers(DynamicBuffer<UpgradeProgress> upgrades, AbilityId ability)
        {
            return new ProjectileModifierSnapshot
            {
                SizeMultiplier = 1f + UpgradeProgressUtility.GetBonus(upgrades, ability, UpgradeKey.Size),
                DurationMultiplier = 1f + UpgradeProgressUtility.GetBonus(upgrades, ability, UpgradeKey.Duration),
                EffectStrengthMultiplier = 1f + UpgradeProgressUtility.GetBonus(upgrades, ability, UpgradeKey.EffectStrength),
                DamageMultiplier = 1f + UpgradeProgressUtility.GetBonus(upgrades, ability, UpgradeKey.Damage)
            };
        }

        private static float2 GetDirection(float2 origin, float2 target)
        {
            return math.normalizesafe(target - origin, new float2(1f, 0f));
        }

        private static void SetSpawnTransform(EntityCommandBuffer ecb, Entity entity,
            LocalTransform transform, float3 origin, float2 direction)
        {
            transform.Position = origin;
            float angle = math.atan2(direction.y, direction.x);
            transform.Rotation = math.mul(quaternion.RotateZ(angle), transform.Rotation);
            entity.Set(ecb, transform);
        }

        private static void AddStoneWall(EntityCommandBuffer ecb, Entity entity,
            in StoneWallDefinition definition, float durationMultiplier)
        {
            ecb.AddComponent(entity, new StoneWallSnapshot
            {
                Duration = definition.Duration * math.max(0.01f, durationMultiplier),
                WidthMultiplier = definition.WidthMultiplier,
                Thickness = definition.Thickness
            });
        }

        private bool TryGetDefinition(DynamicBuffer<AbilityDefinition> definitions, AbilityId ability, out AbilityDefinition abilityDefinition)
        {
            foreach (var definition in definitions)
            {
                if (definition.Ability == ability)
                {
                    abilityDefinition = definition;
                    return true;
                }
            }

            abilityDefinition = default;
            return false;
        }

        private bool TryGetProjectileDefinition(DynamicBuffer<ProjectileAbilityDefinition> definitions, AbilityId ability, out ProjectileAbilityDefinition abilityDefinition)
        {
            foreach (var definition in definitions)
            {
                if (definition.Ability == ability)
                {
                    abilityDefinition = definition;
                    return true;
                }
            }

            abilityDefinition = default;
            return false;
        }
    }
}
