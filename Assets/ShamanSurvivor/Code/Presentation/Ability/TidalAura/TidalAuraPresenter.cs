using ShamanSurvivor.Runtime;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class TidalAuraPresenter : MonoBehaviour
    {
        [Header("View")]
        [SerializeField] private TidalAuraView _view;
        [Header("Pooled Effects")]
        [SerializeField] private TidalSurgeWaveView _wavePrefab;
        [SerializeField] private DeepPressureEffectView _pressurePrefab;
        [SerializeField] private Transform _effectsRoot;
        [SerializeField, Min(0)] private int _maxVisibleEffects = 32;
        [Header("World")]
        [SerializeField] private float _zPosition = -0.15f;
        [SerializeField] private float _waveZPosition = -0.16f;
        [SerializeField] private float _pressureZPosition = -0.12f;

        private World _world;
        private EntityManager _entityManager;
        private EntityQuery _storageQuery;
        private EntityQuery _flowQuery;
        private Entity _owner;
        private TidalAuraEffects _effects;

        private void Awake()
        {
            // Root must not follow the player or be disabled with the aura view.
            _effects = new TidalAuraEffects(_wavePrefab, _pressurePrefab, _effectsRoot, _maxVisibleEffects);
        }

        private void LateUpdate()
        {
            if (!TryInitialize() || !TryGetState(out Entity storage, out TidalAuraVisualState state))
            {
                Hide();
                return;
            }
            if (_owner != state.Owner)
            {
                _effects.Clear();
                _owner = state.Owner;
            }
            float dt = IsPlaying() ? Time.deltaTime : 0f;
            var position = _entityManager.GetComponentData<LocalTransform>(state.Owner).Position;
            if (_view != null)
            {
                _view.Show(new Vector2(position.x, position.y), state.InnerRadius, state.CooldownPhase, _zPosition, dt);
                _view.ShowEvolution(state, dt);
            }
            _effects.RenderWaves(_entityManager.GetBuffer<TidalAuraWave>(storage, true), state.Owner, _waveZPosition, dt);
            _effects.RenderPressure(_entityManager.GetBuffer<TidalAuraPressure>(storage, true), _entityManager,
                Mathf.Max(0, _maxVisibleEffects), _pressureZPosition, dt);
        }

        private void OnDisable()
        {
            Hide();
        }

        private void OnDestroy()
        {
            _effects?.Dispose();
            if (_world != null && _world.IsCreated)
            {
                _storageQuery.Dispose();
                _flowQuery.Dispose();
            }
        }

        private bool TryInitialize()
        {
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return false;
            if (_world == world) return true;
            if (_world != null && _world.IsCreated)
            {
                _storageQuery.Dispose();
                _flowQuery.Dispose();
            }
            _effects.Clear();
            _owner = Entity.Null;
            _world = world;
            _entityManager = world.EntityManager;
            _storageQuery = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<TidalAuraVisualState>(),
                ComponentType.ReadOnly<TidalAuraWave>(),
                ComponentType.ReadOnly<TidalAuraPressure>());
            _flowQuery = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<GameFlowState>());
            return true;
        }

        private bool TryGetState(out Entity storage, out TidalAuraVisualState state)
        {
            storage = Entity.Null;
            state = default;
            if (_storageQuery.CalculateEntityCount() != 1) return false;
            storage = _storageQuery.GetSingletonEntity();
            state = _entityManager.GetComponentData<TidalAuraVisualState>(storage);
            if (state.Owner == Entity.Null || !_entityManager.Exists(state.Owner) ||
                !_entityManager.HasComponent<PlayerTag>(state.Owner) ||
                !_entityManager.HasComponent<LocalTransform>(state.Owner)) return false;
            return !_entityManager.HasComponent<Dead>(state.Owner) ||
                   !_entityManager.IsComponentEnabled<Dead>(state.Owner);
        }

        private bool IsPlaying()
        {
            if (_flowQuery.CalculateEntityCount() != 1) return false;
            return _entityManager.GetComponentData<GameFlowState>(_flowQuery.GetSingletonEntity()).Phase == GamePhase.Playing;
        }

        private void Hide()
        {
            if (_view != null) _view.Hide();
            _effects?.Clear();
            _owner = Entity.Null;
        }
    }
}
