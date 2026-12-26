using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class ProjectilePresenter : MonoBehaviour
    {
        [SerializeField] private ProjectileVisualCatalog _catalog;
        [SerializeField, Min(0)] private int _prewarmPerPrefab = 8;
        [SerializeField, Min(1)] private int _maxActive = 256;
        [SerializeField] private float _zPosition = -0.15f;
        [SerializeField] private bool _showTails = true;

        private struct ActiveView
        {
            public ProjectileView Prefab;
            public ProjectileView View;
        }

        private readonly Dictionary<(AbilityId, EvolutionId, byte), ProjectileView> _prefabs = new();
        private readonly Dictionary<ProjectileView, Stack<ProjectileView>> _pools = new();
        private readonly Dictionary<Entity, ActiveView> _active = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _missing = new();
        private World _world;
        private EntityManager _manager;
        private EntityQuery _query;
        private EntityQuery _flowQuery;

        private void Awake()
        {
            if (_catalog == null) return;
            foreach (var entry in _catalog.Entries)
            {
                if (entry.Prefab == null) continue;
                _prefabs[(entry.Ability, entry.Evolution, entry.Variant)] = entry.Prefab;
                if (_pools.ContainsKey(entry.Prefab)) continue;
                var pool = new Stack<ProjectileView>();
                _pools.Add(entry.Prefab, pool);
                for (int i = 0; i < Mathf.Min(_prewarmPerPrefab, _maxActive); i++)
                    pool.Push(CreateView(entry.Prefab));
            }
        }

        private void LateUpdate()
        {
            if (!TryInitialize()) return;
            float dt = IsPlaying() ? Time.deltaTime : 0f;
            using var entities = _query.ToEntityArray(Allocator.Temp);
            using var visuals = _query.ToComponentDataArray<ProjectileVisual>(Allocator.Temp);
            using var transforms = _query.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var projectiles = _query.ToComponentDataArray<Projectile>(Allocator.Temp);
            using var modifiers = _query.ToComponentDataArray<ProjectileModifierSnapshot>(Allocator.Temp);
            _seen.Clear();
            for (int i = 0; i < entities.Length; i++)
                if (IsAlive(entities[i], projectiles[i])) _seen.Add(entities[i]);
            ReleaseMissing();
            for (int i = 0; i < entities.Length; i++)
            {
                if (!_seen.Contains(entities[i])) continue;
                Render(entities[i], visuals[i], transforms[i], projectiles[i], modifiers[i], dt);
            }
        }

        private bool IsAlive(Entity entity, Projectile projectile)
        {
            if (_manager.HasComponent<ProjectileFlight>(entity))
            {
                var flight = _manager.GetComponentData<ProjectileFlight>(entity);
                if (flight.End.Reason != ProjectileEndReason.None) return false;
                if (flight.Mode != ProjectileFlightMode.Lifetime) return true;
            }
            return projectile.RemainingLifetime > 0f;
        }

        private void Render(Entity entity, ProjectileVisual visual, LocalTransform pose,
            Projectile projectile, ProjectileModifierSnapshot modifiers, float dt)
        {
            if (!TryGetPrefab(visual, out var prefab)) return;
            var position = new Vector3(pose.Position.x, pose.Position.y, _zPosition);
            float angle = Mathf.Atan2(projectile.Direction.y, projectile.Direction.x) * Mathf.Rad2Deg;
            float scale = Mathf.Max(0.01f, modifiers.SizeMultiplier);
            if (!_active.TryGetValue(entity, out var active))
            {
                if (_active.Count >= _maxActive) return;
                var pool = _pools[prefab];
                var view = pool.Count > 0 ? pool.Pop() : CreateView(prefab);
                active = new ActiveView { Prefab = prefab, View = view };
                _active.Add(entity, active);
                view.Show(position, angle, scale);
            }
            active.View.SetTailEnabled(_showTails);
            active.View.Render(position, angle, scale, dt);
            if (active.View.TryGetComponent<EarthWaveVisual>(out var earth) &&
                _manager.HasComponent<EarthWave>(entity))
            {
                var wave = _manager.GetComponentData<EarthWave>(entity);
                earth.Render(wave, scale);
            }
            if (active.View.TryGetComponent<WaterWaveVisual>(out var water) &&
                _manager.HasComponent<WaterWave>(entity))
            {
                var wave = _manager.GetComponentData<WaterWave>(entity);
                var phase = _manager.HasComponent<WaterWaveEvolutionState>(entity)
                    ? _manager.GetComponentData<WaterWaveEvolutionState>(entity)
                    : new WaterWaveEvolutionState { Settings = WaterWaveEvolutionDefinition.Default };
                water.Render(wave, phase, scale, dt);
            }
        }

        private bool TryGetPrefab(ProjectileVisual visual, out ProjectileView prefab)
        {
            if (_prefabs.TryGetValue((visual.Ability, visual.Evolution, visual.Variant), out prefab)) return true;
            if (_prefabs.TryGetValue((visual.Ability, visual.Evolution, (byte)0), out prefab)) return true;
            return _prefabs.TryGetValue((visual.Ability, EvolutionId.None, (byte)0), out prefab);
        }

        private ProjectileView CreateView(ProjectileView prefab)
        {
            var view = Instantiate(prefab, transform);
            view.Hide();
            return view;
        }

        private void ReleaseMissing()
        {
            _missing.Clear();
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key)) _missing.Add(pair.Key);
            foreach (var entity in _missing) Release(entity);
        }

        private void Release(Entity entity)
        {
            var active = _active[entity];
            active.View.Hide();
            _pools[active.Prefab].Push(active.View);
            _active.Remove(entity);
        }

        private void ReleaseAll()
        {
            _seen.Clear();
            ReleaseMissing();
        }

        private bool TryInitialize()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == _world && world != null && world.IsCreated) return true;
            ReleaseAll();
            DisposeQueries();
            if (world == null || !world.IsCreated) return false;
            _world = world;
            _manager = world.EntityManager;
            _query = _manager.CreateEntityQuery(ComponentType.ReadOnly<ProjectileVisual>(),
                ComponentType.ReadOnly<Projectile>(), ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<ProjectileModifierSnapshot>());
            _flowQuery = _manager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private bool IsPlaying() => _flowQuery.CalculateEntityCount() != 1 ||
            _manager.GetComponentData<GameFlowState>(_flowQuery.GetSingletonEntity()).Phase == GamePhase.Playing;

        private void OnDisable() => ReleaseAll();
        private void OnDestroy() => DisposeQueries();

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _query.Dispose();
                _flowQuery.Dispose();
            }
            _world = null;
        }
    }
}
