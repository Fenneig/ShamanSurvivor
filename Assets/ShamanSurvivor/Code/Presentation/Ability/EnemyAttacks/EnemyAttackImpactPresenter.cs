using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [DisallowMultipleComponent]
    public sealed class EnemyAttackImpactPresenter : MonoBehaviour
    {
        [SerializeField] private float _zPosition = -0.2f;

        private struct ActiveEffect
        {
            public EnemyAttackImpactView Prefab;
            public EnemyAttackImpactView View;
            public double Elapsed;
        }

        private readonly Dictionary<GameObject, EnemyAttackImpactView> _prefabs = new();
        private readonly Dictionary<EnemyAttackImpactView, Stack<EnemyAttackImpactView>> _pools = new();
        private readonly Dictionary<Entity, ActiveEffect> _active = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _expired = new();
        private World _world;
        private EntityQuery _events;
        private EntityQuery _time;

        private void LateUpdate()
        {
            if (!TryBindWorld()) return;
            if (_time.CalculateEntityCount() != 1)
            {
                _seen.Clear();
                ReleaseMissing();
                return;
            }

            double now = _time.GetSingleton<RunTime>().Elapsed;
            using var entities = _events.ToEntityArray(Allocator.Temp);
            using var impacts = _events.ToComponentDataArray<EnemyAttackImpactEvent>(Allocator.Temp);
            _seen.Clear();
            for (int i = 0; i < entities.Length; i++)
                if (now < impacts[i].EndsAt) _seen.Add(entities[i]);
            ReleaseMissing();

            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                if (!_seen.Contains(entity)) continue;
                var impact = impacts[i];
                if (!_active.TryGetValue(entity, out var active))
                {
                    var prefab = GetPrefab(impact.Prefab.Value);
                    if (prefab == null) continue;
                    var pool = _pools[prefab];
                    var view = pool.Count > 0 ? pool.Pop() : Instantiate(prefab, transform);
                    view.Play(new Vector3(impact.Position.x, impact.Position.y, _zPosition), impact.Radius);
                    active = new ActiveEffect { Prefab = prefab, View = view };
                }
                double elapsed = System.Math.Max(0d, now - impact.StartedAt);
                active.View.Tick((float)System.Math.Max(0d, elapsed - active.Elapsed));
                active.Elapsed = elapsed;
                _active[entity] = active;
            }
        }

        private EnemyAttackImpactView GetPrefab(GameObject asset)
        {
            if (asset == null) return null;
            if (_prefabs.TryGetValue(asset, out var prefab)) return prefab;
            prefab = asset.GetComponent<EnemyAttackImpactView>();
            _prefabs.Add(asset, prefab);
            if (prefab == null)
            {
                Debug.LogError("Attack VFX prefab requires EnemyAttackImpactView: " + asset.name, this);
                return null;
            }
            if (!_pools.ContainsKey(prefab)) _pools.Add(prefab, new Stack<EnemyAttackImpactView>());
            return prefab;
        }

        private bool TryBindWorld()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world != null && world.IsCreated && ReferenceEquals(_world, world)) return true;
            ReleaseWorld();
            if (world == null || !world.IsCreated) return false;
            _world = world;
            _events = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<EnemyAttackImpactEvent>());
            _time = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<RunTime>());
            return true;
        }

        private void ReleaseMissing()
        {
            _expired.Clear();
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key)) _expired.Add(pair.Key);
            foreach (var entity in _expired)
            {
                var active = _active[entity];
                active.View.Hide();
                _pools[active.Prefab].Push(active.View);
                _active.Remove(entity);
            }
        }

        private void ReleaseWorld()
        {
            _seen.Clear();
            ReleaseMissing();
            if (_world != null && _world.IsCreated)
            {
                _events.Dispose();
                _time.Dispose();
            }
            _world = null;
        }

        private void OnDisable() => ReleaseWorld();
        private void OnDestroy() => ReleaseWorld();
    }
}
