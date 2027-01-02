using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [DisallowMultipleComponent]
    public sealed class EnemyProjectilePresenter : MonoBehaviour
    {
        [SerializeField] private float _zPosition = -0.15f;
        [SerializeField] private bool _showTails = true;
        [SerializeField] private EnemyProjectileEffectMode _effectMode = EnemyProjectileEffectMode.Profile;

        private struct ActiveView
        {
            public ProjectileView Prefab;
            public ProjectileView View;
            public EnemyProjectileAppearance Appearance;
        }

        private readonly Dictionary<GameObject, ProjectileView> _prefabs = new();
        private readonly Dictionary<ProjectileView, Stack<ProjectileView>> _pools = new();
        private readonly Dictionary<Entity, ActiveView> _active = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _missing = new();
        private World _world;
        private EntityQuery _query;
        private EntityQuery _runQuery;
        private EntityQuery _flowQuery;

        private void LateUpdate()
        {
            if (!TryBindWorld()) return;
            float dt = IsPlaying() ? Time.deltaTime : 0f;
            using var entities = _query.ToEntityArray(Allocator.Temp);
            using var projectiles = _query.ToComponentDataArray<EnemyProjectile>(Allocator.Temp);
            using var visuals = _query.ToComponentDataArray<EnemyProjectileVisual>(Allocator.Temp);
            using var transforms = _query.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            _seen.Clear();
            for (int i = 0; i < entities.Length; i++)
                if (projectiles[i].Flight.End.Reason == ProjectileEndReason.None)
                    _seen.Add(entities[i]);
            ReleaseMissing();

            for (int i = 0; i < entities.Length; i++)
            {
                Entity entity = entities[i];
                if (!_seen.Contains(entity)) continue;
                GameObject asset = visuals[i].Prefab.Value;
                if (asset == null) continue;
                if (!_prefabs.TryGetValue(asset, out var prefab))
                {
                    prefab = asset.GetComponent<ProjectileView>();
                    _prefabs.Add(asset, prefab);
                    if (prefab == null)
                    {
                        Debug.LogError("Enemy projectile prefab requires ProjectileView: " + asset.name, this);
                        continue;
                    }
                    if (!_pools.ContainsKey(prefab))
                        _pools.Add(prefab, new Stack<ProjectileView>());
                }
                if (prefab == null) continue;
                var pose = transforms[i].Position;
                var direction = projectiles[i].Motion.Direction;
                var position = new Vector3(pose.x, pose.y, _zPosition);
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                if (!_active.TryGetValue(entity, out var active))
                {
                    var pool = _pools[prefab];
                    var view = pool.Count > 0 ? pool.Pop() : Instantiate(prefab, transform);
                    active = new ActiveView { Prefab = prefab, View = view, Appearance = view.GetComponent<EnemyProjectileAppearance>() };
                    if (active.Appearance != null) active.Appearance.Configure(_effectMode);
                    _active.Add(entity, active);
                    view.Show(position, angle, 1f);
                }
                bool configured = active.Appearance != null && active.Appearance.Configure(_effectMode);
                active.View.SetTailEnabled(!configured && _showTails);
                active.View.Render(position, angle, 1f, dt);
                if (configured)
                    active.Appearance.RenderTrail(projectiles[i].Flight.Travelled, _showTails);
            }
        }

        private bool IsPlaying()
        {
            if (_runQuery.CalculateEntityCount() != 1 || _flowQuery.CalculateEntityCount() != 1)
                return false;
            return RunTransitionUtility.CanSimulate(_runQuery.GetSingleton<RunState>()) &&
                   _flowQuery.GetSingleton<GameFlowState>().Phase == GamePhase.Playing;
        }

        private bool TryBindWorld()
        {
            World current = World.DefaultGameObjectInjectionWorld;
            if (current != null && current.IsCreated && ReferenceEquals(current, _world)) return true;
            ReleaseWorld();
            if (current == null || !current.IsCreated) return false;
            _world = current;
            var manager = current.EntityManager;
            _query = manager.CreateEntityQuery(ComponentType.ReadOnly<EnemyProjectile>(),
                ComponentType.ReadOnly<EnemyProjectileVisual>(), ComponentType.ReadOnly<LocalTransform>());
            _runQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<RunState>());
            _flowQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private void ReleaseMissing()
        {
            _missing.Clear();
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key)) _missing.Add(pair.Key);
            foreach (var entity in _missing)
            {
                var active = _active[entity];
                if (active.Appearance != null) active.Appearance.HideTrail();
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
                _query.Dispose();
                _runQuery.Dispose();
                _flowQuery.Dispose();
            }
            _world = null;
        }

        private void OnDisable() => ReleaseWorld();
        public void SetEffectMode(int mode)
        {
            if (mode >= 0 && mode <= (int)EnemyProjectileEffectMode.OutlineOnly)
                _effectMode = (EnemyProjectileEffectMode)mode;
        }

        private void OnDestroy()
        {
            ReleaseWorld();
            foreach (var pool in _pools.Values)
                foreach (var view in pool)
                    if (view != null) Destroy(view.gameObject);
            _pools.Clear();
            _prefabs.Clear();
        }
    }
}
