using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class ChainLightningEffectPresenter : MonoBehaviour
    {
        [SerializeField] private ChainLightningEffectPool _pool;
        [SerializeField] private ChainLightningEvolutionView _splitPrefab, _strikePrefab;
        [SerializeField, Min(0)] private int _prewarmPerEffect = 8;
        [SerializeField, Min(1)] private int _maxEffectsPerKind = 64;
        [SerializeField, Min(0.01f)] private float _lifetime = 0.12f;
        [SerializeField, Min(0.01f)] private float _width = 0.15f;
        [SerializeField, Min(0f)] private float _jitter = 0.25f;
        [SerializeField, Min(2)] private int _pointCount = 7;
        [SerializeField, Min(0.01f)] private float _flickerInterval = 0.025f;
        [SerializeField] private float _zPosition = -0.25f;
        
        private readonly List<ChainLightningView> _lines = new();
        private readonly List<ChainLightningEvolutionView> _effects = new();
        private readonly Stack<ChainLightningEvolutionView> _splits = new(), _strikes = new();
        
        private int _splitCount, _strikeCount;
        private World _world;
        private EntityQuery _eventQuery, _flowQuery;

        private void Awake()
        {
            for (int i = 0; i < Mathf.Min(_prewarmPerEffect, _maxEffectsPerKind); i++)
            {
                if (_splitPrefab != null)
                {
                    _splits.Push(Create(_splitPrefab));
                    _splitCount++;
                }

                if (_strikePrefab != null)
                {
                    _strikes.Push(Create(_strikePrefab));
                    _strikeCount++;
                }
            }
        }

        private ChainLightningEvolutionView Create(ChainLightningEvolutionView prefab)
        {
            var view = Instantiate(prefab, transform);
            view.Hide();
            return view;
        }

        private void LateUpdate()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                Clear();
                DisposeQueries();
                return;
            }

            if (_world != world)
            {
                Clear();
                DisposeQueries();
                _world = world;
                _eventQuery = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<PresentationEventQueueTag>(),
                    ComponentType.ReadWrite<ChainLightningVisualEvent>());
                _flowQuery = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            }

            var em = world.EntityManager;
            
            if (_flowQuery.CalculateEntityCount() != 1)
            {
                Clear();
                return;
            }

            bool playing = em.GetComponentData<GameFlowState>(_flowQuery.GetSingletonEntity()).Phase ==
                           GamePhase.Playing;
            if (!playing)
            {
                foreach (var effect in _effects) effect.SetPaused(true);
                return;
            }

            for (int i = _lines.Count - 1; i >= 0; i--)
                if (!_lines[i].Tick(Time.deltaTime))
                    _lines.RemoveAt(i);
            
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i];
                effect.SetPaused(false);
                if (!effect.Tick(Time.deltaTime))
                {
                    Release(effect);
                    _effects.RemoveAt(i);
                }
            }

            if (_eventQuery.CalculateEntityCount() != 1)
                return;
            
            var entity = _eventQuery.GetSingletonEntity();
            var events = em.GetBuffer<ChainLightningVisualEvent>(entity);
            foreach (var e in events)
            {
                if (_pool == null) 
                    break;
                
                var view = _pool.Get();
                view.Play(new Vector3(e.From.x, e.From.y, _zPosition), new Vector3(e.To.x, e.To.y, _zPosition),
                    0f, _lifetime, _width, _jitter, _pointCount, _flickerInterval);
                _lines.Add(view);
            }

            events.Clear();
            
            if (!em.HasBuffer<ChainLightningEvolutionVisualEvent>(entity)) 
                return;
            
            var extras = em.GetBuffer<ChainLightningEvolutionVisualEvent>(entity);
            
            foreach (var e in extras)
                PlayExtra(e);
            
            extras.Clear();
        }

        private void PlayExtra(ChainLightningEvolutionVisualEvent e)
        {
            bool strike = e.Kind == ChainLightningEffectKind.Strike;
            var prefab = strike ? _strikePrefab : _splitPrefab;
            
            if (prefab == null)
                return;
            
            var free = strike ? _strikes : _splits;
            int count = strike ? _strikeCount : _splitCount;
            ChainLightningEvolutionView view;
            
            if (free.Count > 0) 
                view = free.Pop();
            else
            {
                if (count >= _maxEffectsPerKind) return;
                view = Create(prefab);
                if (strike) _strikeCount++;
                else _splitCount++;
            }

            view.Play(e.Kind, new Vector3(e.Position.x, e.Position.y, _zPosition), e.Radius, 0f);
            _effects.Add(view);
        }

        private void Release(ChainLightningEvolutionView view)
        {
            view.Hide();
            (view.Kind == ChainLightningEffectKind.Strike ? _strikes : _splits).Push(view);
        }

        private void Clear()
        {
            foreach (var line in _lines)
                if (_pool != null)
                    _pool.Release(line);

            _lines.Clear();

            foreach (var effect in _effects)
                Release(effect);

            _effects.Clear();
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _eventQuery.Dispose();
                _flowQuery.Dispose();
            }

            _world = null;
        }

        private void OnDisable()
        {
            Clear();
            DisposeQueries();
        }
    }
}