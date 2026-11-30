using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameAbilitySystemGroup))]
    public partial struct ProjectileAbilitySystem : ISystem
    {
        private const float NoTargetRetrySeconds = 0.10f;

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
            Entity catalogEntity = SystemAPI.GetSingletonEntity<AbilityCatalogTag>();
            DynamicBuffer<AbilityDefinition> definitions = SystemAPI.GetBuffer<AbilityDefinition>(catalogEntity);
            DynamicBuffer<ProjectileAbilityDefinition> projectileDefinitions = SystemAPI.GetBuffer<ProjectileAbilityDefinition>(catalogEntity);

            bool hasReadyProjectileAbility = false;

            for (int i = 0; i < abilities.Length; i++)
            {
                AbilityState ability = abilities[i];

                if (!TryGetProjectileDefinition(projectileDefinitions, ability.Ability, out _))
                    continue;

                ability.CooldownRemaining -= deltaTime;
                abilities[i] = ability;

                if (ability.CooldownRemaining <= 0f)
                    hasReadyProjectileAbility = true;
            }

            if (!hasReadyProjectileAbility)
                return;

            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);

            JobHandle.CombineDependencies(state.Dependency, gridSystem.BuildHandle).Complete();
            var grid = gridSystem.Grid.AsReadOnly();
            float3 playerPosition = SystemAPI.GetComponent<LocalTransform>(player).Position;

            using NativeList<EnemySpatialEntry> targets = new NativeList<EnemySpatialEntry>(8, Allocator.Temp);

            EntityCommandBuffer ecb = default;
            bool ecbCreated = false;

            for (int i = 0; i < abilities.Length; i++)
            {
                AbilityState ability = abilities[i];

                if (ability.CooldownRemaining > 0f)
                    continue;

                if (!TryGetProjectileDefinition(projectileDefinitions, ability.Ability,
                        out ProjectileAbilityDefinition projectileDefinition))
                    continue;

                if (!TryGetDefinition(definitions, ability.Ability, out AbilityDefinition definition))
                    continue;

                float quantityBonus = UpgradeProgressUtility.GetBonus(
                    upgrades, definition.Ability, UpgradeKey.Quantity);
                int projectileCount = math.max(1, 1 + (int)quantityBonus);

                targets.Clear();
                SpatialQuery.CollectNearest(
                    grid, playerPosition.xy, definition.Range, projectileCount, targets);

                if (targets.Length == 0)
                {
                    ability.CooldownRemaining = NoTargetRetrySeconds;
                    abilities[i] = ability;
                    continue;
                }

                if (!ecbCreated)
                {
                    ecb = SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>()
                        .CreateCommandBuffer(state.WorldUnmanaged);
                    ecbCreated = true;
                }

                LocalTransform prefabTransform = SystemAPI.GetComponent<LocalTransform>(projectileDefinition.ProjectilePrefab);

                Fire(player, playerPosition, in definition, in projectileDefinition, prefabTransform, upgrades, ecb, targets, projectileCount);

                float frequencyBonus = UpgradeProgressUtility.GetBonus(
                    upgrades, ability.Ability, UpgradeKey.Frequency);
                float cooldownDuration = math.max(
                    0.01f,
                    definition.AttackInterval / math.max(0.01f, 1f + frequencyBonus));

                ability.CooldownRemaining = cooldownDuration;
                ability.CooldownDuration = cooldownDuration;
                abilities[i] = ability;
            }
        }

        private static void Fire(
            Entity player,
            float3 playerPosition,
            in AbilityDefinition definition,
            in ProjectileAbilityDefinition projectileDefinition,
            LocalTransform prefabTransform,
            DynamicBuffer<UpgradeProgress> upgrades,
            EntityCommandBuffer ecb,
            NativeList<EnemySpatialEntry> targets,
            int projectileCount)
        {
            float damageBonus = UpgradeProgressUtility.GetBonus(upgrades, definition.Ability, UpgradeKey.Damage);
            float sizeBonus = UpgradeProgressUtility.GetBonus(upgrades, definition.Ability, UpgradeKey.Size);
            float durationBonus = UpgradeProgressUtility.GetBonus(upgrades, definition.Ability, UpgradeKey.Duration);
            float effectBonus = UpgradeProgressUtility.GetBonus(upgrades, definition.Ability, UpgradeKey.EffectStrength);

            ProjectileModifierSnapshot modifiers = new ProjectileModifierSnapshot
            {
                SizeMultiplier = 1f + sizeBonus,
                DurationMultiplier = 1f + durationBonus,
                EffectStrengthMultiplier = 1f + effectBonus,
                DamageMultiplier = 1f + damageBonus
            };

            quaternion prefabRotation = prefabTransform.Rotation;
            prefabTransform.Position = playerPosition;

            for (int i = 0; i < projectileCount; i++)
            {
                float2 direction = math.normalizesafe(
                    targets[i % targets.Length].Position - playerPosition.xy);

                float angle = math.atan2(direction.y, direction.x);
                prefabTransform.Rotation = math.mul(quaternion.RotateZ(angle), prefabRotation);

                Entity projectile = ecb.Instantiate(projectileDefinition.ProjectilePrefab);
                ecb.SetComponent(projectile, prefabTransform);
                ecb.SetComponent(projectile, new Projectile
                {
                    Source = player,
                    Direction = direction,
                    Speed = projectileDefinition.ProjectileSpeed,
                    Damage = definition.Damage,
                    RemainingLifetime = projectileDefinition.ProjectileLifetime,
                    Element = definition.DamageElement
                });
                ecb.SetComponent(projectile, modifiers);
            }
        }

        private static bool TryGetDefinition(DynamicBuffer<AbilityDefinition> definitions, AbilityId ability, out AbilityDefinition result)
        {
            for (int i = 0; i < definitions.Length; i++)
            {
                if (definitions[i].Ability != ability)
                    continue;

                result = definitions[i];
                return true;
            }

            result = default;
            return false;
        }

        private static bool TryGetProjectileDefinition(DynamicBuffer<ProjectileAbilityDefinition> definitions, AbilityId ability, out ProjectileAbilityDefinition result)
        {
            for (int i = 0; i < definitions.Length; i++)
            {
                if (definitions[i].Ability != ability)
                    continue;

                result = definitions[i];
                return true;
            }

            result = default;
            return false;
        }
    }
}
