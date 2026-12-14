using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LightningShieldEffectPresenter : MonoBehaviour
    {
        [SerializeField] private LightningShieldEffectView _prefab;
        [SerializeField, Min(0)] private int _prewarmCount = 8;
        [SerializeField, Min(1)] private int _maxActive = 64;
        [SerializeField] private float _zPosition = -0.25f;

        private readonly Stack<LightningShieldEffectView> _pool = new();
        private readonly List<LightningShieldEffectView> _active = new();
        private World _world;
        private EntityManager _entityManager;
        private EntityQuery _eventsQuery, _flowQuery;

        private void Awake()
        {
            if (_prefab == null)
                return;

            for (int i = 0; i < Mathf.Min(_prewarmCount, _maxActive); i++)
                _pool.Push(CreateView());
        }

        private void LateUpdate()
        {
            if (!TryInitialize())
            {
                ReleaseAll();
                return;
            }

            bool playing = _flowQuery.CalculateEntityCount() != 1 ||
                           _entityManager.GetComponentData<GameFlowState>(_flowQuery.GetSingletonEntity()).Phase == GamePhase.Playing;
            TickEffects(playing ? Time.deltaTime : 0f);
            ConsumeEvents();
        }

        private bool TryInitialize()
        {
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                _world = null;
                return false;
            }

            if (_world == world)
                return true;

            ReleaseAll();
            _world = world;
            _entityManager = world.EntityManager;
            _eventsQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<PresentationEventQueueTag>(),
                ComponentType.ReadWrite<LightningShieldVisualEvent>());
            _flowQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private void ConsumeEvents()
        {
            if (_eventsQuery.CalculateEntityCount() != 1)
                return;

            var events = _entityManager.GetBuffer<LightningShieldVisualEvent>(_eventsQuery.GetSingletonEntity());
            if (_prefab != null)
            {
                for (int i = 0; i < events.Length && _active.Count < _maxActive; i++)
                    Play(events[i]);
            }
            events.Clear();
        }

        private void Play(LightningShieldVisualEvent visualEvent)
        {
            var view = _pool.Count > 0 ? _pool.Pop() : CreateView();
            view.Play(visualEvent, _zPosition);
            _active.Add(view);
        }

        private LightningShieldEffectView CreateView()
        {
            var view = Instantiate(_prefab, transform);
            view.Hide();
            return view;
        }

        private void TickEffects(float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var view = _active[i];
                view.Tick(dt);
                if (view.IsAlive)
                    continue;

                view.Hide();
                _pool.Push(view);
                _active.RemoveAt(i);
            }
        }

        private void ReleaseAll()
        {
            foreach (var view in _active)
            {
                view.Hide();
                _pool.Push(view);
            }
            _active.Clear();
        }

        private void OnDisable()
        {
            ReleaseAll();
        }
    }
}
