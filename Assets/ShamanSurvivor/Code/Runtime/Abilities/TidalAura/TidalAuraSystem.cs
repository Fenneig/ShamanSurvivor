using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateBefore(typeof(DamageApplySystem))]
    [UpdateBefore(typeof(ForcedDisplacementSystem))]
    public partial struct TidalAuraSystem : ISystem
    {
        private Entity _storage, _owner;
        private EvolutionId _previousEvolution;
        private int _waveTicks, _waveId;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<AbilityCatalogTag>();
            _storage = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(_storage, new TidalAuraVisualState());
            state.EntityManager.AddBuffer<TidalAuraPressure>(_storage);
            state.EntityManager.AddBuffer<TidalAuraWave>(_storage);
            state.EntityManager.AddBuffer<TidalAuraWaveHit>(_storage);
        }

        public void OnDestroy(ref SystemState state)
        {
            if (state.EntityManager.Exists(_storage)) state.EntityManager.DestroyEntity(_storage);
        }

        public void OnUpdate(ref SystemState state)
        {
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            Entity catalog = SystemAPI.GetSingletonEntity<AbilityCatalogTag>();
            var abilities = SystemAPI.GetBuffer<AbilityState>(player);
            var definitions = SystemAPI.GetBuffer<AbilityDefinition>(catalog);
            var pressure = SystemAPI.GetBuffer<TidalAuraPressure>(_storage);
            var waves = SystemAPI.GetBuffer<TidalAuraWave>(_storage);
            var hits = SystemAPI.GetBuffer<TidalAuraWaveHit>(_storage);
            int index = FindAbility(abilities);
            EvolutionId evolution = SystemAPI.HasBuffer<EvolvedAbility>(player)
                ? AbilityEvolutionUtility.GetEvolution(
                    SystemAPI.GetBuffer<EvolvedAbility>(player), AbilityId.TidalAura)
                : EvolutionId.None;
            if (index < 0 || !TryFindDefinition(definitions, out var definition))
            {
                Reset(player, EvolutionId.None, pressure, waves, hits);
                SystemAPI.SetComponent(_storage, default(TidalAuraVisualState));
                return;
            }
            if (!IsSupportedEvolution(evolution) || !SystemAPI.HasComponent<TidalAuraDefinition>(catalog))
                evolution = EvolutionId.None;
            if (_owner != player || _previousEvolution != evolution) Reset(player, evolution, pressure, waves, hits);
            var settings = evolution == EvolutionId.None ? default : SystemAPI.GetComponent<TidalAuraDefinition>(catalog);
            var upgrades = SystemAPI.GetBuffer<UpgradeProgress>(player);
            float damage = definition.Damage * (1f + UpgradeProgressUtility.GetBonus(upgrades, AbilityId.TidalAura, UpgradeKey.Damage));
            float radius = math.max(0f, definition.Range * (1f + UpgradeProgressUtility.GetBonus(upgrades, AbilityId.TidalAura, UpgradeKey.Size)));
            float frequency = UpgradeProgressUtility.GetBonus(upgrades, AbilityId.TidalAura, UpgradeKey.Frequency);
            float interval = math.max(0.001f, definition.AttackInterval / math.max(0.001f, 1f + frequency));
            float dt = SystemAPI.Time.DeltaTime;
            var ability = abilities[index];
            int ticks = AdvanceTimer(ref ability, interval, dt);
            abilities[index] = ability;
            var visualState = new TidalAuraVisualState
            {
                Owner = player,
                Evolution = evolution,
                InnerRadius = radius,
                OuterRadius = evolution == EvolutionId.TidalAura_OceanStorm
                    ? radius * math.max(1f, settings.OuterRadiusMultiplier) : radius,
                WaveTicks = _waveTicks,
                TicksPerWave = math.max(1, settings.TicksPerWave),
                CooldownPhase = 1f - math.saturate(ability.CooldownRemaining / interval)
            };
            SystemAPI.SetComponent(_storage, visualState);
            if (ticks == 0 && waves.Length == 0 && evolution != EvolutionId.TidalAura_DeepPressure) return;

            state.Dependency.Complete();
            state.EntityManager.CompleteDependencyBeforeRW<Dead>();
            state.EntityManager.CompleteDependencyBeforeRW<DamageEvent>();
            state.EntityManager.CompleteDependencyBeforeRW<ForcedDisplacement>();
            var gridHandle = state.WorldUnmanaged.GetExistingUnmanagedSystem<EnemySpatialGridSystem>();
            ref var gridSystem = ref state.WorldUnmanaged.GetUnsafeSystemRef<EnemySpatialGridSystem>(gridHandle);
            gridSystem.BuildHandle.Complete();
            var grid = gridSystem.Grid.AsReadOnly();
            float2 center = SystemAPI.GetComponent<LocalTransform>(player).Position.xy;
            var health = SystemAPI.GetComponentLookup<Health>(true);
            var damageLookup = SystemAPI.GetBufferLookup<DamageEvent>();
            var dead = SystemAPI.GetComponentLookup<Dead>();
            var displacement = SystemAPI.GetComponentLookup<ForcedDisplacement>();
            if (evolution == EvolutionId.TidalAura_DeepPressure)
                TidalAuraPressure.RemoveOutside(pressure, center, radius, SystemAPI.GetComponentLookup<LocalTransform>(true), dead);

            TidalAuraWaveUtility.Advance(waves, hits, dt, grid, ref health, ref damageLookup, ref dead, ref displacement);
            if (ticks == 0) return;
            ApplyAura(player, center, radius, damage, ticks, evolution, settings, definition.DamageElement,
                grid, pressure, ref health, ref damageLookup, ref dead);
            if (evolution == EvolutionId.TidalAura_TidalWave)
                {
                SpawnWaves(waves, player, center, radius, damage, ticks, settings, definition.DamageElement);
                visualState.WaveTicks = _waveTicks;
                SystemAPI.SetComponent(_storage, visualState);
            }
        }

        private static bool IsSupportedEvolution(EvolutionId evolution)
        {
            return evolution == EvolutionId.TidalAura_OceanStorm ||
                   evolution == EvolutionId.TidalAura_TidalWave ||
                   evolution == EvolutionId.TidalAura_DeepPressure;
        }

        private void Reset(Entity player, EvolutionId evolution, DynamicBuffer<TidalAuraPressure> pressure,
            DynamicBuffer<TidalAuraWave> waves, DynamicBuffer<TidalAuraWaveHit> hits)
        {
            _owner = player;
            _previousEvolution = evolution;
            _waveTicks = 0;
            pressure.Clear(); waves.Clear(); hits.Clear();
        }

        private static int FindAbility(DynamicBuffer<AbilityState> abilities)
        {
            for (int i = 0; i < abilities.Length; i++)
                if (abilities[i].Ability == AbilityId.TidalAura) return i;
            return -1;
        }

        private static bool TryFindDefinition(DynamicBuffer<AbilityDefinition> definitions, out AbilityDefinition result)
        {
            foreach (var definition in definitions)
                if (definition.Ability == AbilityId.TidalAura) { result = definition; return true; }
            result = default;
            return false;
        }

        private static int AdvanceTimer(ref AbilityState ability, float interval, float dt)
        {
            float timer = ability.CooldownRemaining - dt;
            int ticks = timer <= 0f ? 1 + (int)math.floor(-timer / interval) : 0;
            ability.CooldownRemaining = timer + ticks * interval;
            ability.CooldownDuration = interval;
            return ticks;
        }

        private static void ApplyAura(Entity player, float2 center, float radius, float damage, int ticks,
            EvolutionId evolution, TidalAuraDefinition settings, DamageElement element,
            NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid, DynamicBuffer<TidalAuraPressure> pressure,
            ref ComponentLookup<Health> health, ref BufferLookup<DamageEvent> damageLookup, ref ComponentLookup<Dead> dead)
        {
            float range = evolution == EvolutionId.TidalAura_OceanStorm ? radius * math.max(1f, settings.OuterRadiusMultiplier) : radius;
            using NativeList<EnemySpatialEntry> targets = new(Allocator.Temp);
            SpatialQuery.CollectInRadius(grid, center, range, targets);
            foreach (var entry in targets)
            {
                Entity target = entry.Entity;
                if (!dead.HasComponent(target) || !DamageUtility.IsDamageable(target, ref health, ref damageLookup, ref dead)) continue;
                float distance = math.distance(center, entry.Position);
                float multiplier = ticks;
                if (evolution == EvolutionId.TidalAura_OceanStorm && distance - entry.Radius > radius)
                    multiplier *= math.saturate(settings.OuterDamageMultiplier);
                if (evolution == EvolutionId.TidalAura_DeepPressure)
                {
                    if (distance > radius) continue;
                    multiplier = TidalAuraPressure.Accumulate(pressure, target, ticks, entry.Radius, settings);
                }
                DamageUtility.TryAddDamage(target, ref health, ref damageLookup, ref dead,
                    new DamageEvent { Source = player, Amount = damage * multiplier, Element = element });
            }
        }

        private void SpawnWaves(DynamicBuffer<TidalAuraWave> waves, Entity player, float2 center, float radius,
            float damage, int ticks, TidalAuraDefinition settings, DamageElement element)
        {
            int period = math.max(1, settings.TicksPerWave);
            _waveTicks += ticks;
            while (_waveTicks >= period)
            {
                _waveTicks -= period;
                waves.Add(new TidalAuraWave
                {
                    Id = ++_waveId, Source = player, Center = center, MaxRadius = radius * math.max(1f, settings.WaveRadiusMultiplier),
                    Speed = math.max(0.01f, settings.WaveSpeed), Damage = damage * math.max(0f, settings.WaveDamageMultiplier),
                    Element = element, KnockbackDistance = settings.KnockbackDistance, KnockbackSpeed = settings.KnockbackSpeed
                });
            }
        }
    }
}
