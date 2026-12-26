using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class EarthStatusPresenter : MonoBehaviour
    {
        [SerializeField] private EarthStatusEffectView _petrificationPrefab, _splitPrefab;
        [SerializeField] private int _maxEffects = 128;
        [SerializeField] private float _zPosition = -0.2f;
        private static readonly int AmountId = Shader.PropertyToID("_PetrificationAmount");
        private MaterialPropertyBlock _block;

        private sealed class Status
        {
            public SpriteRenderer Renderer;
            public EarthStatusEffectView View;
            public float Amount;
        }

        private readonly Dictionary<Entity, Status> _active = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _remove = new();
        private readonly List<(EarthStatusEffectView View, bool Split)> _tails = new();
        private readonly Stack<EarthStatusEffectView> _stonePool = new(), _splitPool = new();
        private World _world;
        private EntityQuery _enemies, _queue, _flow;
        private int _created;
        
        private void Awake()
        {
            _block = new MaterialPropertyBlock();
        }
        
        private void LateUpdate()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world != _world || world == null || !world.IsCreated)
            {
                ResetAll();
                DisposeQueries();
                if (world == null || !world.IsCreated) return;
                _world = world;
                var em = world.EntityManager;
                _enemies = em.CreateEntityQuery(ComponentType.ReadOnly<EnemyTag>(), ComponentType.ReadOnly<Stun>(),
                    ComponentType.ReadOnly<LocalTransform>());
                _queue = em.CreateEntityQuery(ComponentType.ReadOnly<PresentationEventQueueTag>(),
                    ComponentType.ReadWrite<TectonicSplitVisualEvent>());
                _flow = em.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            }

            var manager = _world.EntityManager;
            bool playing = _flow.CalculateEntityCount() == 1 &&
                           manager.GetComponentData<GameFlowState>(_flow.GetSingletonEntity()).Phase ==
                           GamePhase.Playing;
            float dt = playing ? Time.deltaTime : 0;
            _seen.Clear();
            using var entities = _enemies.ToEntityArray(Allocator.Temp);
            using var stuns = _enemies.ToComponentDataArray<Stun>(Allocator.Temp);
            using var poses = _enemies.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (manager.HasComponent<Dead>(entity) && manager.IsComponentEnabled<Dead>(entity)) continue;
                bool stone = stuns[i].RemainingDuration > 0 && stuns[i].VisualKind == StunVisualKind.Petrification;
                if (!stone && !_active.ContainsKey(entity)) continue;
                _seen.Add(entity);
                var pos = new Vector3(poses[i].Position.x, poses[i].Position.y, _zPosition);
                if (!_active.TryGetValue(entity, out var status))
                {
                    status = new Status();
                    if (manager.HasComponent<SpriteRenderer>(entity))
                        status.Renderer = manager.GetComponentObject<SpriteRenderer>(entity);
                    _active.Add(entity, status);
                }

                if (stone && status.View == null)
                {
                    status.View = Acquire(false);
                    if (status.View) status.View.Show(pos, Mathf.Max(0.1f, poses[i].Scale), false);
                }

                if (!stone && status.View)
                {
                    status.View.End();
                    _tails.Add((status.View, false));
                    status.View = null;
                }

                status.Amount = Mathf.MoveTowards(status.Amount, stone ? 1 : 0, dt / (stone ? 0.12f : 0.2f));
                SetAmount(status.Renderer, status.Amount);
                if (status.View)
                {
                    status.View.Follow(pos);
                    status.View.Tick(dt);
                }

                if (!stone && status.Amount <= 0) _seen.Remove(entity);
            }

            _remove.Clear();
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key))
                    _remove.Add(pair.Key);
            foreach (var entity in _remove)
            {
                var s = _active[entity];
                SetAmount(s.Renderer, 0);
                if (s.View) Release(s.View, false);
                _active.Remove(entity);
            }

            if (playing && _queue.CalculateEntityCount() == 1)
            {
                var events = manager.GetBuffer<TectonicSplitVisualEvent>(_queue.GetSingletonEntity());
                foreach (var e in events)
                {
                    var view = Acquire(true);
                    if (!view) continue;
                    view.Show(new Vector3(e.Position.x, e.Position.y, _zPosition), e.Size, true);
                    _tails.Add((view, true));
                }

                events.Clear();
            }

            for (int i = _tails.Count - 1; i >= 0; i--)
            {
                var tail = _tails[i];
                tail.View.Tick(dt);
                if (!tail.View.Finished) continue;
                Release(tail.View, tail.Split);
                _tails.RemoveAt(i);
            }
        }

        private void SetAmount(SpriteRenderer r, float amount)
        {
            if (!r || !r.sharedMaterial || !r.sharedMaterial.HasProperty(AmountId)) 
                return;
            
            r.GetPropertyBlock(_block);
            _block.SetFloat(AmountId, amount);
            r.SetPropertyBlock(_block);
        }

        private EarthStatusEffectView Acquire(bool split)
        {
            var pool = split ? _splitPool : _stonePool;
            
            if (pool.Count > 0)
                return pool.Pop();
            
            var prefab = split ? _splitPrefab : _petrificationPrefab;
            
            if (!prefab || _created >= _maxEffects)
                return null;
            _created++;
            
            return Instantiate(prefab, transform);
        }

        private void Release(EarthStatusEffectView view, bool split)
        {
            view.Hide();
            (split ? _splitPool : _stonePool).Push(view);
        }

        private void ResetAll()
        {
            foreach (var s in _active.Values)
            {
                SetAmount(s.Renderer, 0);
                if (s.View) Release(s.View, false);
            }

            _active.Clear();
            foreach (var t in _tails) Release(t.View, t.Split);
            _tails.Clear();
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _enemies.Dispose();
                _queue.Dispose();
                _flow.Dispose();
            }

            _world = null;
        }

        private void OnDisable()
        {
            ResetAll();
            DisposeQueries();
        }
    }
}