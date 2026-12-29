using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(EnemyMovementSystem))]
    [UpdateAfter(typeof(EnemyAttackSystem))]
    [UpdateBefore(typeof(DamageApplySystem))]
    public partial struct ContactDamageSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<PlayerTag>();
            state.RequireForUpdate<ContactDamage>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float deltaTime = SystemAPI.Time.DeltaTime;
            var stunLookup = SystemAPI.GetComponentLookup<Stun>(true);
            var displacementLookup = SystemAPI.GetComponentLookup<ForcedDisplacement>(true);
            var attackLookup = SystemAPI.GetComponentLookup<EnemyAttackState>(true);
            Entity playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
            HitRadius playerRadius = SystemAPI.GetComponent<HitRadius>(playerEntity);
            DynamicBuffer<DamageEvent> playerDamageBuffer = SystemAPI.GetBuffer<DamageEvent>(playerEntity);
            float2 playerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position.xy;

            foreach (var (transform, enemyRadius, contactDamage, entity) in SystemAPI.Query<
                         RefRO<LocalTransform>, RefRO<HitRadius>, RefRW<ContactDamage>>()
                         .WithAll<EnemyTag>().WithNone<Dead>().WithEntityAccess())
            {
                ref ContactDamage damage = ref contactDamage.ValueRW;
                damage.CooldownRemaining = math.max(0f, damage.CooldownRemaining - deltaTime);
                if (attackLookup.HasComponent(entity))
                {
                    var attack = attackLookup[entity];
                    if (attack.Phase == EnemyAttackPhase.Active || attack.BlockContactThisFrame)
                        continue;
                }
                if (StunUtility.IsActive(entity, stunLookup)) continue;
                if (displacementLookup.HasComponent(entity) && displacementLookup[entity].BlocksContactDamage)
                    continue;
                if (damage.CooldownRemaining > 0f)
                    continue;
                float2 enemyPosition = transform.ValueRO.Position.xy;
                float radius = playerRadius.Value + enemyRadius.ValueRO.Value;
                float distanceSq = math.distancesq(playerPosition, enemyPosition);
                if (distanceSq > radius * radius)
                    continue;
                playerDamageBuffer.Add(new DamageEvent
                {
                    Source = entity,
                    Amount = damage.Damage,
                    Element = DamageElement.Physical
                });
                damage.CooldownRemaining = damage.Interval;
            }
        }
    }
}
