using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class WaterWhirlpoolPresenter : MonoBehaviour
    {
        [SerializeField] private WaterWhirlpoolView _prefab;
        [SerializeField] private int _prewarm = 8, _maxActive = 64;
        [SerializeField] private float _z = -.2f;
        private readonly Dictionary<Entity, WaterWhirlpoolView> _active = new();
        private readonly Stack<WaterWhirlpoolView> _pool = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _missing = new();
        private World _world;
        private EntityQuery _query, _flow;

        private void Awake()
        {
            if (_prefab == null) 
                return;
            
            for (int i = 0; i < Mathf.Min(_prewarm, _maxActive); i++)
            {
                var v = Instantiate(_prefab, transform);
                v.Hide();
                _pool.Push(v);
            }
        }

        private bool Initialize()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            
            if (world == _world && world != null && world.IsCreated) 
                return true;
            
            Clear();
            DisposeQueries();

            if (world == null || !world.IsCreated)
                return false;

            _world = world;
            _query = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<WaterWhirlpool>(),
                ComponentType.ReadOnly<LocalTransform>());
            _flow = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private void LateUpdate()
        {
            if (_prefab == null || !Initialize()) 
                return;
            
            float dt = _flow.CalculateEntityCount() == 1 &&
                       _world.EntityManager.GetComponentData<GameFlowState>(_flow.GetSingletonEntity()).Phase == GamePhase.Playing
                ? Time.deltaTime
                : 0;
            
            using var entities = _query.ToEntityArray(Allocator.Temp);
            using var zones = _query.ToComponentDataArray<WaterWhirlpool>(Allocator.Temp);
            using var poses = _query.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            _seen.Clear();
            
            for (int i = 0; i < entities.Length; i++)
                if (zones[i].Remaining > 0)
                    _seen.Add(entities[i]);
            
            _missing.Clear();
            
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key))
                    _missing.Add(pair.Key);
            
            foreach (var e in _missing)
            {
                var v = _active[e];
                v.Hide();
                _pool.Push(v);
                _active.Remove(e);
            }

            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                
                if (!_seen.Contains(e)) 
                    continue;
                
                if (!_active.TryGetValue(e, out var v))
                {
                    if (_active.Count >= _maxActive) continue;
                    v = _pool.Count > 0 ? _pool.Pop() : Instantiate(_prefab, transform);
                    var pos = poses[i].Position;
                    v.Show(new Vector3(pos.x, pos.y, _z), zones[i].Radius);
                    _active.Add(e, v);
                }

                v.Render(dt);
            }
        }

        private void Clear()
        {
            foreach (var v in _active.Values)
            {
                v.Hide();
                _pool.Push(v);
            }

            _active.Clear();
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _query.Dispose();
                _flow.Dispose();
            }

            _world = null;
        }

        private void OnDisable() => Clear();
        private void OnDestroy() => DisposeQueries();
    }
}