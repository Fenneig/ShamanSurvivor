using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class EvolutionSpiritPresenter : MonoBehaviour
    {
        [Header("World")]
        [SerializeField] private GameObject _worldViewPrefab;
        [SerializeField] private float _worldZOffset = -0.1f;
        [Header("Screen Indicator")]
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private RectTransform _indicatorRoot;
        [SerializeField] private RectTransform _indicatorPrefab;
        [SerializeField, Min(0f)] private float _edgePadding = 40f;
        [SerializeField] private float _arrowRotationOffset;

        private sealed class Entry
        {
            public GameObject WorldView;
            public RectTransform Indicator;
        }

        private readonly Dictionary<Entity, Entry> _active = new();
        private readonly Stack<Entry> _pool = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _missing = new();
        private World _world;
        private EntityQuery _query;
        private Canvas _canvas;

        private void Awake()
        {
            if (_indicatorRoot != null)
                _canvas = _indicatorRoot.GetComponentInParent<Canvas>();
            if (_worldViewPrefab != null && _worldCamera != null && _indicatorPrefab != null && _canvas != null)
                return;
            Debug.LogError("EvolutionSpiritPresenter requires a world prefab, camera, indicator root under a Canvas and indicator prefab.", this);
            enabled = false;
        }

        private void LateUpdate()
        {
            if (!TryBindWorld()) return;

            Canvas canvas = _canvas.rootCanvas;
            Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            _seen.Clear();
            using var entities = _query.ToEntityArray(Allocator.Temp);
            using var transforms = _query.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                _seen.Add(entity);
                if (!_active.TryGetValue(entity, out Entry entry))
                {
                    entry = _pool.Count > 0 ? _pool.Pop() : CreateEntry();
                    _active.Add(entity, entry);
                }

                var point = transforms[i].Position;
                Vector3 position = new Vector3(point.x, point.y, point.z);
                entry.WorldView.transform.position = position + Vector3.forward * _worldZOffset;
                if (!entry.WorldView.activeSelf) entry.WorldView.SetActive(true);

                bool visible = EvolutionSpiritIndicatorUtility.TryGetLayout(_worldCamera, _indicatorRoot, canvasCamera,
                    position, _edgePadding, out var screenPosition, out float angle);
                if (visible)
                {
                    entry.Indicator.anchoredPosition = screenPosition;
                    entry.Indicator.localRotation = Quaternion.Euler(0f, 0f, angle + _arrowRotationOffset);
                }
                if (entry.Indicator.gameObject.activeSelf != visible)
                    entry.Indicator.gameObject.SetActive(visible);
            }

            _missing.Clear();
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key)) _missing.Add(pair.Key);
            foreach (Entity entity in _missing)
            {
                Return(_active[entity]);
                _active.Remove(entity);
            }
        }

        private Entry CreateEntry()
        {
            GameObject view = Instantiate(_worldViewPrefab, transform);
            RectTransform indicator = Instantiate(_indicatorPrefab, _indicatorRoot, false);
            indicator.anchorMin = indicator.anchorMax = _indicatorRoot.pivot;
            indicator.pivot = new Vector2(0.5f, 0.5f);
            view.SetActive(false);
            indicator.gameObject.SetActive(false);
            return new Entry { WorldView = view, Indicator = indicator };
        }

        private void Return(Entry entry)
        {
            if (entry.WorldView != null) entry.WorldView.SetActive(false);
            if (entry.Indicator != null) entry.Indicator.gameObject.SetActive(false);
            _pool.Push(entry);
        }

        private bool TryBindWorld()
        {
            World current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated)
            {
                ReleaseWorld();
                return false;
            }
            if (ReferenceEquals(_world, current)) return true;
            ReleaseWorld();
            _world = current;
            _query = current.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<EvolutionSpirit>(),
                ComponentType.ReadOnly<LocalTransform>());
            return true;
        }

        private void ReleaseWorld()
        {
            foreach (var entry in _active.Values) Return(entry);
            _active.Clear();
            _seen.Clear();
            _missing.Clear();
            if (_world != null && _world.IsCreated) _query.Dispose();
            _world = null;
            _query = default;
        }

        private void OnDisable() => ReleaseWorld();

        private void OnDestroy()
        {
            ReleaseWorld();
            while (_pool.Count > 0)
            {
                Entry entry = _pool.Pop();
                if (entry.WorldView != null) Destroy(entry.WorldView);
                if (entry.Indicator != null) Destroy(entry.Indicator.gameObject);
            }
        }
    }
}
