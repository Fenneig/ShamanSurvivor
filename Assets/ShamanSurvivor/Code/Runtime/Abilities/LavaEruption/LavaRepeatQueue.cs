using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    public struct LavaRepeatQueue
    {
        private NativeList<PendingLavaBlast> _pending;
        private uint _nextId;

        public void Initialize() => _pending = new NativeList<PendingLavaBlast>(Allocator.Persistent);
        public void Dispose()
        {
            if (_pending.IsCreated)
                _pending.Dispose();
        }

        public void Schedule(LavaBlast blast, in LavaEvolutionDefinition settings,
            DynamicBuffer<LavaImpactVisualEvent> events)
        {
            blast.Radius *= settings.RepeatRadiusMultiplier;
            blast.Damage *= settings.RepeatDamageMultiplier;
            float delay = math.max(0.01f, settings.RepeatDelay);
            uint id = ++_nextId;
            _pending.Add(new PendingLavaBlast { Blast = blast, RemainingDelay = delay, VisualId = id });
            LavaBlastUtility.Emit(events, blast, LavaImpactVisualKind.RepeatCharge, id, delay);
        }

        public void Advance(float dt, NativeParallelMultiHashMap<int2, EnemySpatialEntry>.ReadOnly grid,
            NativeList<EnemySpatialEntry> targets, ref LavaDamageContext damage,
            DynamicBuffer<LavaImpactVisualEvent> events)
        {
            // Stable order for detonations due on the same update; compact once.
            int remaining = 0;
            for (int i = 0; i < _pending.Length; i++)
            {
                PendingLavaBlast pending = _pending[i];
                pending.RemainingDelay -= dt;
                if (pending.RemainingDelay > 0f)
                {
                    _pending[remaining++] = pending;
                    continue;
                }
                LavaBlastUtility.ApplyImpact(pending.Blast, grid, targets, ref damage);
                LavaBlastUtility.Emit(events, pending.Blast, LavaImpactVisualKind.RepeatBlast, pending.VisualId);
            }
            _pending.ResizeUninitialized(remaining);
        }
    }
}
