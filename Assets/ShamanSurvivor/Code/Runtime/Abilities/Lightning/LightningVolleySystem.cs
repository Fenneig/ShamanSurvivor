using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    internal static class LightningVolleyDefault
    {
        public const int ProjectilesPerVolley = 3;
        public const float SpacingAsCooldownFraction = 0.20f;
        public const float DamagePerShotFraction = 0.55f;
    }
    
    [BurstCompile]
    [UpdateInGroup(typeof(GameAbilitySystemGroup))]
    [UpdateAfter(typeof(ProjectileAbilitySystem))]
    public partial struct LightningVolleySystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<LightningVolleyPending>();
            state.RequireForUpdate<BeginInitializationEntityCommandBufferSystem.Singleton>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float deltaTime = SystemAPI.Time.DeltaTime;
            EntityCommandBuffer ecb = SystemAPI
                .GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);

            foreach (var (pendingRef, pendingEntity) in
                     SystemAPI.Query<RefRW<LightningVolleyPending>>().WithEntityAccess())
            {
                LightningVolleyPending pending = pendingRef.ValueRO;

                if (!state.EntityManager.Exists(pending.Source) ||
                    !state.EntityManager.HasComponent<LocalTransform>(pending.Source) ||
                    !state.EntityManager.Exists(pending.ProjectilePrefab) ||
                    !state.EntityManager.HasComponent<LocalTransform>(pending.ProjectilePrefab))
                {
                    ecb.DestroyEntity(pendingEntity);
                    continue;
                }

                pending.TimeUntilNextShot -= deltaTime;

                while (pending.ShotsRemaining > 0 && pending.TimeUntilNextShot <= 0f)
                {
                    float3 playerPosition = SystemAPI.GetComponent<LocalTransform>(pending.Source).Position;
                    LocalTransform prefabTransform =
                        SystemAPI.GetComponent<LocalTransform>(pending.ProjectilePrefab);

                    LightningVolleySpawnUtility.Spawn(ecb, in pending, in prefabTransform, playerPosition);

                    pending.ShotsRemaining--;
                    pending.TimeUntilNextShot += pending.ShotInterval;
                }

                if (pending.ShotsRemaining == 0)
                    ecb.DestroyEntity(pendingEntity);
                else
                    pendingRef.ValueRW = pending;
            }
        }
    }
}
