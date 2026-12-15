using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class BurningEffectPresenter : MonoBehaviour
    {
        [SerializeField] private BurningEffectView _prefab;
        [SerializeField, Min(0)] private int _prewarmCount = 32;
        [SerializeField] private Vector3 _offset = new(0f, 0.4f, -0.25f);
        
        private readonly Dictionary<Entity, BurningEffectView> _active = new();
        private readonly Stack<BurningEffectView> _pool = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _missing = new();
        
        private World _world;
        private EntityManager _em;
        private EntityQuery _burnQuery;
        private EntityQuery _flowQuery;

        private void Awake()
        {
            if (_prefab == null)
            {
                Debug.LogError("Assign BurningEffectView prefab.", this);
                enabled = false;
                return;
            }
            
            for (int i = 0; i < _prewarmCount; i++)
                _pool.Push(CreateView());
        }

        private void LateUpdate()
        {
            if (!TryInitialize())
            {
                ReleaseAll();
                return;
            }
            
            _seen.Clear();
            UpdateTargets(GetDeltaTime());
            ReleaseMissing();
        }

        private void OnDisable() => ReleaseAll();

        private void OnDestroy() => DisposeQueries();

        private bool TryInitialize()
        {
            World world = World.DefaultGameObjectInjectionWorld;
            
            if (world == null || !world.IsCreated)
                return false;
            
            if (_world == world)
                return true;
            
            ReleaseAll();
            DisposeQueries();
            _world = world;
            _em = world.EntityManager;
            _burnQuery = _em.CreateEntityQuery(
                ComponentType.ReadOnly<Burning>(),
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<EnemyTag>());
            _flowQuery = _em.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private float GetDeltaTime()
        {
            if (_flowQuery.CalculateEntityCount() == 1 &&
                _flowQuery.GetSingleton<GameFlowState>().Phase != GamePhase.Playing)
                return 0f;
            
            return Time.deltaTime;
        }

        private void UpdateTargets(float deltaTime)
        {
            using var entities = _burnQuery.ToEntityArray(Allocator.Temp);
            using var burns = _burnQuery.ToComponentDataArray<Burning>(Allocator.Temp);
            using var transforms = _burnQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            
            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                if (burns[i].RemainingDuration <= 0f || IsDead(entity))
                    continue;
                var p = transforms[i].Position;
                Vector3 position = new Vector3(p.x, p.y, p.z) + _offset;
                _seen.Add(entity);
                GetOrCreate(entity, position).Tick(position, deltaTime);
            }
        }

        private bool IsDead(Entity entity) => _em.HasComponent<Dead>(entity) &&
            _em.IsComponentEnabled<Dead>(entity);

        private BurningEffectView GetOrCreate(Entity entity, Vector3 position)
        {
            if (_active.TryGetValue(entity, out var view))
                return view;
            view = _pool.Count > 0 ? _pool.Pop() : CreateView();
            view.Show(position);
            _active.Add(entity, view);
            return view;
        }

        private BurningEffectView CreateView()
        {
            var view = Instantiate(_prefab, transform);
            view.Hide();
            return view;
        }

        private void ReleaseMissing()
        {
            _missing.Clear();
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key))
                    _missing.Add(pair.Key);
            foreach (Entity entity in _missing)
            {
                ReturnToPool(_active[entity]);
                _active.Remove(entity);
            }
        }

        private void ReleaseAll()
        {
            foreach (var view in _active.Values)
                ReturnToPool(view);
            _active.Clear();
            _seen.Clear();
            _missing.Clear();
        }

        private void ReturnToPool(BurningEffectView view)
        {
            if (view == null) return;
            view.Hide();
            _pool.Push(view);
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _burnQuery.Dispose();
                _flowQuery.Dispose();
            }
            _world = null;
        }
    }
}
