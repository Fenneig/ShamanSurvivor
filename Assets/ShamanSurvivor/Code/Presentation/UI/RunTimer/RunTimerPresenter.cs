using ShamanSurvivor.Runtime;
using Unity.Entities;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [RequireComponent(typeof(RunTimerView))]
    public sealed class RunTimerPresenter : MonoBehaviour
    {
        [SerializeField] private RunTimerView _view;
        private World _world;
        private EntityQuery _query;
        private int _lastSecond = -1;

        private void Awake() => _view = GetComponent<RunTimerView>();

        private void OnEnable()
        {
            _lastSecond = -1;
            _view.SetTime(0);
        }

        private void Update()
        {
            if (!TryBindWorld() || _query.CalculateEntityCount() != 1)
                return;

            int seconds = (int)System.Math.Max(0d, _query.GetSingleton<RunTime>().Elapsed);
            if (seconds == _lastSecond)
                return;

            _lastSecond = seconds;
            _view.SetTime(seconds);
        }

        private bool TryBindWorld()
        {
            World current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated)
            {
                ReleaseQuery();
                return false;
            }

            if (ReferenceEquals(_world, current))
                return true;

            ReleaseQuery();
            _world = current;
            _query = current.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<RunTime>());
            _lastSecond = -1;
            _view.SetTime(0);
            return true;
        }

        private void OnDisable() => ReleaseQuery();

        private void ReleaseQuery()
        {
            if (_world != null && _world.IsCreated)
                _query.Dispose();

            _world = null;
            _query = default;
        }
    }
}
