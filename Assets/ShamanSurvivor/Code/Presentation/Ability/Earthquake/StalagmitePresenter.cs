using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class StalagmitePresenter : MonoBehaviour
    {
        [SerializeField] private StalagmiteView _prefab;
        [SerializeField, Min(0)] private int _prewarmCount = 24;
        [SerializeField] private float _z = -0.2f;
        [SerializeField, Min(0.01f)] private float _riseDuration = 0.15f, _breakDuration = 0.3f;
        [SerializeField, Min(0f)] private float _maxParticleTail = 2f;

        private sealed class Entry
        {
            public StalagmiteView View;
            public float Age;
        }

        private readonly Dictionary<Entity, Entry> _active = new();
        private readonly List<Entry> _breaking = new();
        private readonly Stack<StalagmiteView> _pool = new();
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _missing = new();
        private World _world;
        private EntityManager _em;
        private EntityQuery _walls, _flow, _player;
        private Entity _lastPlayer;

        private void Awake()
        {
            if (_prefab == null)
            {
                Debug.LogError("StalagmitePresenter: assign prefab", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < _prewarmCount; i++)
                Return(Instantiate(_prefab, transform));
        }

        private bool Initialize()
        {
            World world = World.DefaultGameObjectInjectionWorld;
            
            if (world == null || !world.IsCreated)
            {
                Clear();
                DisposeQueries();
                return false;
            }

            if (_world == world) return true;
            Clear();
            DisposeQueries();
            _world = world;
            _em = world.EntityManager;
            _walls = _em.CreateEntityQuery(ComponentType.ReadOnly<StoneWall>());
            _flow = _em.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            _player = _em.CreateEntityQuery(ComponentType.ReadOnly<PlayerTag>());
            return true;
        }

        private void LateUpdate()
        {
            if (!Initialize()) return;
            if (_flow.CalculateEntityCount() != 1 || _player.CalculateEntityCount() != 1)
            {
                Clear();
                _lastPlayer = Entity.Null;
                return;
            }

            Entity player = _player.GetSingletonEntity();
            if (_lastPlayer != player)
            {
                Clear();
                _lastPlayer = player;
            }

            bool playing = _em.GetComponentData<GameFlowState>(_flow.GetSingletonEntity()).Phase == GamePhase.Playing;
            float dt = playing ? Time.deltaTime : 0f;
            _seen.Clear();
            using var entities = _walls.ToEntityArray(Allocator.Temp);
            using var walls = _walls.ToComponentDataArray<StoneWall>(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                StoneWall wall = walls[i];
                if (!wall.IsStalagmite) continue;
                if (wall.RemainingDuration <= 0f) continue;
                Entity entity = entities[i];
                _seen.Add(entity);
                float rise = Mathf.Clamp01((wall.Duration - wall.RemainingDuration) / Mathf.Max(0.01f, _riseDuration));
                
                if (!_active.TryGetValue(entity, out Entry entry))
                {
                    var view = _pool.Count > 0 ? _pool.Pop() : Instantiate(_prefab, transform);
                    entry = new Entry { View = view };
                    _active.Add(entity, entry);
                    float angle = Mathf.Atan2(wall.Normal.y, wall.Normal.x) * Mathf.Rad2Deg + 90f;
                    view.Show(new Vector3(wall.Position.x, wall.Position.y, _z), angle, 2f * wall.HalfWidth,
                        2f * wall.HalfThickness, entity.Index ^ entity.Version, rise, wall.VisualScale);
                }
                else 
                    entry.View.SetRise(rise);

                entry.View.SetPaused(!playing);
            }

            _missing.Clear();

            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key))
                    _missing.Add(pair.Key);

            foreach (Entity entity in _missing)
            {
                Entry entry = _active[entity];
                _active.Remove(entity);
                if (!playing)
                {
                    Return(entry.View);
                    continue;
                }

                entry.Age = 0f;
                entry.View.BeginBreak();
                _breaking.Add(entry);
            }

            for (int i = _breaking.Count - 1; i >= 0; i--)
            {
                Entry entry = _breaking[i];
                entry.View.SetPaused(!playing);
                entry.Age += dt;
                float t = entry.Age / Mathf.Max(0.01f, _breakDuration);
                entry.View.SetBreak(t);
                if (t >= 1f && (!entry.View.HasLiveBreakParticles || entry.Age >= Mathf.Max(0.01f, _breakDuration) + _maxParticleTail))
                {
                    Return(entry.View);
                    _breaking.RemoveAt(i);
                }
            }
        }

        private void Return(StalagmiteView view)
        {
            if (view == null)
                return;

            view.Hide();
            _pool.Push(view);
        }

        private void Clear()
        {
            foreach (var entry in _active.Values)
                Return(entry.View);

            foreach (var entry in _breaking)
                Return(entry.View);

            _active.Clear();
            _breaking.Clear();
            _missing.Clear();
            _seen.Clear();
        }

        private void DisposeQueries()
        {
            if (_world != null && _world.IsCreated)
            {
                _walls.Dispose();
                _flow.Dispose();
                _player.Dispose();
            }

            _world = null;
            _lastPlayer = Entity.Null;
        }

        private void OnDisable() => Clear();
        private void OnDestroy() => DisposeQueries();
    }
}