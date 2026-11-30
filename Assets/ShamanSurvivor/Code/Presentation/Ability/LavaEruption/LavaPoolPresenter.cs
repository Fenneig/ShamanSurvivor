using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LavaPoolPresenter : MonoBehaviour
    {
        [Header("Prefab")]
        [SerializeField] private LavaPoolView _poolPrefab;

        [Header("Pooling")]
        [SerializeField, Min(0)] private int _prewarmCount = 16;

        [Header("Render Position")]
        [SerializeField] private float _zPosition = 0.2f;

        private readonly Dictionary<Entity, LavaPoolView> _active = new();
        private readonly Stack<LavaPoolView> _free = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _toRelease = new();

        private World _world;
        private EntityManager _entityManager;
        private EntityQuery _poolsQuery;
        private EntityQuery _flowQuery;

        private void Awake()
        {
            if (_poolPrefab == null)
            {
                Debug.LogError("[LavaPoolPresenter] Pool Prefab is not assigned.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < _prewarmCount; i++)
            {
                LavaPoolView view = Instantiate(_poolPrefab, transform);
                view.Hide();
                _free.Push(view);
            }
        }

        private void LateUpdate()
        {
            if (!TryInitialize())
            {
                ReleaseAll();
                return;
            }

            float animationDelta = IsGameplayRunning() ? Time.deltaTime : 0f;
            _seen.Clear();

            using NativeArray<Entity> entities = _poolsQuery.ToEntityArray(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                LavaPool pool = _entityManager.GetComponentData<LavaPool>(entity);

                if (pool.RemainingDuration <= 0f)
                    continue;

                _seen.Add(entity);
                LavaPoolView view = GetOrCreate(entity);
                view.Sync(new Vector2(pool.Position.x, pool.Position.y), pool.Radius, pool.RemainingDuration, animationDelta, _zPosition);
            }

            ReleaseMissing();
        }

        private bool TryInitialize()
        {
            World currentWorld = World.DefaultGameObjectInjectionWorld;
            if (currentWorld == null || !currentWorld.IsCreated)
            {
                _world = null;
                return false;
            }

            if (_world == currentWorld)
                return true;

            ReleaseAll();
            _world = currentWorld;
            _entityManager = currentWorld.EntityManager;
            _poolsQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<LavaPool>());
            _flowQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private bool IsGameplayRunning()
        {
            if (_flowQuery.CalculateEntityCount() != 1)
                return false;

            Entity flowEntity = _flowQuery.GetSingletonEntity();
            return _entityManager.GetComponentData<GameFlowState>(flowEntity).Phase == GamePhase.Playing;
        }

        private LavaPoolView GetOrCreate(Entity entity)
        {
            if (_active.TryGetValue(entity, out LavaPoolView existing))
                return existing;

            LavaPoolView view = _free.Count > 0 ? _free.Pop() : Instantiate(_poolPrefab, transform);

            view.Activate();
            _active.Add(entity, view);
            return view;
        }

        private void ReleaseMissing()
        {
            _toRelease.Clear();
            foreach (KeyValuePair<Entity, LavaPoolView> pair in _active)
            {
                if (!_seen.Contains(pair.Key))
                    _toRelease.Add(pair.Key);
            }

            foreach (var entity in _toRelease)
            {
                LavaPoolView view = _active[entity];
                _active.Remove(entity);
                view.Hide();
                _free.Push(view);
            }
        }

        private void ReleaseAll()
        {
            foreach (KeyValuePair<Entity, LavaPoolView> pair in _active)
            {
                pair.Value.Hide();
                _free.Push(pair.Value);
            }

            _active.Clear();
            _seen.Clear();
            _toRelease.Clear();
        }

        private void OnDisable()
        {
            ReleaseAll();
        }
    }
}
