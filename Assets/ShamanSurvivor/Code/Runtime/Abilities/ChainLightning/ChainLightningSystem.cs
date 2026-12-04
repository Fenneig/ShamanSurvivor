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
    public partial struct ChainLightningSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<ChainLightningDefinition>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();

            DynamicBuffer<AbilityState> unlockedAbilities = SystemAPI.GetBuffer<AbilityState>(player);

            int abilityIndex = SearchAbilityUtility.FindAbilityIndex(unlockedAbilities, AbilityId.ChainLightning);

            if (abilityIndex < 0)
                return;

            AbilityState ability = unlockedAbilities[abilityIndex];
            float deltaTime = SystemAPI.Time.DeltaTime;
            ability.CooldownRemaining -= deltaTime;

            if (ability.CooldownRemaining > 0f)
            {
                unlockedAbilities[abilityIndex] = ability;

                return;
            }

            state.EntityManager.CompleteDependencyBeforeRW<Dead>();
            state.EntityManager.CompleteDependencyBeforeRW<DamageEvent>();
            state.EntityManager.CompleteDependencyBeforeRO<Health>();
            state.EntityManager.CompleteDependencyBeforeRW<LightningRod>();

            bool hasPresentationQueue = SystemAPI.TryGetSingletonEntity<PresentationEventQueueTag>(out Entity presentationEntity);

            DynamicBuffer<ChainLightningVisualEvent> visualEvents = default;

            if (hasPresentationQueue)
                visualEvents = SystemAPI.GetBuffer<ChainLightningVisualEvent>(presentationEntity);

            DynamicBuffer<AbilityDefinition> abilities = SystemAPI.GetBuffer<AbilityDefinition>(player);

            AbilityDefinition definition = SearchAbilityUtility.FindAbilityDefinition(abilities, AbilityId.ChainLightning);
            ChainLightningDefinition chainLightningDefinition = SystemAPI.GetComponent<ChainLightningDefinition>(player);
            DynamicBuffer<UpgradeProgress> upgrades = SystemAPI.GetBuffer<UpgradeProgress>(player);

            float damageBonus = UpgradeProgressUtility.GetBonus(upgrades, AbilityId.ChainLightning, UpgradeKey.Damage);
            float frequencyBonus = UpgradeProgressUtility.GetBonus(upgrades, AbilityId.ChainLightning, UpgradeKey.Frequency);
            float quantityBonus = UpgradeProgressUtility.GetBonus(upgrades, AbilityId.ChainLightning, UpgradeKey.Quantity);

            float finalDamage = definition.Damage * (1f + damageBonus);
            int jumpCount = chainLightningDefinition.BaseJumps + (int)quantityBonus;

            LocalTransform playerTransform = SystemAPI.GetComponent<LocalTransform>(player);
            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            gridSystem.BuildHandle.Complete();
            var grid = gridSystem.Grid.AsReadOnly();

            ComponentLookup<Health> healthLookup = SystemAPI.GetComponentLookup<Health>(true);
            ComponentLookup<Dead> deadLookup = SystemAPI.GetComponentLookup<Dead>();
            BufferLookup<DamageEvent> damageLookup = SystemAPI.GetBufferLookup<DamageEvent>();
            FixedList128Bytes<Entity> hitEntities = default;
            float2 currentOrigin = playerTransform.Position.xy;

            if (!CombatTargetQuery.TryFindNearestDamageable(grid, currentOrigin, definition.Range, deadLookup, hitEntities, out EnemySpatialEntry currentTarget))
            {
                ability.CooldownRemaining = 0f;
                unlockedAbilities[abilityIndex] = ability;

                return;
            }

            int maxHits = math.clamp(jumpCount, 0, hitEntities.Capacity - 1) + 1;

            LightningRodDefinition rodDefinition = default;
            bool hasRodDefinition = SystemAPI.HasComponent<LightningRodDefinition>(player);
            if (hasRodDefinition)
                rodDefinition = SystemAPI.GetComponent<LightningRodDefinition>(player);
            else if (SystemAPI.TryGetSingletonEntity<AbilityCatalogTag>(out Entity catalog) && SystemAPI.HasComponent<LightningRodDefinition>(catalog))
            {
                rodDefinition = SystemAPI.GetComponent<LightningRodDefinition>(catalog);
                hasRodDefinition = true;
            }

            state.EntityManager.CompleteDependencyBeforeRO<EvolvedAbility>();
            BufferLookup<EvolvedAbility> evolvedLookup = SystemAPI.GetBufferLookup<EvolvedAbility>(true);
            bool evolved = hasRodDefinition && evolvedLookup.HasBuffer(player) && AbilityEvolutionUtility.IsEvolved(evolvedLookup[player], AbilityId.ChainLightning);

            if (!evolved)
            {
                ExecuteBaseChain(grid, player, currentOrigin, currentTarget, maxHits,
                    chainLightningDefinition.JumpRange, finalDamage, definition,
                    ref healthLookup, ref damageLookup, ref deadLookup,
                    hasPresentationQueue, ref visualEvents);
            }
            else
            {
                ComponentLookup<LightningRod> rodLookup = SystemAPI.GetComponentLookup<LightningRod>();
                using NativeList<EnemySpatialEntry> markedTargets = new NativeList<EnemySpatialEntry>(Allocator.Temp);
                int livingMarkCount = 0;
                float2 primaryPosition = currentTarget.Position;

                foreach (var (transform, markedEntity) 
                         in SystemAPI.Query<RefRO<LocalTransform>>()
                             .WithAll<LightningRod, EnemyTag>()
                             .WithEntityAccess())
                {
                    if (!DamageUtility.IsDamageable(markedEntity, ref healthLookup, ref damageLookup, ref deadLookup))
                        continue;

                    livingMarkCount++;
                    if (markedEntity == currentTarget.Entity)
                        continue;

                    float2 position = transform.ValueRO.Position.xy;
                    if (rodDefinition.ActivationRange > 0f && 
                        math.distancesq(primaryPosition, position) > rodDefinition.ActivationRange * rodDefinition.ActivationRange)
                        continue;

                    markedTargets.Add(new EnemySpatialEntry { Entity = markedEntity, Position = position });
                }

                Entity primary = currentTarget.Entity;
                
                if (DamageUtility.IsDamageable(primary, ref healthLookup, ref damageLookup, ref deadLookup) &&
                    rodLookup.HasComponent(primary) && !rodLookup.IsComponentEnabled(primary) &&
                    (rodDefinition.MaxMarks <= 0 || livingMarkCount < rodDefinition.MaxMarks)) 
                    rodLookup.SetComponentEnabled(primary, true);

                using NativeList<PlannedHit> plannedHits = new NativeList<PlannedHit>(Allocator.Temp);
                PlanChain(grid, currentOrigin, currentTarget, maxHits, chainLightningDefinition.JumpRange,
                    finalDamage, 0, ref healthLookup, ref damageLookup, ref deadLookup, plannedHits);

                float branchDamage = finalDamage * rodDefinition.AdditionalChainDamageMultiplier;
                
                for (int i = 0; i < markedTargets.Length; i++)
                    PlanChain(grid, primaryPosition, markedTargets[i], maxHits, chainLightningDefinition.JumpRange,
                        branchDamage, 1, ref healthLookup, ref damageLookup, ref deadLookup, plannedHits);

                for (int i = 0; i < plannedHits.Length; i++)
                {
                    PlannedHit hit = plannedHits[i];
                    EmitAndDamage(player, hit, definition, ref healthLookup, ref damageLookup,
                        ref deadLookup, hasPresentationQueue, ref visualEvents);
                }
            }

            float cooldownDuration = definition.AttackInterval / (1f + frequencyBonus);
            ability.CooldownRemaining = cooldownDuration;
            ability.CooldownDuration = cooldownDuration;
            unlockedAbilities[abilityIndex] = ability;
        }

        private struct PlannedHit
        {
            public Entity Target;
            public float2 From;
            public float2 To;
            public int StepIndex;
            public float Damage;
        }

        private static void PlanChain(
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            float2 origin, EnemySpatialEntry target, int maxHits, float jumpRange,
            float damage, int stepOffset,
            ref ComponentLookup<Health> healthLookup,
            ref BufferLookup<DamageEvent> damageLookup,
            ref ComponentLookup<Dead> deadLookup,
            NativeList<PlannedHit> plannedHits)
        {
            FixedList128Bytes<Entity> hitEntities = default;
            for (int i = 0; i < maxHits; i++)
            {
                if (!DamageUtility.IsDamageable(target.Entity, ref healthLookup, ref damageLookup, ref deadLookup))
                    break;

                plannedHits.Add(new PlannedHit
                {
                    Target = target.Entity, From = origin, To = target.Position,
                    StepIndex = i + stepOffset, Damage = damage
                });
                hitEntities.Add(target.Entity);
                origin = target.Position;

                if (i + 1 >= maxHits || !CombatTargetQuery.TryFindNearestDamageable(grid, origin, jumpRange, deadLookup, hitEntities, out target))
                    break;
            }
        }

        private static void ExecuteBaseChain(
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            Entity player, float2 origin, EnemySpatialEntry target, int maxHits, float jumpRange,
            float damage, AbilityDefinition definition,
            ref ComponentLookup<Health> healthLookup,
            ref BufferLookup<DamageEvent> damageLookup,
            ref ComponentLookup<Dead> deadLookup,
            bool hasPresentationQueue, ref DynamicBuffer<ChainLightningVisualEvent> visualEvents)
        {
            FixedList128Bytes<Entity> hitEntities = default;
            for (int i = 0; i < maxHits; i++)
            {
                if (!damageLookup.HasBuffer(target.Entity))
                    break;

                EmitAndDamage(player, new PlannedHit
                    {
                        Target = target.Entity, From = origin, To = target.Position,
                        StepIndex = i, Damage = damage
                    }, 
                    definition, ref healthLookup, ref damageLookup, ref deadLookup,
                    hasPresentationQueue, ref visualEvents);

                hitEntities.Add(target.Entity);
                origin = target.Position;
                if (i + 1 >= maxHits || !CombatTargetQuery.TryFindNearestDamageable(
                        grid, origin, jumpRange, deadLookup, hitEntities, out target))
                    break;
            }
        }

        private static void EmitAndDamage(Entity player, PlannedHit hit, AbilityDefinition definition,
            ref ComponentLookup<Health> healthLookup,
            ref BufferLookup<DamageEvent> damageLookup,
            ref ComponentLookup<Dead> deadLookup,
            bool hasPresentationQueue, ref DynamicBuffer<ChainLightningVisualEvent> visualEvents)
        {
            if (hasPresentationQueue)
                visualEvents.Add(new ChainLightningVisualEvent
                {
                    From = hit.From, To = hit.To, StepIndex = hit.StepIndex
                });

            DamageUtility.TryAddDamage(hit.Target, ref healthLookup, ref damageLookup, ref deadLookup,
                new DamageEvent { Source = player, Amount = hit.Damage, Element = definition.DamageElement });
        }
    }
}