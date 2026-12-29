using System.Collections.Generic;
using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [DisallowMultipleComponent]
    public sealed class EnemyAttackTelegraphPresenter : MonoBehaviour
    {
        [Header("Rendering")]
        [SerializeField] private Material _material;
        [SerializeField] private Material _fillMaterial;
        [SerializeField] private string _sortingLayer = "Default";
        [SerializeField] private int _sortingOrder = 20;
        [SerializeField] private float _zPosition = -0.1f;
        [SerializeField, Min(0.001f)] private float _lineWidth = 0.06f;
        [SerializeField, Range(4, 32)] private int _arcSegments = 12;
        [Header("Colors")]
        [SerializeField] private Color _windupOutlineColor = new Color(1f, 1f, 1f, 0.95f);
        [SerializeField] private Color _windupFillColor = new Color(1f, 0.35f, 0.1f, 0.28f);
        [SerializeField] private Color _activeOutlineColor = new Color(1f, 0.3f, 0.3f, 0.95f);
        [SerializeField] private Color _activeFillColor = new Color(1f, 0.08f, 0.08f, 0.45f);

        private readonly Dictionary<Entity, EnemyAttackTelegraphView> _active = new();
        private readonly Stack<EnemyAttackTelegraphView> _pool = new();
        private readonly HashSet<Entity> _visible = new();
        private readonly List<Entity> _expired = new();
        private World _world;
        private EntityQuery _query;
        private Material _runtimeFillMaterial;

        private void OnEnable()
        {
            if (_material == null)
                Debug.LogError("Assign an outline material to EnemyAttackTelegraphPresenter.", this);
        }

        private void LateUpdate()
        {
            if (_material == null || !TryBindWorld()) return;
            _visible.Clear();
            using var entities = _query.ToEntityArray(Allocator.Temp);
            using var attacks = _query.ToComponentDataArray<EnemyAttackState>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var attack = attacks[i];
                if (attack.Phase != EnemyAttackPhase.Windup && attack.Phase != EnemyAttackPhase.Active) continue;
                if (attack.PathLength <= 0f || attack.HitRadius <= 0f) continue;
                Entity entity = entities[i];
                _visible.Add(entity);
                if (!_active.TryGetValue(entity, out var view))
                {
                    view = _pool.Count > 0 ? _pool.Pop() : new EnemyAttackTelegraphView(transform, _material,
                        GetFillMaterial(), _sortingLayer, _sortingOrder, _lineWidth, _arcSegments, _zPosition);
                    _active.Add(entity, view);
                }

                Color outline = attack.Phase == EnemyAttackPhase.Windup ? _windupOutlineColor : _activeOutlineColor;
                Color fill = attack.Phase == EnemyAttackPhase.Windup ? _windupFillColor : _activeFillColor;
                view.Show(attack, outline, fill);
            }
            _expired.Clear();
            foreach (var pair in _active)
                if (!_visible.Contains(pair.Key)) _expired.Add(pair.Key);
            foreach (Entity entity in _expired)
            {
                var view = _active[entity];
                view.Hide();
                _pool.Push(view);
                _active.Remove(entity);
            }
        }

        private Material GetFillMaterial()
        {
            if (_fillMaterial != null)
                return _fillMaterial;
            if (_runtimeFillMaterial != null)
                return _runtimeFillMaterial;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            _runtimeFillMaterial = shader != null ? new Material(shader) : null;
            if (_runtimeFillMaterial == null)
                Debug.LogError("Could not create a fallback fill material for EnemyAttackTelegraphPresenter.", this);
            return _runtimeFillMaterial;
        }

        private bool TryBindWorld()
        {
            World current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated)
            {
                ReleaseWorld();
                return false;
            }
            if (ReferenceEquals(_world, current)) return true;
            ReleaseWorld();
            _world = current;
            _query = current.EntityManager.CreateEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<EnemyTag>(), ComponentType.ReadOnly<EnemyAttackState>() },
                None = new[] { ComponentType.ReadOnly<Dead>() }
            });
            return true;
        }

        private void OnDisable() => ReleaseWorld();

        private void ReleaseWorld()
        {
            foreach (var pair in _active)
            {
                pair.Value.Hide();
                _pool.Push(pair.Value);
            }
            _active.Clear();
            _visible.Clear();
            _expired.Clear();
            if (_world != null && _world.IsCreated) _query.Dispose();
            _world = null;
            _query = default;
        }

        private void OnDestroy()
        {
            if (_runtimeFillMaterial != null)
                Destroy(_runtimeFillMaterial);
        }
    }
}
