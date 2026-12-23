using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public static class ChainLightningEvolutionUtility
    {
        internal static ChainLightningCast Create(Entity source, EvolutionId evolution, ChainLightningDefinition settings,
            int maxHits, float damage, DamageElement element)
        {
            float interval = settings.JumpInterval > 0f ? settings.JumpInterval : 0.035f;
            if (evolution == EvolutionId.ChainLightning_ForkedLightning) maxHits += math.clamp(settings.ForkAdditionalJumps, 0, 32);
            return new ChainLightningCast { Source = source, Evolution = evolution, Settings = settings, MaxHits = maxHits,
                Damage = damage, Element = element, Interval = interval, Remaining = interval };
        }

        internal static bool Start(ref ChainLightningCast cast, float2 origin, EnemySpatialEntry target,
            ref ChainLightningCastContext context, NativeList<EnemySpatialEntry> candidates)
        {
            target.Position = context.Position(target);
            if (!context.Hit(cast.Source, target, origin, 0, cast.Damage, cast.Element)) return false;
            cast.Visited.Add(target.Entity);
            cast.Front.Add(target);
            if (cast.MaxHits > 1) return true;
            Finish(ref cast, target.Position, ref context, candidates);
            return false;
        }

        internal static bool Advance(ref ChainLightningCast cast, ref ChainLightningCastContext context,
            NativeList<EnemySpatialEntry> candidates)
        {
            cast.Step++;
            bool fork = cast.Evolution == EvolutionId.ChainLightning_ForkedLightning;
            int limit = fork ? math.clamp(cast.Settings.ForkMaxBranches, 1, 8) : 1;
            int extra = math.max(0, limit - cast.Front.Length);
            int first = math.max(1, cast.Settings.ForkFirstBranchStep);
            int interval = math.max(1, cast.Settings.ForkBranchInterval);
            bool split = fork && cast.Step >= first && (cast.Step - first) % interval == 0;
            FixedList512Bytes<EnemySpatialEntry> next = default;
            float2 last = default;
            for (int i = 0; i < cast.Front.Length; i++)
            {
                float2 from = context.Position(cast.Front[i]);
                last = from;
                SpatialQuery.CollectInRadius(context.Grid, from, cast.Settings.JumpRange, candidates);
                int count = 1;
                if (split && extra > 0) { count = 2; extra--; }
                int successful = 0;
                for (int j = 0; j < count; j++)
                {
                    if (!TryNearest(ref cast, from, ref context, candidates, out var target)) break;
                    cast.Visited.Add(target.Entity);
                    float damage = fork ? cast.Damage * cast.Settings.ForkDamageMultiplier : cast.Damage;
                    if (!context.Hit(cast.Source, target, from, cast.Step, damage, cast.Element)) continue;
                    next.Add(target);
                    successful++;
                    last = target.Position;
                }
                if (successful == 2) context.Effect(ChainLightningEffectKind.Split, from, cast.Step);
            }
            cast.Front = next;
            if (next.Length > 0 && cast.Step + 1 < cast.MaxHits) return true;
            Finish(ref cast, last, ref context, candidates);
            return false;
        }

        private static bool TryNearest(ref ChainLightningCast cast, float2 from, ref ChainLightningCastContext context,
            NativeList<EnemySpatialEntry> candidates, out EnemySpatialEntry target)
        {
            target = default;
            float best = cast.Settings.JumpRange * cast.Settings.JumpRange;
            bool found = false;
            for (int i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (!context.IsDamageable(candidate.Entity)) continue;
                bool visited = false;
                for (int j = 0; j < cast.Visited.Length; j++)
                    if (cast.Visited[j] == candidate.Entity) { visited = true; break; }
                if (visited) continue;
                candidate.Position = context.Position(candidate);
                float distance = math.distancesq(from, candidate.Position);
                if (distance > best || (found && distance == best)) continue;
                best = distance; target = candidate; found = true;
            }
            return found;
        }

        private static void Finish(ref ChainLightningCast cast, float2 position, ref ChainLightningCastContext context,
            NativeList<EnemySpatialEntry> candidates)
        {
            if (cast.Evolution != EvolutionId.ChainLightning_LightningStrike) return;
            float radius = cast.Settings.StrikeRadius;
            context.Effect(ChainLightningEffectKind.Strike, position, cast.Step, radius);
            SpatialQuery.CollectInRadius(context.Grid, position, radius, candidates);
            for (int i = 0; i < candidates.Length; i++)
            {
                var target = candidates[i];
                if (!context.IsDamageable(target.Entity) || math.distancesq(position, context.Position(target)) > radius * radius) continue;
                DamageUtility.TryAddDamage(target.Entity, ref context.Health, ref context.Damage, ref context.Dead,
                    new DamageEvent { Source = cast.Source, Amount = cast.Damage * cast.Settings.StrikeDamageMultiplier, Element = cast.Element });
            }
        }
    }
}
