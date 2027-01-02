using System.Collections.Generic;
using ShamanSurvivor.Configs;
using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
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
        [Header("Color schemes")]
        [SerializeField] private EnemyAttackTelegraphConfig _directAttackColors;
        [SerializeField] private EnemyAttackTelegraphConfig _projectileAttackColors;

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
                var definitions = _world.EntityManager.GetBuffer<EnemyAttackDefinition>(entity, true);
                if (attack.Index < 0 || attack.Index >= definitions.Length) continue;
                var definition = definitions[attack.Index];
                bool projectile = definition.AttackType == EnemyAttackType.Projectile;
                if (projectile && attack.Phase != EnemyAttackPhase.Windup) continue;
                var colors = ResolveColors(definition, projectile);
                colors.GetColors(attack.Phase == EnemyAttackPhase.Active, out Color outline, out Color fill);
                _visible.Add(entity);
                if (!_active.TryGetValue(entity, out var view))
                {
                    view = _pool.Count > 0 ? _pool.Pop() : new EnemyAttackTelegraphView(transform, _material,
                        GetFillMaterial(), _sortingLayer, _sortingOrder, _lineWidth, _arcSegments, _zPosition);
                    _active.Add(entity, view);
                }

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

        private EnemyAttackTelegraphPalette ResolveColors(in EnemyAttackDefinition definition, bool projectile)
        {
            var custom = definition.TelegraphColors.Value as EnemyAttackTelegraphConfig;
            if (custom != null) return custom.Colors;
            var fallback = projectile ? _projectileAttackColors : _directAttackColors;
            if (fallback != null) return fallback.Colors;
            return projectile ? EnemyAttackTelegraphPalette.Projectile : EnemyAttackTelegraphPalette.Direct;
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
                All = new[] { ComponentType.ReadOnly<EnemyTag>(), ComponentType.ReadOnly<EnemyAttackState>(), ComponentType.ReadOnly<EnemyAttackDefinition>() },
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
            foreach (var view in _active.Values)
                view.Dispose();
            _active.Clear();
            while (_pool.Count > 0)
                _pool.Pop().Dispose();
            if (_world != null && _world.IsCreated)
                _query.Dispose();
            _world = null;
            _query = default;
            if (_runtimeFillMaterial != null)
                Destroy(_runtimeFillMaterial);
        }
    }
}
