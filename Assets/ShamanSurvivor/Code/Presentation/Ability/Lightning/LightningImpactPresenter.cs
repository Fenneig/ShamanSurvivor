using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LightningImpactPresenter : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private LightningImpactView _piercingHitPrefab;
        [SerializeField] private LightningImpactView _overloadPrefab;
        [Header("Pool")]
        [SerializeField, Min(0)] private int _prewarmPerPrefab = 8;
        [SerializeField, Min(1)] private int _maxActive = 64;
        [SerializeField] private float _zPosition = -0.25f;

        private struct ActiveEffect
        {
            public LightningImpactView View;
            public LightningImpactVisualKind Kind;
        }

        private readonly Stack<LightningImpactView> _piercingPool = new();
        private readonly Stack<LightningImpactView> _overloadPool = new();
        private readonly List<ActiveEffect> _active = new();
        private World _world;
        private EntityManager _entityManager;
        private EntityQuery _eventsQuery;
        private EntityQuery _flowQuery;

        private void Awake()
        {
            Prewarm(_piercingHitPrefab, _piercingPool);
            Prewarm(_overloadPrefab, _overloadPool);
        }

        private void LateUpdate()
        {
            if (!TryInitialize())
                return;
            TickEffects(IsPlaying() ? Time.deltaTime : 0f);
            ConsumeEvents();
        }

        private void OnDisable() => ReleaseAll();
        private void OnDestroy() => DisposeQueries();

        private bool TryInitialize()
        {
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                ReleaseAll();
                DisposeQueries();
                return false;
            }
            if (_world == world)
                return true;

            ReleaseAll();
            DisposeQueries();
            _world = world;
            _entityManager = world.EntityManager;
            _eventsQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<PresentationEventQueueTag>(),
                ComponentType.ReadWrite<LightningImpactVisualEvent>());
            _flowQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private bool IsPlaying()
        {
            return _flowQuery.CalculateEntityCount() != 1 ||
                   _entityManager.GetComponentData<GameFlowState>(_flowQuery.GetSingletonEntity()).Phase == GamePhase.Playing;
        }

        private void ConsumeEvents()
        {
            if (_eventsQuery.CalculateEntityCount() != 1)
                return;
            var events = _entityManager.GetBuffer<LightningImpactVisualEvent>(_eventsQuery.GetSingletonEntity());
            for (int i = 0; i < events.Length; i++)
            {
                if (_active.Count >= _maxActive)
                    break;
                Play(events[i]);
            }
            events.Clear();
        }

        private void Play(LightningImpactVisualEvent visualEvent)
        {
            LightningImpactView prefab = GetPrefab(visualEvent.Kind);
            if (prefab == null || visualEvent.Radius <= 0f)
                return;
            Stack<LightningImpactView> pool = GetPool(visualEvent.Kind);
            LightningImpactView view = pool.Count > 0 ? pool.Pop() : CreateView(prefab);
            var position = new Vector3(visualEvent.Position.x, visualEvent.Position.y, _zPosition);
            view.Play(position, visualEvent.Radius);
            _active.Add(new ActiveEffect { View = view, Kind = visualEvent.Kind });
        }

        private void TickEffects(float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var effect = _active[i];
                effect.View.Tick(dt);
                if (!effect.View.IsAlive)
                    ReleaseAt(i);
            }
        }

        private void ReleaseAt(int index)
        {
            ActiveEffect effect = _active[index];
            effect.View.Hide();
            GetPool(effect.Kind).Push(effect.View);
            int last = _active.Count - 1;
            _active[index] = _active[last];
            _active.RemoveAt(last);
        }

        private void ReleaseAll()
        {
            while (_active.Count > 0)
                ReleaseAt(_active.Count - 1);
        }

        private LightningImpactView GetPrefab(LightningImpactVisualKind kind)
        {
            return kind == LightningImpactVisualKind.Overload ? _overloadPrefab : _piercingHitPrefab;
        }

        private Stack<LightningImpactView> GetPool(LightningImpactVisualKind kind)
        {
            return kind == LightningImpactVisualKind.Overload ? _overloadPool : _piercingPool;
        }

        private void Prewarm(LightningImpactView prefab, Stack<LightningImpactView> pool)
        {
            if (prefab == null)
                return;
            for (int i = 0; i < Mathf.Min(_prewarmPerPrefab, _maxActive); i++)
                pool.Push(CreateView(prefab));
        }

        private LightningImpactView CreateView(LightningImpactView prefab)
        {
            LightningImpactView view = Instantiate(prefab, transform);
            view.Hide();
            return view;
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _eventsQuery.Dispose();
                _flowQuery.Dispose();
            }
            _world = null;
        }
    }
}
