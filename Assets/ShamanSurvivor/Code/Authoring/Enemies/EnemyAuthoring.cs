using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace ShamanSurvivor.Authoring
{
    public class EnemyAuthoring : MonoBehaviour
    {
        [SerializeField] private EnemyConfig _config;

        public class Baker : Baker<EnemyAuthoring>
        {
            public override void Bake(EnemyAuthoring authoring)
            {
                var config = authoring._config;
                if (config == null)
                {
                    Debug.LogError("EnemyConfig is required", authoring);
                    return;
                }
                DependsOn(config);
                var entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new EnemyTag());
                if (config.IsFinalBoss)
                    AddComponent<FinalBossTag>(entity);
                AddComponent(entity, new EnemyMovement { Speed = config.MoveSpeed });
                AddComponent(entity, new Health { Max = config.MaxHealth, Current = config.MaxHealth });
                AddComponent(entity, new HitRadius { Value = config.HitRadius });
                AddComponent(entity, new ContactDamage { Damage = config.ContactDamage, Interval = config.ContactDamageInterval });
                AddComponent(entity, new DestroyOnDeath());
                AddBuffer<DamageEvent>(entity);
                AddComponent(entity, new EnemySeparation
                {
                    SearchRadius = config.SeparationSearchRadius,
                    PersonalSpace = config.PersonalSpace,
                    Strength = config.SeparationStrength
                });
                AddComponent(entity, new ExperienceReward { Value = config.ExperienceReward });
                if (config.IsElite)
                {
                    AddComponent<EliteTag>(entity);
                    AddComponent(entity, new EvolutionSpiritReward
                    {
                        CollectRadius = math.max(0.01f, config.EvolutionSpiritCollectRadius)
                    });
                }
                AddComponent(entity, new Burning
                {
                    Source = Entity.Null,
                    DamagePerTick = 0,
                    TickInterval = 0,
                    TickTimer = 0,
                    RemainingDuration = 0
                });
                AddComponent(entity, new ForcedDisplacement
                {
                    Direction = float2.zero,
                    RemainingDistance = 0,
                    Speed = 0
                });
                AddComponent<Dead>(entity);
                SetComponentEnabled<Dead>(entity, false);
                AddBuffer<Slow>(entity);
                AddComponent<Stun>(entity);
                AddBuffer<HardControlRequest>(entity);
                AddComponent(entity, new ControlDiminishingReturns
                {
                    Enabled = config.DREnabled,
                    InstantGain = math.saturate(config.InstantDRGain),
                    ContinuousGainPerSecond = math.max(0f, config.ContinuousDRGainPerSecond),
                    RecoveryDelay = math.max(0f, config.DRRecoveryDelay),
                    ImmunityDuration = math.max(0f, config.DRImmunityDuration),
                    RecoveryDuration = math.max(0.01f, config.DRRecoveryDuration)
                });

                AddComponent<LightningRod>(entity);
                SetComponentEnabled<LightningRod>(entity, false);

                BakeAttacks(config, entity, authoring);

                float distance = math.max(0.01f, config.RelocationDistance);
                float spawnDistance = math.max(0.01f, config.RelocationSpawnDistance);
                bool validDistances = spawnDistance < distance;
                if (config.RelocationEnabled && !validDistances)
                    Debug.LogWarning("Relocation Spawn Distance must be less than Relocation Distance. Relocation is disabled for this enemy.", authoring);

                AddComponent(entity, new EnemyRelocation
                {
                    Enabled = config.RelocationEnabled && validDistances,
                    Distance = distance,
                    SpawnDistance = spawnDistance,
                    Cooldown = math.max(0.01f, config.RelocationCooldown),
                    NextAttemptTime = 0d,
                    LastRelocatedTime = -1d
                });
            }

            private void BakeAttacks(EnemyConfig config, Entity entity, EnemyAuthoring authoring)
            {
                if (config.Attacks == null || config.Attacks.Length == 0)
                    return;

                var attacks = AddBuffer<EnemyAttackDefinition>(entity);
                foreach (var attack in config.Attacks)
                {
                    if (attack == null) continue;
                    DependsOn(attack);
                    bool isProjectile = attack.AttackType == EnemyAttackType.Projectile;
                    bool isTargetedArea = attack.AttackType == EnemyAttackType.TargetedArea;
                    bool validGeometry = isProjectile
                        ? attack.ProjectilePrefab != null &&
                          math.isfinite(attack.ProjectileSpeed) && attack.ProjectileSpeed > 0f &&
                          math.isfinite(attack.ProjectileRange) && attack.ProjectileRange > 0.001f &&
                          math.isfinite(attack.ProjectileHitRadius) && attack.ProjectileHitRadius > 0f
                        : isTargetedArea
                            ? math.isfinite(attack.Radius) && attack.Radius > 0f
                            : (attack.AttackType == EnemyAttackType.Dash || attack.AttackType == EnemyAttackType.LineStrike) &&
                          attack.HitShape == EnemyAttackHitShape.Capsule &&
                          attack.HitSize.x > 0f && attack.HitSize.y > 0f;
                    if (!validGeometry || attack.MaxRange < math.max(0f, attack.MinRange))
                    {
                        Debug.LogWarning("Invalid or unsupported enemy attack: " + attack.name, authoring);
                        continue;
                    }
                    if (isProjectile)
                        DependsOn(attack.ProjectilePrefab);
                    if (isTargetedArea && attack.AttackVFX != null)
                        DependsOn(attack.AttackVFX);
                    if (attack.TelegraphColors != null)
                        DependsOn(attack.TelegraphColors);
                    attacks.Add(new EnemyAttackDefinition
                    {
                        AttackType = attack.AttackType,
                        Damage = math.max(0f, attack.Damage),
                        MinRange = math.max(0f, attack.MinRange),
                        MaxRange = math.max(0f, attack.MaxRange),
                        WindupDuration = math.max(0.01f, attack.WindupDuration),
                        ActiveDuration = math.max(0.01f, attack.ActiveDuration),
                        RecoveryDuration = math.max(0f, attack.RecoveryDuration),
                        Cooldown = math.max(0f, attack.Cooldown),
                        HitShape = isTargetedArea ? EnemyAttackHitShape.Circle : isProjectile ? EnemyAttackHitShape.Capsule : attack.HitShape,
                        HitSize = new float2(attack.HitSize.x, attack.HitSize.y),
                        TelegraphFillMode = attack.TelegraphFillMode,
                        TelegraphColors = (ScriptableObject)attack.TelegraphColors,
                        Weight = math.max(0f, attack.Weight),
                        Interruptible = attack.Interruptible,
                        ProjectileSpeed = isProjectile ? attack.ProjectileSpeed : 0f,
                        ProjectileRange = isProjectile ? attack.ProjectileRange : 0f,
                        ProjectileHitRadius = isProjectile ? attack.ProjectileHitRadius : 0f,
                        ProjectilePrefab = isProjectile ? attack.ProjectilePrefab : null,
                        Radius = isTargetedArea ? attack.Radius : 0f,
                        AttackVFX = isTargetedArea ? attack.AttackVFX : null,
                        NextReadyTime = 0d
                    });
                }
                if (attacks.Length == 0)
                    return;

                AddComponent(entity, new EnemyAttackState { Index = -1, LastSeenRelocationTime = -1d });
                if (config.CombatArchetype != EnemyCombatArchetype.Ranged)
                    return;

                float preferred = math.max(0f, config.PreferredAttackDistance);
                float bestError = float.PositiveInfinity;
                float stoppingDistance = 0f;
                for (int i = 0; i < attacks.Length; i++)
                {
                    var attack = attacks[i];
                    if (attack.Weight <= 0f) continue;
                    float distance = math.clamp(preferred, attack.MinRange, attack.MaxRange);
                    float error = math.abs(distance - preferred);
                    if (error >= bestError) continue;
                    bestError = error;
                    stoppingDistance = distance;
                }
                if (bestError < float.PositiveInfinity)
                    AddComponent(entity, new EnemyCombatBehavior
                    {
                        Archetype = EnemyCombatArchetype.Ranged,
                        PreferredDistance = stoppingDistance
                    });
            }
        }
    }
}
