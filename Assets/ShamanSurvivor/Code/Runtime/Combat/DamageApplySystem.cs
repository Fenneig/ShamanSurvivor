using ShamanSurvivor.Shared;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    [BurstCompile]
    [UpdateInGroup(typeof(GameCombatSystemGroup))]
    [UpdateAfter(typeof(ContactDamageSystem))]
    public partial struct DamageApplySystem : ISystem
    {
        private struct ElementDamage
        {
            public DamageElement Element;
            public float Amount;
        }

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<Health>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var visualLookup = SystemAPI.GetBufferLookup<DamageNumberVisualEvent>();
            var transformLookup = SystemAPI.GetComponentLookup<LocalTransform>(true);
            state.Dependency.Complete();

            bool hasQueue = SystemAPI.TryGetSingletonEntity<PresentationEventQueueTag>(out Entity queue)
                && visualLookup.HasBuffer(queue);
            DynamicBuffer<DamageNumberVisualEvent> visualEvents = default;
            if (hasQueue)
                visualEvents = visualLookup[queue];

            var elementTotals = new NativeList<ElementDamage>(4, Allocator.Temp);

            foreach (var (health, damageEvent, entity) in
                     SystemAPI.Query<RefRW<Health>, DynamicBuffer<DamageEvent>>().WithEntityAccess())
            {
                if (damageEvent.Length == 0)
                    continue;

                float totalDamage = 0f;
                bool show = hasQueue && transformLookup.HasComponent(entity);
                elementTotals.Clear();

                for (int i = 0; i < damageEvent.Length; i++)
                {
                    DamageEvent damage = damageEvent[i];
                    if (damage.Amount <= 0f)
                        continue;

                    totalDamage += damage.Amount;
                    if (!show)
                        continue;

                    int index = 0;
                    for (; index < elementTotals.Length; index++)
                    {
                        if (elementTotals[index].Element == damage.Element)
                            break;
                    }

                    if (index == elementTotals.Length)
                        elementTotals.Add(new ElementDamage { Element = damage.Element, Amount = damage.Amount });
                    else
                    {
                        ElementDamage entry = elementTotals[index];
                        entry.Amount += damage.Amount;
                        elementTotals[index] = entry;
                    }
                }

                float previousHealth = health.ValueRO.Current;
                float nextHealth = math.max(0f, previousHealth - totalDamage);
                health.ValueRW.Current = nextHealth;
                float appliedDamage = previousHealth - nextHealth;

                if (show && appliedDamage > 0f && elementTotals.Length > 0)
                {
                    ElementDamage dominant = elementTotals[0];
                    for (int i = 1; i < elementTotals.Length; i++)
                    {
                        if (elementTotals[i].Amount > dominant.Amount)
                            dominant = elementTotals[i];
                    }

                    float3 newPosition = new float3(transformLookup[entity].Position.xy.x, transformLookup[entity].Position.xy.y, 0);

                    visualEvents.Add(new DamageNumberVisualEvent
                    {
                        Position = newPosition,
                        Amount = appliedDamage,
                        Element = dominant.Element
                    });
                }

                damageEvent.Clear();
            }
            elementTotals.Dispose();
        }
    }
}
