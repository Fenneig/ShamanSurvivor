using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LavaImpactPresenter : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private LavaImpactView _prefab;
        [SerializeField] private LavaImpactView _repeatChargePrefab;
        [SerializeField] private LavaImpactView _repeatBlastPrefab;
        [SerializeField] private LavaImpactView _hellfirePrefab;
        [SerializeField, Min(0)] private int _prewarmCount = 16;
        [SerializeField, Min(1)] private int _maxActive = 64;
        [SerializeField] private float _zPosition = -0.25f;

        private struct ActiveEffect
        {
            public LavaImpactView View;
            public int PoolIndex;
            public uint Id;
        }

        private readonly Stack<LavaImpactView>[] _pools =
        {
            new(), new(), new(), new()
        };
        private readonly List<ActiveEffect> _active = new();
        private World _world;
        private EntityManager _entityManager;
        private EntityQuery _eventsQuery;
        private EntityQuery _flowQuery;

        private void Awake()
        {
            if (_prefab == null)
                return;
            for (int i = 0; i < Mathf.Min(_prewarmCount, _maxActive); i++)
                _pools[0].Push(CreateView(_prefab));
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
                ComponentType.ReadWrite<LavaImpactVisualEvent>());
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
            var events = _entityManager.GetBuffer<LavaImpactVisualEvent>(_eventsQuery.GetSingletonEntity());
            foreach (var visualEvent in events)
            {
                if (visualEvent.Kind == LavaImpactVisualKind.RepeatBlast)
                    ReleaseCharge(visualEvent.Id);
                if (_active.Count < _maxActive)
                    Play(visualEvent);
            }
            events.Clear();
        }

        private void Play(LavaImpactVisualEvent visualEvent)
        {
            if (visualEvent.Radius <= 0f)
                return;
            int index = (int)visualEvent.Kind;
            LavaImpactView prefab = GetPrefab(visualEvent.Kind);
            bool charging = visualEvent.Kind == LavaImpactVisualKind.RepeatCharge;
            if (prefab == null && !charging)
            {
                index = 0;
                prefab = _prefab;
            }
            if (prefab == null)
                return;
            var pool = _pools[index];
            LavaImpactView view = pool.Count > 0 ? pool.Pop() : CreateView(prefab);
            var position = new Vector3(visualEvent.Position.x, visualEvent.Position.y, _zPosition);
            view.Play(position, visualEvent.Radius, charging, visualEvent.Duration);
            _active.Add(new ActiveEffect { View = view, PoolIndex = index, Id = visualEvent.Id });
        }

        private LavaImpactView GetPrefab(LavaImpactVisualKind kind)
        {
            switch (kind)
            {
                case LavaImpactVisualKind.RepeatCharge: return _repeatChargePrefab;
                case LavaImpactVisualKind.RepeatBlast: return _repeatBlastPrefab;
                case LavaImpactVisualKind.Hellfire: return _hellfirePrefab;
                default: return _prefab;
            }
        }

        private LavaImpactView CreateView(LavaImpactView prefab)
        {
            var view = Instantiate(prefab, transform);
            view.Hide();
            return view;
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

        private void ReleaseCharge(uint id)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var effect = _active[i];
                if (effect.PoolIndex == (int)LavaImpactVisualKind.RepeatCharge && effect.Id == id)
                    ReleaseAt(i);
            }
        }

        private void ReleaseAt(int index)
        {
            var effect = _active[index];
            effect.View.Hide();
            _pools[effect.PoolIndex].Push(effect.View);
            int last = _active.Count - 1;
            _active[index] = _active[last];
            _active.RemoveAt(last);
        }

        private void ReleaseAll()
        {
            while (_active.Count > 0)
                ReleaseAt(_active.Count - 1);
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
