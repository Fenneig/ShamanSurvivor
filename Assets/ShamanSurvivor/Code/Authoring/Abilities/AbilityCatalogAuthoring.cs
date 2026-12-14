using System.Collections.Generic;
using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Authoring
{
    public sealed class AbilityCatalogAuthoring : MonoBehaviour
    {
        [SerializeField] private AbilityCatalogConfig _config;
        [Header("Evolution")]
        [SerializeField] private bool _evolutionEnabled = true;
        [SerializeField] private bool _evolutionRequireCurrency = false;
        [SerializeField, Min(1)] private int _evolutionCurrencyCost = 1;

        private class Baker : Baker<AbilityCatalogAuthoring>
        {
            public override void Bake(AbilityCatalogAuthoring authoring)
            {
                if (authoring._config == null)
                    return;

                DependsOn(authoring._config);

                Entity entity = GetEntity(TransformUsageFlags.None);
                AddComponent(entity, new AbilityCatalogTag());

                DynamicBuffer<AbilityDefinition> abilities = AddBuffer<AbilityDefinition>(entity);
                AddBuffer<ProjectileAbilityDefinition>(entity);
                DynamicBuffer<AbilityEvolutionDefinition> evolutions = AddBuffer<AbilityEvolutionDefinition>(entity);

                AddComponent(entity, new EvolutionEconomyComponents.EvolutionSettings
                {
                    Enabled = authoring._evolutionEnabled,
                    RequireCurrency = authoring._evolutionRequireCurrency,
                    CurrencyCost = authoring._evolutionCurrencyCost
                });

                BakeEvolutions(authoring._config, evolutions);

                if (authoring._config.Abilities == null)
                    return;

                foreach (AbilityConfig config in authoring._config.Abilities)
                {
                    if (config == null)
                        continue;

                    DependsOn(config);

                    abilities.Add(new AbilityDefinition
                    {
                        Ability = config.Ability,
                        DamageElement = config.DamageElement,
                        AttackInterval = config.AttackInterval,
                        Damage = config.Damage,
                        Range = config.Range,
                        CanUnlock = config.CanUnlock
                    });

                    AbilityBakeStrategyRegistry.Bake(config, this, entity);
                }
            }

            private void BakeEvolutions(AbilityCatalogConfig config,
                DynamicBuffer<AbilityEvolutionDefinition> evolutions)
            {
                LevelUpCardCatalog cardCatalog = config.CardCatalog;
                if (cardCatalog == null)
                {
                    Debug.LogWarning("[AbilityCatalogAuthoring] Assign Card Catalog in AbilityCatalogConfig.");
                    return;
                }

                DependsOn(cardCatalog);
                foreach (AbilityCardConfig card in cardCatalog.Abilities)
                {
                    if (card != null)
                        DependsOn(card);
                }

                if (config.Abilities == null)
                    return;

                var added = new HashSet<(AbilityId, EvolutionId)>();
                foreach (AbilityConfig ability in config.Abilities)
                {
                    if (ability == null || !cardCatalog.TryGetAbility(ability.Ability, out var card))
                        continue;

                    BakeAbilityEvolutions(card, evolutions, added);
                }
            }

            private static void BakeAbilityEvolutions(AbilityCardConfig card,
                DynamicBuffer<AbilityEvolutionDefinition> evolutions,
                HashSet<(AbilityId, EvolutionId)> added)
            {
                if (card.Evolutions == null)
                    return;

                foreach (var entry in card.Evolutions)
                {
                    if (entry == null || entry.Evolution == EvolutionId.None)
                        continue;

                    if (!added.Add((card.Ability, entry.Evolution)))
                        continue;

                    evolutions.Add(new AbilityEvolutionDefinition
                    {
                        Ability = card.Ability,
                        Evolution = entry.Evolution
                    });
                }
            }
        }
    }
}
