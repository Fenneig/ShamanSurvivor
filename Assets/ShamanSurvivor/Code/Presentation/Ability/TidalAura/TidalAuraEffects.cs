using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Pool;

namespace ShamanSurvivor.Presentation
{
    internal sealed class TidalAuraEffects
    {
        private readonly ObjectPool<TidalSurgeWaveView> _wavePool;
        private readonly ObjectPool<DeepPressureEffectView> _pressurePool;
        private readonly Dictionary<int, TidalSurgeWaveView> _waves = new();
        private readonly Dictionary<Entity, DeepPressureEffectView> _pressure = new();
        private readonly HashSet<int> _visibleWaves = new();
        private readonly HashSet<Entity> _visiblePressure = new();
        private readonly List<int> _removedWaves = new();
        private readonly List<Entity> _removedPressure = new();

        public TidalAuraEffects(TidalSurgeWaveView wavePrefab, DeepPressureEffectView pressurePrefab, Transform root,
            int maxPressure)
        {
            if (wavePrefab != null)
                _wavePool = new ObjectPool<TidalSurgeWaveView>(
                    () => Object.Instantiate(wavePrefab, root), null, view => view.Hide(),
                    view => Object.Destroy(view.gameObject), false, 4, 32);
            if (pressurePrefab != null)
                _pressurePool = new ObjectPool<DeepPressureEffectView>(
                    () => Object.Instantiate(pressurePrefab, root), null, view => view.Hide(),
                    view => Object.Destroy(view.gameObject), false, 16, Mathf.Max(1, maxPressure));
        }

        public void RenderWaves(DynamicBuffer<TidalAuraWave> waves, Entity owner, float z, float dt)
        {
            if (_wavePool == null) return;
            _visibleWaves.Clear();
            foreach (var wave in waves)
            {
                if (wave.Source != owner) continue;
                _visibleWaves.Add(wave.Id);
                Vector3 center = new(wave.Center.x, wave.Center.y, z);
                if (!_waves.TryGetValue(wave.Id, out var view))
                {
                    view = _wavePool.Get();
                    view.Begin(center);
                    _waves.Add(wave.Id, view);
                }

                view.Render(center, wave.Radius, wave.MaxRadius, dt);
            }

            ReleaseMissing(_waves, _visibleWaves, _removedWaves, _wavePool);
        }

        public void RenderPressure(DynamicBuffer<TidalAuraPressure> pressure, EntityManager em, int maxVisible, float z,
            float dt)
        {
            if (_pressurePool == null) return;
            _visiblePressure.Clear();
            // Preserve already visible targets first to avoid flicker at the effect limit.
            foreach (var entry in pressure)
            {
                if (_visiblePressure.Count >= maxVisible) break;
                if (_pressure.ContainsKey(entry.Target) && IsVisible(em, entry.Target))
                    _visiblePressure.Add(entry.Target);
            }

            foreach (var entry in pressure)
            {
                if (_visiblePressure.Count >= maxVisible) break;
                if (IsVisible(em, entry.Target))
                    _visiblePressure.Add(entry.Target);
            }

            ReleaseMissing(_pressure, _visiblePressure, _removedPressure, _pressurePool);
            foreach (var entry in pressure)
            {
                if (!_visiblePressure.Contains(entry.Target)) continue;
                var position = em.GetComponentData<LocalTransform>(entry.Target).Position;
                Vector3 center = new(position.x, position.y, z);
                if (!_pressure.TryGetValue(entry.Target, out var view))
                {
                    view = _pressurePool.Get();
                    view.Begin(center);
                    _pressure.Add(entry.Target, view);
                }

                view.Render(center, entry.TargetRadius, entry.Ticks, dt);
            }
        }

        public void Clear()
        {
            _visibleWaves.Clear();
            _visiblePressure.Clear();
            ReleaseMissing(_waves, _visibleWaves, _removedWaves, _wavePool);
            ReleaseMissing(_pressure, _visiblePressure, _removedPressure, _pressurePool);
        }

        public void Dispose()
        {
            Clear();
            _wavePool?.Dispose();
            _pressurePool?.Dispose();
        }

        private static bool IsVisible(EntityManager em, Entity target)
        {
            return em.Exists(target) && em.HasComponent<LocalTransform>(target) &&
                   em.HasComponent<Dead>(target) && !em.IsComponentEnabled<Dead>(target);
        }

        private static void ReleaseMissing<TKey, TView>(Dictionary<TKey, TView> active, HashSet<TKey> visible,
            List<TKey> removed, ObjectPool<TView> pool) where TView : class
        {
            if (pool == null) return;
            removed.Clear();
            foreach (var pair in active)
                if (!visible.Contains(pair.Key))
                    removed.Add(pair.Key);
            foreach (var key in removed)
            {
                pool.Release(active[key]);
                active.Remove(key);
            }
        }
    }
}