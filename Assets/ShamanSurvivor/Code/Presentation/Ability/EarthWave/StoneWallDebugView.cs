using UnityEngine;
#if UNITY_EDITOR
using Unity.Collections;
using Unity.Entities;
using ShamanSurvivor.Runtime;
#endif

namespace ShamanSurvivor.Presentation
{
    public sealed class StoneWallDebugView : MonoBehaviour
    {
#if UNITY_EDITOR
        [SerializeField] private Color _color = new(1f, 0.65f, 0.2f, 0.9f);
        [SerializeField] private float _z = -0.2f;

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            using var query = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<StoneWall>());
            using var walls = query.ToComponentDataArray<StoneWall>(Allocator.Temp);
            Matrix4x4 oldMatrix = Gizmos.matrix;
            Color oldColor = Gizmos.color;
            Gizmos.color = _color;
            foreach (var wall in walls)
            {
                if (wall.RemainingDuration <= 0f) continue;
                float angle = Mathf.Atan2(wall.Normal.y, wall.Normal.x) * Mathf.Rad2Deg;
                Gizmos.matrix = Matrix4x4.TRS(new Vector3(wall.Position.x, wall.Position.y, _z),
                    Quaternion.Euler(0f, 0f, angle), Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, new Vector3(wall.HalfThickness * 2f, wall.HalfWidth * 2f, 0.01f));
            }
            Gizmos.matrix = oldMatrix;
            Gizmos.color = oldColor;
        }
#endif
    }
}
