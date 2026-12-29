using ShamanSurvivor.Runtime;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class CameraBoundsPresenter : MonoBehaviour
    {
        private Camera _camera;
        private PlayerCameraFollow _follow;
        private World _world;
        private EntityQuery _query;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _follow = GetComponent<PlayerCameraFollow>();
        }

        // Publish before rendering, and refresh after PlayerCameraFollow.LateUpdate.
        private void Update() => Publish();
        private void LateUpdate() => Publish();

        private void Publish()
        {
            if (!TryBindWorld() || _query.CalculateEntityCount() != 1) return;
            var bounds = new CameraBounds();
            if (_camera != null && _camera.isActiveAndEnabled && _camera.orthographic && TryGetBounds(out var min, out var max))
            {
                bounds.Valid = true;
                bounds.Min = min;
                bounds.Max = max;
                if (_follow != null && _follow.isActiveAndEnabled)
                {
                    var position = _camera.transform.position;
                    float2 center = new float2(position.x, position.y);
                    Vector2 offset = _follow.Offset;
                    float2 followOffset = new float2(offset.x, offset.y);
                    bounds.FollowsPlayer = true;
                    bounds.FollowMinOffset = min - center + followOffset;
                    bounds.FollowMaxOffset = max - center + followOffset;
                }
            }
            _world.EntityManager.SetComponentData(_query.GetSingletonEntity(), bounds);
        }

        private bool TryGetBounds(out float2 min, out float2 max)
        {
            min = new float2(float.PositiveInfinity);
            max = new float2(float.NegativeInfinity);
            // Project all viewport corners onto the gameplay plane (XY, z = 0).
            for (int i = 0; i < 4; i++)
            {
                Ray ray = _camera.ViewportPointToRay(new Vector3(i & 1, (i >> 1) & 1, 0f));
                if (Mathf.Abs(ray.direction.z) < 0.00001f) return false;
                float distance = -ray.origin.z / ray.direction.z;
                if (distance < 0f) return false;
                Vector3 p = ray.GetPoint(distance);
                float2 point = new float2(p.x, p.y);
                min = math.min(min, point);
                max = math.max(max, point);
            }
            return math.all(math.isfinite(min)) && math.all(math.isfinite(max)) && math.all(min < max);
        }

        private bool TryBindWorld()
        {
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                ReleaseQuery();
                return false;
            }
            if (_world == world) return true;
            ReleaseQuery();
            _world = world;
            _query = world.EntityManager.CreateEntityQuery(ComponentType.ReadWrite<CameraBounds>());
            return true;
        }

        private void OnDisable()
        {
            if (_world != null && _world.IsCreated && _query.CalculateEntityCount() == 1)
                _world.EntityManager.SetComponentData(_query.GetSingletonEntity(), new CameraBounds());
            ReleaseQuery();
        }

        private void ReleaseQuery()
        {
            if (_world != null && _world.IsCreated) _query.Dispose();
            _world = null;
            _query = default;
        }
    }
}
