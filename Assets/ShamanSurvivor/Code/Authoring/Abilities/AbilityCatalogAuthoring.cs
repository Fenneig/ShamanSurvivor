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
                Entity entity = GetEntity(TransformUsageFlags.None);
                
                AddComponent(entity, new AbilityCatalogTag());
                
                DynamicBuffer<AbilityDefinition> abilities = AddBuffer<AbilityDefinition>(entity);
                DynamicBuffer<ProjectileAbilityDefinition> projectiles = AddBuffer<ProjectileAbilityDefinition>(entity);
                DynamicBuffer<AbilityEvolutionDefinition> evolutions = AddBuffer<AbilityEvolutionDefinition>(entity);
               
                AddComponent(entity, new EvolutionEconomyComponents.EvolutionSettings
                {
                    Enabled = authoring._evolutionEnabled,
                    RequireCurrency = authoring._evolutionRequireCurrency,
                    CurrencyCost = Mathf.Max(1, authoring._evolutionCurrencyCost)
                });
                
                foreach (var authoringEvolvableAbility in authoring._evolvableAbilities)
                    evolutions.Add(new AbilityEvolutionDefinition { Ability = authoringEvolvableAbility });
                
                foreach (var ability in authoring._config.Abilities)
                {
                    abilities.Add(new AbilityDefinition
                    {
                        Ability = ability.Ability,
                        DamageElement = ability.DamageElement,
                        AttackInterval = ability.AttackInterval,
                        Damage =  ability.Damage,
                        Range = ability.Range,
                        CanUnlock =  ability.CanUnlock,
                    });
                    
                    if (ability is LavaEruptionConfig lava)
                    {
                        AddComponent(entity, new LavaPoolDefinition
                        {
                            Radius = lava.LavaPool.PoolRadius,
                            Duration = lava.LavaPool.PoolDuration,
                            TickInterval = lava.LavaPool.PoolTickInterval,
                            DamagePerTick = lava.LavaPool.PoolDamagePerTick
                        });
                    }

                    if (ability is LightningConfig lightning)
                    {
                        LightningVolleySettings volley = lightning.LightningVolley;

                        AddComponent(entity, new LightningVolleyDefinition
                        {
                            ProjectilesPerVolley = volley.ProjectilesPerVolley,
                            VolleyDurationAsCooldownFraction = volley.VolleyDurationAsCooldownFraction,
                            DamagePerShotFraction = volley.DamagePerShotFraction
                        });
                    }
                    
                    if (ability is ProjectileAbilityConfig projectileAbility)
                    {
                        Entity prefabEntity = GetEntity(projectileAbility.ProjectilePrefab, TransformUsageFlags.Dynamic);

                        projectiles.Add(new ProjectileAbilityDefinition
                        {
                            Ability = ability.Ability,
                            ProjectilePrefab = prefabEntity,
                            ProjectileLifetime = projectileAbility.ProjectileLifetime,
                            ProjectileSpeed = projectileAbility.ProjectileSpeed,
                        });
                        continue;
                    }

                    if (ability is ChainLightningConfig chain)
                    {
                        AddComponent(entity, new ChainLightningDefinition
                            {
                                Ability = chain.Ability,
                                JumpRange = chain.JumpRange,
                                BaseJumps = chain.BaseJumps
                            });
                    }
                    
                    if (ability is EarthquakeConfig earthquake)
                    {
                        AddComponent(entity, new EarthquakeDefinition
                        {
                            Ability = earthquake.Ability,
                            Radius = earthquake.Radius,
                            Duration = earthquake.Duration,
                            TickInterval = earthquake.TickInterval,
                            SlowAmount = earthquake.SlowAmount
                        });
                    }
                    
                    if (ability is LightningShieldConfig shield)
                    {
                        AddComponent(entity, new LightningShieldDefinition
                        {
                            OrbitRadius = shield.OrbitRadius,
                            OrbHitRadius = shield.OrbHitRadius,
                            BaseOrbCount = shield.BaseOrbCount
                        });
                    }
                }
            }
        }
    }
}