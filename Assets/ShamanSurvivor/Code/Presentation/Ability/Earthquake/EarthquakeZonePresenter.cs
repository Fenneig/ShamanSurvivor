using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class EarthquakeZonePresenter : MonoBehaviour
    {
        [Header("Prefab")]
        [SerializeField] private EarthquakeZoneView _viewPrefab;
        [SerializeField] private EarthquakeZoneView _epicenterPrefab, _riftPrefab;
        [SerializeField, Min(0)] private int _prewarmCount = 8;
        [Header("World")]
        [SerializeField] private float _zPosition = -0.2f;
        
        private World _world;
        private EntityManager _entityManager;
        private EntityQuery _zoneQuery, _flow;
        private readonly Queue<EarthquakeZoneView> _epicenterPool = new(), _riftPool = new();
        private readonly Dictionary<EarthquakeZoneView, Queue<EarthquakeZoneView>> _owners = new();

        private readonly Dictionary<Entity, EarthquakeZoneView> _activeViews = new();
        private readonly Queue<EarthquakeZoneView> _available = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _toRelease = new();

        private void Awake()
        {
            for (int i = 0; i < _prewarmCount; i++) 
                _available.Enqueue(CreateView(_viewPrefab, _available));
        }

        private void LateUpdate()
        {
            if (!TryInitialize())
                return;

            float dt = _flow.CalculateEntityCount() == 1 && _entityManager.GetComponentData<GameFlowState>(_flow.GetSingletonEntity()).Phase == GamePhase.Playing ? Time.deltaTime : 0f;
            _seen.Clear();

            using NativeArray<Entity> entities = _zoneQuery.ToEntityArray(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];

                EarthquakeZone zone = _entityManager.GetComponentData<EarthquakeZone>(entity);

                if (zone.RemainingDuration <= 0f)
                    continue;

                _seen.Add(entity);

                if (!_activeViews.TryGetValue(entity, out EarthquakeZoneView view))
                {
                    view = GetView(zone);
                    _activeViews.Add(entity, view);
                }

                view.Sync(zone, _zPosition, dt);
            }

            _toRelease.Clear();

            foreach (var pair in _activeViews)
            {
                if (!_seen.Contains(pair.Key))
                    _toRelease.Add(pair.Key);
            }

            foreach (Entity entity in _toRelease)
            {
                EarthquakeZoneView view = _activeViews[entity];

                view.Hide();
                _owners[view].Enqueue(view);

                _activeViews.Remove(entity);
            }
        }

        private bool TryInitialize()
        {
            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
            {
                if (_world != null)
                {
                    ReleaseAll();
                    _world = null;
                }

                return false;
            }

            if (_world == world)
                return true;

            ReleaseAll();
            DisposeQueries();

            _world = world;
            _entityManager = world.EntityManager;

            _zoneQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<EarthquakeZone>());
            _flow = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());

            return true;
        }

        private EarthquakeZoneView GetView(in EarthquakeZone zone)
        {
            var pool = _available;
            var prefab = _viewPrefab;
            if (zone.IsEpicenter && _epicenterPrefab != null) { pool = _epicenterPool; prefab = _epicenterPrefab; }
            else if (zone.Evolution == EvolutionId.Earthquake_WanderingRift && _riftPrefab != null) { pool = _riftPool; prefab = _riftPrefab; }
            return pool.Count > 0 ? pool.Dequeue() : CreateView(prefab, pool);
        }

        private EarthquakeZoneView CreateView(EarthquakeZoneView prefab, Queue<EarthquakeZoneView> pool)
        {
            EarthquakeZoneView view = Instantiate(prefab, transform);
            _owners.Add(view, pool);
            view.gameObject.SetActive(false);
            return view;
        }

        private void ReleaseAll()
        {
            foreach (EarthquakeZoneView view in _activeViews.Values)
            {
                view.Hide();
                _owners[view].Enqueue(view);
            }

            _activeViews.Clear();
            _seen.Clear();
            _toRelease.Clear();
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated) { _zoneQuery.Dispose(); _flow.Dispose(); }
            _world = null;
        }

        private void OnDestroy() => DisposeQueries();

        private void OnDisable()
        {
            ReleaseAll();
        }
    }
}