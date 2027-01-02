using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace ShamanSurvivor.Runtime
{
    public static class EnemyAttackExecutionUtility
    {
        public static void Advance(Entity entity, ref EnemyAttackState current, ref LocalTransform transform,
            DynamicBuffer<EnemyAttackDefinition> definitions, float bodyRadius, float2 playerPosition,
            float playerRadius, float dt, double now, in ArenaBounds arena, NativeArray<StoneWall> walls,
            DynamicBuffer<DamageEvent> damage, ref ComponentLookup<ContactDamage> contactLookup,
            EntityCommandBuffer ecb)
        {
            if (current.Index < 0 || current.Index >= definitions.Length)
            {
                EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                return;
            }
            var definition = definitions[current.Index];
            if (definition.AttackType == EnemyAttackType.TargetedArea)
            {
                AdvanceTargetedArea(entity, ref current, definitions, definition, playerPosition,
                    playerRadius, dt, now, damage, ref contactLookup, ecb);
                return;
            }
            float2 position = transform.Position.xy;
            if (EnemyAttackStateUtility.OccupiesSlot(current.Phase) && EnemyAttackLifecycleUtility.PathInvalid(current, position))
            {
                current.BlockContactThisFrame = current.Phase == EnemyAttackPhase.Active;
                EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                return;
            }
            switch (current.Phase)
            {
                case EnemyAttackPhase.Windup:
                    if (definition.AttackType == EnemyAttackType.Projectile)
                    {
                        current.Remaining -= dt;
                        if (current.Remaining <= 0f)
                        {
                            EnemyProjectileSpawnUtility.Spawn(ecb, entity, current, definition);
                            EnemyAttackLifecycleUtility.Recover(ref current, definitions, definition, now);
                        }
                        break;
                    }
                    current.PathLength = EnemyDashUtility.ClipDistance(position, current.Direction,
                        current.PathLength, bodyRadius, arena, walls);
                    if (current.PathLength <= 0.001f)
                    {
                        EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                        return;
                    }
                    current.Remaining -= dt;
                    if (current.Remaining <= 0f)
                    {
                        current.Phase = EnemyAttackPhase.Active;
                        current.Remaining = definition.ActiveDuration;
                        current.BlockContactThisFrame = true;
                    }
                    break;
                case EnemyAttackPhase.Active:
                    current.BlockContactThisFrame = true;
                    if (definition.AttackType == EnemyAttackType.Dash)
                        AdvanceDash(entity, ref current, ref transform, definitions, definition, bodyRadius,
                            playerPosition, playerRadius, dt, now, arena, walls, damage, ref contactLookup);
                    else if (definition.AttackType == EnemyAttackType.LineStrike)
                        AdvanceLine(entity, ref current, definitions, definition, bodyRadius, playerPosition,
                            playerRadius, dt, now, arena, walls, damage, ref contactLookup);
                    else
                        EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                    break;
                case EnemyAttackPhase.Recovery:
                    current.Remaining -= dt;
                    if (current.Remaining <= 0f)
                        EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                    break;
            }
        }

        private static void AdvanceTargetedArea(Entity entity, ref EnemyAttackState current,
            DynamicBuffer<EnemyAttackDefinition> definitions, in EnemyAttackDefinition definition,
            float2 playerPosition, float playerRadius, float dt, double now,
            DynamicBuffer<DamageEvent> damage, ref ComponentLookup<ContactDamage> contactLookup,
            EntityCommandBuffer ecb)
        {
            switch (current.Phase)
            {
                case EnemyAttackPhase.Windup:
                    current.Remaining -= dt;
                    if (current.Remaining > 0f) return;
                    current.Phase = EnemyAttackPhase.Active;
                    current.Remaining = definition.ActiveDuration;
                    current.BlockContactThisFrame = true;
                    TryHit(entity, ref current, definition, current.TargetPosition, current.TargetPosition,
                        playerPosition, playerRadius, dt, damage, ref contactLookup);
                    Entity impact = ecb.CreateEntity();
                    ecb.AddComponent(impact, new EnemyAttackImpactEvent
                    {
                        Prefab = definition.AttackVFX,
                        TelegraphColors = definition.TelegraphColors,
                        Position = current.TargetPosition,
                        Radius = current.HitRadius,
                        StartedAt = now,
                        EndsAt = now + definition.ActiveDuration
                    });
                    break;
                case EnemyAttackPhase.Active:
                    current.BlockContactThisFrame = true;
                    current.Remaining -= dt;
                    if (current.Remaining <= 0f)
                        EnemyAttackLifecycleUtility.Recover(ref current, definitions, definition, now);
                    break;
                case EnemyAttackPhase.Recovery:
                    current.Remaining -= dt;
                    if (current.Remaining <= 0f)
                        EnemyAttackLifecycleUtility.Finish(ref current, definitions, now);
                    break;
            }
        }

        private static void AdvanceDash(Entity entity, ref EnemyAttackState current, ref LocalTransform transform,
            DynamicBuffer<EnemyAttackDefinition> definitions, in EnemyAttackDefinition definition, float bodyRadius,
            float2 playerPosition, float playerRadius, float dt, double now, in ArenaBounds arena,
            NativeArray<StoneWall> walls, DynamicBuffer<DamageEvent> damage, ref ComponentLookup<ContactDamage> contactLookup)
        {
            float2 position = transform.Position.xy;
            float timeStep = math.min(dt, math.max(0f, current.Remaining));
            float remainingDistance = math.max(0f, current.PathLength - current.Travelled);
            float requested = math.min(remainingDistance, current.PathLength * timeStep / definition.ActiveDuration);
            float available = EnemyDashUtility.ClipDistance(position, current.Direction, remainingDistance, bodyRadius, arena, walls);
            current.PathLength = current.Travelled + available;
            float step = math.min(requested, available);
            float2 end = position + current.Direction * step;
            if (step > 0f)
            {
                float3 next = transform.Position;
                next.xy = end;
                transform.Position = next;
                current.Travelled += step;
                TryHit(entity, ref current, definition, position, end, playerPosition, playerRadius, dt, damage, ref contactLookup);
            }
            current.Remaining -= timeStep;
            if (current.Remaining <= 0f || step < requested - 0.00001f || current.Travelled >= current.PathLength - 0.00001f)
                EnemyAttackLifecycleUtility.Recover(ref current, definitions, definition, now);
        }


        private static void AdvanceLine(Entity entity, ref EnemyAttackState current,
            DynamicBuffer<EnemyAttackDefinition> definitions, in EnemyAttackDefinition definition, float bodyRadius,
            float2 playerPosition, float playerRadius, float dt, double now, in ArenaBounds arena,
            NativeArray<StoneWall> walls, DynamicBuffer<DamageEvent> damage, ref ComponentLookup<ContactDamage> contactLookup)
        {
            current.PathLength = EnemyDashUtility.ClipDistance(current.Start, current.Direction,
                current.PathLength, bodyRadius, arena, walls);
            if (current.PathLength <= 0.001f)
            {
                EnemyAttackLifecycleUtility.Recover(ref current, definitions, definition, now);
                return;
            }
            float2 end = current.Start + current.Direction * current.PathLength;
            TryHit(entity, ref current, definition, current.Start, end, playerPosition, playerRadius, dt, damage, ref contactLookup);
            current.Remaining -= math.min(dt, math.max(0f, current.Remaining));
            if (current.Remaining <= 0f)
                EnemyAttackLifecycleUtility.Recover(ref current, definitions, definition, now);
        }

        private static void TryHit(Entity entity, ref EnemyAttackState current, in EnemyAttackDefinition definition,
            float2 start, float2 end, float2 playerPosition, float playerRadius, float dt,
            DynamicBuffer<DamageEvent> damage, ref ComponentLookup<ContactDamage> contactLookup)
        {
            if (current.HitPlayer || !EnemyDashUtility.HitsPlayer(start, end, current.HitRadius, playerPosition, playerRadius))
                return;
            current.HitPlayer = true;
            if (definition.Damage <= 0f) return;
            damage.Add(new DamageEvent { Source = entity, Amount = definition.Damage, Element = DamageElement.Physical });
            if (!contactLookup.HasComponent(entity)) return;
            var contact = contactLookup[entity];
            contact.CooldownRemaining = math.max(contact.CooldownRemaining, contact.Interval + dt);
            contactLookup[entity] = contact;
        }
    }
}
