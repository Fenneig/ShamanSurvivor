using System;
using ShamanSurvivor.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [UpdateInGroup(typeof(GameAbilitySystemGroup))]
    public partial struct LightningShieldOrbitSystem : ISystem
    {
        private const double TWO_PI = Math.PI * 2.0;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<AbilityCatalogTag>();
            state.RequireForUpdate<LightningShieldDefinition>();
        }

        public void OnUpdate(ref SystemState state)
        {
            state.Dependency.Complete();

            EntityManager em = state.EntityManager;
            Entity player = SystemAPI.GetSingletonEntity<PlayerTag>();
            Entity catalog = SystemAPI.GetSingletonEntity<AbilityCatalogTag>();
            int abilityIndex = FindAbilityIndex(em, player);

            if (abilityIndex < 0 || !TryGetDefinition(em, catalog, out var definition))
            {
                DeactivateShield(em, player);
                return;
            }

            LightningOrb orb = BuildOrb(em, player, catalog, definition);
            LightningShieldOrbitState orbit = em.GetComponentData<LightningShieldOrbitState>(player);

            double angularSpeed = GetAngularSpeed(em, player, definition);
            AdvanceOrbit(ref orbit, ref orb, angularSpeed, SystemAPI.Time.DeltaTime);
            EnsurePoolCapacity(em, player, orb.OrbCount);
            UpdateOrbs(em, player, orb);

            em.SetComponentData(player, orbit);
            UpdateAbilityState(em, player, abilityIndex);
        }

        private static int FindAbilityIndex(EntityManager em, Entity player)
        {
            var abilities = em.GetBuffer<AbilityState>(player, true);
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i].Ability == AbilityId.LightningShield)
                    return i;
            }

            return -1;
        }

        private static bool TryGetDefinition(EntityManager em, Entity catalog, out AbilityDefinition result)
        {
            var definitions = em.GetBuffer<AbilityDefinition>(catalog, true);
            foreach (var definition in definitions)
            {
                if (definition.Ability != AbilityId.LightningShield)
                    continue;

                result = definition;
                return true;
            }

            result = default;
            return false;
        }

        private static LightningOrb BuildOrb(EntityManager em, Entity player, Entity catalog, in AbilityDefinition definition)
        {
            var shield = em.GetComponentData<LightningShieldDefinition>(catalog);
            var upgrades = em.GetBuffer<UpgradeProgress>(player, true);
            EvolutionId evolution = GetEvolution(em, player);
            float sizeMultiplier = 1f + GetBonus(upgrades, UpgradeKey.Size);

            return new LightningOrb
            {
                Owner = player,
                OrbCount = GetOrbCount(shield, GetBonus(upgrades, UpgradeKey.Quantity), evolution),
                ToCenter = em.GetComponentData<LocalTransform>(player).Position.xy,
                OrbitRadius = shield.OrbitRadius * sizeMultiplier,
                HitRadius = shield.OrbHitRadius * sizeMultiplier,
                Damage = definition.Damage * (1f + GetBonus(upgrades, UpgradeKey.Damage)),
                Element = definition.DamageElement,
                Evolution = evolution
            };
        }

        private static EvolutionId GetEvolution(EntityManager em, Entity player)
        {
            if (!em.HasBuffer<EvolvedAbility>(player))
                return EvolutionId.None;

            return AbilityEvolutionUtility.GetEvolution(em.GetBuffer<EvolvedAbility>(player, true), AbilityId.LightningShield);
        }

        private static float GetBonus(DynamicBuffer<UpgradeProgress> upgrades, UpgradeKey key) => 
            UpgradeProgressUtility.GetBonus(upgrades, AbilityId.LightningShield, key);

        private static int GetOrbCount(in LightningShieldDefinition shield, float quantityBonus, EvolutionId evolution)
        {
            int count = math.max(1, shield.BaseOrbCount + (int)math.round(quantityBonus));
            if (evolution == EvolutionId.LightningShield_ElectricBarrier)
                count *= math.max(1, shield.BarrierOrbMultiplier);

            return count;
        }

        private static double GetAngularSpeed(EntityManager em, Entity player, in AbilityDefinition definition)
        {
            float frequencyBonus = GetBonus(em.GetBuffer<UpgradeProgress>(player, true), UpgradeKey.Frequency);
            float period = math.max(0.01f, definition.AttackInterval / math.max(0.01f, 1f + frequencyBonus));
            return TWO_PI / period;
        }

        private static void AdvanceOrbit(ref LightningShieldOrbitState orbit, ref LightningOrb orb, double angularSpeed, float deltaTime)
        {
            double previousAngle = orbit.TotalAngle;
            orbit.TotalAngle += angularSpeed * deltaTime;

            bool resetSweep = !orbit.Initialized || orbit.PreviousCount != orb.OrbCount || math.abs(orbit.PreviousRadius - orb.OrbitRadius) > 0.001f;

            orb.FromAngle = resetSweep ? orbit.TotalAngle : previousAngle;
            orb.FromCenter = resetSweep ? orb.ToCenter : orbit.PreviousPlayerPosition;
            orb.ToAngle = orbit.TotalAngle;

            orbit.PreviousPlayerPosition = orb.ToCenter;
            orbit.PreviousCount = orb.OrbCount;
            orbit.PreviousRadius = orb.OrbitRadius;
            orbit.Initialized = true;
        }

        private static void UpdateOrbs(EntityManager em, Entity player, LightningOrb orb)
        {
            var pool = em.GetBuffer<LightningOrbReference>(player, true);
            for (int i = 0; i < pool.Length; i++)
            {
                Entity entity = pool[i].Value;
                bool active = i < orb.OrbCount;
                SetOrbActive(em, entity, active);

                if (!active)
                    continue;

                orb.Slot = i;
                em.SetComponentData(entity, orb);
                float2 position = GetOrbitPosition(orb);
                em.SetComponentData(entity, LocalTransform.FromPosition(new float3(position, 0f)));
            }
        }

        private static void SetOrbActive(EntityManager em, Entity entity, bool active)
        {
            if (em.IsComponentEnabled<LightningOrbActive>(entity) == active)
                return;

            em.SetComponentEnabled<LightningOrbActive>(entity, active);
            
            if (!active)
                return;

            em.GetBuffer<LightningOrbHit>(entity).Clear();
            em.SetComponentData(entity, new LightningOrbEvolutionState());
        }

        private static float2 GetOrbitPosition(in LightningOrb orb)
        {
            double angle = orb.ToAngle + TWO_PI * orb.Slot / orb.OrbCount;
            return orb.ToCenter + new float2((float)Math.Cos(angle), (float)Math.Sin(angle)) * orb.OrbitRadius;
        }

        private static void EnsurePoolCapacity(EntityManager em, Entity player, int requiredCount)
        {
            int count = em.GetBuffer<LightningOrbReference>(player, true).Length;
            
            while (count < requiredCount)
            {
                Entity orb = CreateOrb(em, player);
                var pool = em.GetBuffer<LightningOrbReference>(player);
                pool.Add(new LightningOrbReference { Value = orb });
                count++;
            }
        }

        private static Entity CreateOrb(EntityManager em, Entity player)
        {
            Entity orb = em.CreateEntity(
                typeof(LightningOrb),
                typeof(LightningOrbActive),
                typeof(LightningOrbHit),
                typeof(LightningOrbEvolutionState),
                typeof(LocalTransform));

            em.SetComponentEnabled<LightningOrbActive>(orb, false);
            em.SetComponentData(orb, new LightningOrb { Owner = player });
            return orb;
        }

        private static void DeactivateShield(EntityManager em, Entity player)
        {
            var pool = em.GetBuffer<LightningOrbReference>(player, true);
            
            foreach (var reference in pool)
                SetOrbActive(em, reference.Value, false);

            var orbit = em.GetComponentData<LightningShieldOrbitState>(player);
            orbit.Initialized = false;
            em.SetComponentData(player, orbit);
        }

        private static void UpdateAbilityState(EntityManager em, Entity player, int abilityIndex)
        {
            var abilities = em.GetBuffer<AbilityState>(player);
            AbilityState ability = abilities[abilityIndex];
            ability.CooldownDuration = 1f;
            ability.CooldownRemaining = 0f;
            abilities[abilityIndex] = ability;
        }
    }
}
