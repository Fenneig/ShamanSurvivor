using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LightningRodPresenter : MonoBehaviour
    {
        [SerializeField] private LightningRodView _prefab;
        [SerializeField, Min(0)] private int _prewarmCount = 16;
        [SerializeField] private float _verticalOffset = 0.65f;
        [SerializeField] private float _zOffset = -0.15f;

        private readonly Dictionary<Entity, LightningRodView> _active = new();
        private readonly Stack<LightningRodView> _free = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _missing = new();
        private World _world;
        private EntityManager _entityManager;
        private EntityQuery _marksQuery, _flowQuery;

        private void Awake()
        {
            if (_prefab == null)
            {
                Debug.LogError("[LightningRodPresenter] Prefab is not assigned.");
                enabled = false;
                return;
            }
            for (int i = 0; i < _prewarmCount; i++)
            {
                var view = Instantiate(_prefab, transform);
                view.Hide();
                _free.Push(view);
            }
        }

        private bool TryInitialize()
        {
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                ReleaseAll();
                DisposeQueries();
                return false;
            }
            if (_world == world) return true;
            ReleaseAll();
            DisposeQueries();
            _world = world;
            _entityManager = world.EntityManager;
            _marksQuery = _entityManager.CreateEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<EnemyTag>(), ComponentType.ReadOnly<LightningRod>(), ComponentType.ReadOnly<LocalTransform>() },
                None = new[] { ComponentType.ReadOnly<Dead>() }
            });
            _flowQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private void LateUpdate()
        {
            if (!TryInitialize()) 
                return;
            
            if (_flowQuery.CalculateEntityCount() != 1)
            {
                ReleaseAll();
                return;
            }
            
            float deltaTime = _entityManager.GetComponentData<GameFlowState>(_flowQuery.GetSingletonEntity()).Phase == GamePhase.Playing ? Time.deltaTime : 0f;
            _seen.Clear();
            using NativeArray<Entity> entities = _marksQuery.ToEntityArray(Allocator.Temp);
            foreach (Entity entity in entities)
            {
                var entityPosition = _entityManager.GetComponentData<LocalTransform>(entity).Position;
                Vector3 position = new Vector3(entityPosition.x, entityPosition.y + _verticalOffset, entityPosition.z + _zOffset);
                _seen.Add(entity);
                if (!_active.TryGetValue(entity, out LightningRodView view))
                {
                    view = _free.Count > 0 ? _free.Pop() : Instantiate(_prefab, transform);
                    _active.Add(entity, view);
                    view.Show(position, Mathf.Repeat(entity.Index * 2.399963f, 2f * Mathf.PI));
                }
                else 
                    view.Sync(position, deltaTime);
            }
            _missing.Clear();
            
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key)) _missing.Add(pair.Key);
            
            foreach (Entity entity in _missing)
            {
                var view = _active[entity];
                _active.Remove(entity);
                view.Hide();
                _free.Push(view);
            }
        }

        private void ReleaseAll()
        {
            foreach (var view in _active.Values)
            {
                if (view == null) continue;
                view.Hide();
                _free.Push(view);
            }
            
            _active.Clear();
            _seen.Clear();
            _missing.Clear();
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _marksQuery.Dispose();
                _flowQuery.Dispose();
            }
            
            _world = null;
        }

        private void OnDisable() => ReleaseAll();
        private void OnDestroy() => DisposeQueries();
    }
}
