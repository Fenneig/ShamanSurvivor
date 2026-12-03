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
        [SerializeField] private AbilityId[] _evolvableAbilities;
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

                if (authoring._evolvableAbilities != null)
                {
                    foreach (AbilityId ability in authoring._evolvableAbilities)
                    {
                        evolutions.Add(new AbilityEvolutionDefinition { Ability = ability });
                    }
                }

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
        }
    }
}