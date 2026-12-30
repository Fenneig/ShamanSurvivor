using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RunResultsView))]
    public sealed class RunResultsPresenter : MonoBehaviour
    {
        private RunResultsView _view;
        private World _world;
        private EntityQuery _runQuery;
        private EntityQuery _playerQuery;
        private bool _shown;

        private void Awake() => _view = GetComponent<RunResultsView>();

        private void OnEnable()
        {
            _shown = false;
            _view.Hide();
        }

        private void LateUpdate()
        {
            if (!TryBindWorld() || _runQuery.CalculateEntityCount() != 1)
            {
                Hide();
                return;
            }

            var phase = _runQuery.GetSingleton<RunState>().Phase;
            if (!RunTransitionUtility.IsFinished(phase))
            {
                Hide();
                return;
            }

            if (_shown) return;
            int level = _playerQuery.CalculateEntityCount() == 1
                ? _playerQuery.GetSingleton<PlayerExperience>().Level : 0;
            _view.Show(phase, _runQuery.GetSingleton<RunTime>().Elapsed, level);
            _shown = true;
        }

        private bool TryBindWorld()
        {
            World current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated)
            {
                ReleaseQueries();
                return false;
            }
            if (ReferenceEquals(_world, current)) return true;
            ReleaseQueries();
            _world = current;
            var manager = current.EntityManager;
            _runQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<RunState>(), ComponentType.ReadOnly<RunTime>());
            _playerQuery = manager.CreateEntityQuery(ComponentType.ReadOnly<PlayerTag>(), ComponentType.ReadOnly<PlayerExperience>());
            return true;
        }

        private void Hide()
        {
            if (!_shown) return;
            _shown = false;
            _view.Hide();
        }

        private void OnDisable() => ReleaseQueries();

        private void ReleaseQueries()
        {
            Hide();
            if (_world != null && _world.IsCreated)
            {
                _runQuery.Dispose();
                _playerQuery.Dispose();
            }
            _world = null;
            _runQuery = default;
            _playerQuery = default;
        }
    }
}
