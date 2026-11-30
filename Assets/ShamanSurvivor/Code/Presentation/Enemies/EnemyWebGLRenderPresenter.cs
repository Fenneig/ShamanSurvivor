using ShamanSurvivor.Runtime;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShamanSurvivor.Presentation
{
    public sealed class EnemyWebGLRenderPresenter : MonoBehaviour
    {
        [Header("Enemy Mesh")]
        [SerializeField] private Mesh _mesh;
        [SerializeField] private Material _material;
        [SerializeField] private Camera _targetCamera;
        [SerializeField, Min(0)] private int _subMeshIndex;

        [Header("Transform adjustments")]
        [SerializeField] private Vector3 _positionOffset = Vector3.zero;
        [SerializeField] private Vector3 _rotationOffsetEuler = Vector3.zero;
        [SerializeField] private Vector3 _visualScale = Vector3.one;

        [Header("Performance")]
        [SerializeField, Range(1, 256)] private int _batchCapacity = 256;

        [Header("Debug")]
        [Tooltip("Use only for testing: Entities Graphics might also render enemies in Editor.")]
        [SerializeField] private bool _renderInEditor;
        [SerializeField] private bool _logFirstDraw = true;

        private Matrix4x4[] _matrices;
        private World _world;
        private EntityManager _entityManager;
        private EntityQuery _enemyQuery;
        private Quaternion _rotationOffset;
        private bool _loggedFirstDraw;
        private bool _loggedUnsupportedInstancing;

        private void Awake()
        {
            _matrices = new Matrix4x4[Mathf.Clamp(_batchCapacity, 1, 256)];
            _rotationOffset = Quaternion.Euler(_rotationOffsetEuler);
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR
            if (!_renderInEditor)
                return;
#elif !UNITY_WEBGL
            return;
#endif
            if (_mesh == null || _material == null)
                return;

            if (_subMeshIndex < 0 || _subMeshIndex >= _mesh.subMeshCount)
                return;

            if (!TryGetEnemyQuery())
                return;

            if (_enemyQuery.IsEmptyIgnoreFilter)
                return;

            // Native allocation, freed within this frame (not managed GC).
            using NativeArray<LocalTransform> transforms =
                _enemyQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            if (transforms.Length == 0)
                return;

            bool canInstance = SystemInfo.supportsInstancing && _material.enableInstancing;
            if (!canInstance && !_loggedUnsupportedInstancing)
            {
                Debug.LogWarning("[EnemyWebGLRenderPresenter] GPU instancing unavailable or disabled " +
                                 "in enemy material. Using slower non-instanced fallback.", this);
                _loggedUnsupportedInstancing = true;
            }

            var renderParams = new RenderParams(_material)
            {
                camera = _targetCamera,
                layer = gameObject.layer,
                receiveShadows = false,
                shadowCastingMode = ShadowCastingMode.Off
            };

            int count = 0;
            for (int i = 0; i < transforms.Length; i++)
            {
                LocalTransform enemy = transforms[i];
                var rotation = enemy.Rotation.value;
                Quaternion worldRotation =
                    new Quaternion(rotation.x, rotation.y, rotation.z, rotation.w) *
                    _rotationOffset;

                Vector3 position = new Vector3(
                    enemy.Position.x + _positionOffset.x,
                    enemy.Position.y + _positionOffset.y,
                    enemy.Position.z + _positionOffset.z);

                Vector3 scale = _visualScale * enemy.Scale;
                _matrices[count++] = Matrix4x4.TRS(position, worldRotation, scale);

                if (count == _matrices.Length)
                {
                    DrawBatch(ref renderParams, count, canInstance);
                    count = 0;
                }
            }

            if (count > 0)
                DrawBatch(ref renderParams, count, canInstance);

            if (_logFirstDraw && !_loggedFirstDraw)
            {
                Debug.Log($"[EnemyWebGLRenderPresenter] Rendered {transforms.Length} ECS enemies.", this);
                _loggedFirstDraw = true;
            }
        }

        private void DrawBatch(ref RenderParams renderParams, int count, bool canInstance)
        {
            if (canInstance)
            {
                Graphics.RenderMeshInstanced(renderParams, _mesh, _subMeshIndex, _matrices, count);
            }
            else
            {
                for (int i = 0; i < count; i++)
                    Graphics.RenderMesh(renderParams, _mesh, _subMeshIndex, _matrices[i]);
            }
        }

        private bool TryGetEnemyQuery()
        {
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                _world = null;
                return false;
            }

            if (_world == world)
                return true;

            _world = world;
            _entityManager = world.EntityManager;

            _enemyQuery = _entityManager.CreateEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<EnemyTag>(),
                    ComponentType.ReadOnly<LocalTransform>()
                },
                None = new[] { ComponentType.ReadOnly<Dead>() }
            });

            return true;
        }
    }
}
