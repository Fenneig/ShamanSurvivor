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
        private NativeList<ChainLightningCast> _casts;
        private Entity _owner;

        public void OnCreate(ref SystemState state)
        {
            _casts = new NativeList<ChainLightningCast>(Allocator.Persistent);
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<ChainLightningDefinition>();
        }

        public void OnDestroy(ref SystemState state)
        {
            if (_casts.IsCreated) _casts.Dispose();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();

            DynamicBuffer<AbilityState> unlockedAbilities = SystemAPI.GetBuffer<AbilityState>(player);

            int abilityIndex = SearchAbilityUtility.FindAbilityIndex(unlockedAbilities, AbilityId.ChainLightning);

            if (_owner != player)
            {
                _casts.Clear();
                _owner = player;
            }

            float deltaTime = SystemAPI.Time.DeltaTime;

            state.EntityManager.CompleteDependencyBeforeRW<Dead>();
            state.EntityManager.CompleteDependencyBeforeRW<DamageEvent>();
            state.EntityManager.CompleteDependencyBeforeRO<Health>();
            state.EntityManager.CompleteDependencyBeforeRW<LightningRod>();

            bool hasPresentationQueue =
                SystemAPI.TryGetSingletonEntity<PresentationEventQueueTag>(out Entity presentationEntity);

            DynamicBuffer<ChainLightningVisualEvent> visualEvents = default;

            if (hasPresentationQueue)
                visualEvents = SystemAPI.GetBuffer<ChainLightningVisualEvent>(presentationEntity);

            bool showEvolution = hasPresentationQueue &&
                                 SystemAPI.HasBuffer<ChainLightningEvolutionVisualEvent>(presentationEntity);
            DynamicBuffer<ChainLightningEvolutionVisualEvent> evolutionVisuals = default;
            if (showEvolution)
                evolutionVisuals = SystemAPI.GetBuffer<ChainLightningEvolutionVisualEvent>(presentationEntity);

            SystemHandle gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref EnemySpatialGridSystem gridSystem =
                ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            gridSystem.BuildHandle.Complete();
            var grid = gridSystem.Grid.AsReadOnly();
            state.EntityManager.CompleteDependencyBeforeRO<LocalTransform>();
            var context = new ChainLightningCastContext
            {
                Grid = grid, Health = SystemAPI.GetComponentLookup<Health>(true),
                Dead = SystemAPI.GetComponentLookup<Dead>(), Damage = SystemAPI.GetBufferLookup<DamageEvent>(),
                Transforms = SystemAPI.GetComponentLookup<LocalTransform>(true),
                Show = hasPresentationQueue, Visuals = visualEvents,
                ShowEvolution = showEvolution, EvolutionVisuals = evolutionVisuals
            };
            using var candidates = new NativeList<EnemySpatialEntry>(Allocator.Temp);
            for (int i = 0; i < _casts.Length;)
            {
                var chainLightningCast = _casts[i];
                chainLightningCast.Remaining -= deltaTime;
                bool alive = true;
                while (alive && chainLightningCast.Remaining <= 0f)
                {
                    alive = ChainLightningEvolutionUtility.Advance(ref chainLightningCast, ref context, candidates);
                    chainLightningCast.Remaining += chainLightningCast.Interval;
                }

                if (alive)
                {
                    _casts[i] = chainLightningCast;
                    i++;
                }
                else _casts.RemoveAt(i);
            }

            if (abilityIndex < 0) return;
            AbilityState ability = unlockedAbilities[abilityIndex];
            ability.CooldownRemaining -= deltaTime;
            if (ability.CooldownRemaining > 0f)
            {
                unlockedAbilities[abilityIndex] = ability;
                return;
            }

            var abilities = SystemAPI.GetBuffer<AbilityDefinition>(player);
            var definition = SearchAbilityUtility.FindAbilityDefinition(abilities, AbilityId.ChainLightning);
            var chainLightningDefinition = SystemAPI.GetComponent<ChainLightningDefinition>(player);
            var upgrades = SystemAPI.GetBuffer<UpgradeProgress>(player);
            float damageBonus = UpgradeProgressUtility.GetBonus(upgrades, AbilityId.ChainLightning, UpgradeKey.Damage);
            float frequencyBonus =
                UpgradeProgressUtility.GetBonus(upgrades, AbilityId.ChainLightning, UpgradeKey.Frequency);
            float quantityBonus =
                UpgradeProgressUtility.GetBonus(upgrades, AbilityId.ChainLightning, UpgradeKey.Quantity);
            float finalDamage = definition.Damage * (1f + damageBonus);
            int jumpCount = chainLightningDefinition.BaseJumps + (int)quantityBonus;
            float2 currentOrigin = SystemAPI.GetComponent<LocalTransform>(player).Position.xy;
            FixedList128Bytes<Entity> hitEntities = default;
            if (!CombatTargetQuery.TryFindNearestDamageable(grid, currentOrigin, definition.Range, context.Dead,
                    hitEntities, out var currentTarget))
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
            else if (SystemAPI.TryGetSingletonEntity<AbilityCatalogTag>(out Entity catalog) &&
                     SystemAPI.HasComponent<LightningRodDefinition>(catalog))
            {
                rodDefinition = SystemAPI.GetComponent<LightningRodDefinition>(catalog);
                hasRodDefinition = true;
            }

            state.EntityManager.CompleteDependencyBeforeRO<EvolvedAbility>();
            BufferLookup<EvolvedAbility> evolvedLookup = SystemAPI.GetBufferLookup<EvolvedAbility>(true);
            EvolutionId evolution = evolvedLookup.HasBuffer(player)
                ? AbilityEvolutionUtility.GetEvolution(evolvedLookup[player], AbilityId.ChainLightning)
                : EvolutionId.None;

            using var markedTargets = new NativeList<EnemySpatialEntry>(Allocator.Temp);
            if (evolution == EvolutionId.ChainLightning_LightningRod && hasRodDefinition)
            {
                var rodLookup = SystemAPI.GetComponentLookup<LightningRod>();
                int livingMarkCount = 0;
                foreach (var (transform, markedEntity) in SystemAPI.Query<RefRO<LocalTransform>>()
                             .WithAll<LightningRod, EnemyTag>().WithEntityAccess())
                {
                    if (!context.IsDamageable(markedEntity)) continue;
                    livingMarkCount++;
                    if (markedEntity == currentTarget.Entity) continue;
                    float2 position = transform.ValueRO.Position.xy;
                    if (rodDefinition.ActivationRange > 0f && math.distancesq(currentTarget.Position, position) >
                        rodDefinition.ActivationRange * rodDefinition.ActivationRange) continue;
                    markedTargets.Add(new EnemySpatialEntry { Entity = markedEntity, Position = position });
                }

                Entity primary = currentTarget.Entity;
                if (context.IsDamageable(primary) && rodLookup.HasComponent(primary) &&
                    !rodLookup.IsComponentEnabled(primary) &&
                    (rodDefinition.MaxMarks <= 0 || livingMarkCount < rodDefinition.MaxMarks))
                    rodLookup.SetComponentEnabled(primary, true);
            }

            var cast = ChainLightningEvolutionUtility.Create(player, evolution, chainLightningDefinition, maxHits,
                finalDamage, definition.DamageElement);
            if (ChainLightningEvolutionUtility.Start(ref cast, currentOrigin, currentTarget, ref context, candidates))
                _casts.Add(cast);
            for (int i = 0; i < markedTargets.Length; i++)
            {
                var branch = ChainLightningEvolutionUtility.Create(player, EvolutionId.None, chainLightningDefinition,
                    maxHits,
                    finalDamage * rodDefinition.AdditionalChainDamageMultiplier, definition.DamageElement);
                if (ChainLightningEvolutionUtility.Start(ref branch, currentTarget.Position, markedTargets[i],
                        ref context, candidates)) _casts.Add(branch);
            }

            float cooldownDuration = definition.AttackInterval / (1f + frequencyBonus);
            ability.CooldownRemaining = cooldownDuration;
            ability.CooldownDuration = cooldownDuration;
            unlockedAbilities[abilityIndex] = ability;
        }
    }
}