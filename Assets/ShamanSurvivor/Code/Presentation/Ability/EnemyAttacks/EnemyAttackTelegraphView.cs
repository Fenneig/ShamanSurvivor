using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShamanSurvivor.Presentation
{
    internal sealed class EnemyAttackTelegraphView
    {
        private const float MinRenderableLength = 0.0001f;

        private readonly MeshRenderer _outlineRenderer;
        private readonly Mesh _outlineMesh;
        private readonly Vector3[] _outlineVertices;
        private readonly Color32[] _outlineColors;
        private readonly Vector3[] _innerPoints;
        private readonly float _halfLineWidth;
        private readonly MeshFilter _fillFilter;
        private readonly MeshRenderer _fillRenderer;
        private readonly Mesh _fillMesh;
        private readonly Material _fillMaterialInstance;
        private readonly Vector3[] _outlinePoints;
        private readonly Vector3[] _boundaryPoints;
        private readonly Vector3[] _meshVertices;
        private readonly int[] _meshTriangles;
        private readonly int _arcSegments;
        private readonly float _z;

        public EnemyAttackTelegraphView(Transform parent, Material outlineMaterial, Material fillMaterial,
            string sortingLayer, int sortingOrder, float lineWidth, int arcSegments, float z)
        {
            _arcSegments = Mathf.Max(4, arcSegments);
            _z = z;

            _halfLineWidth = Mathf.Max(0.001f, lineWidth) * 0.5f;
            int boundaryCount = 2 * (_arcSegments + 1);
            _outlinePoints = new Vector3[boundaryCount];
            _innerPoints = new Vector3[boundaryCount];
            _outlineVertices = new Vector3[boundaryCount * 2];
            _outlineColors = new Color32[_outlineVertices.Length];
            var outlineTriangles = new int[boundaryCount * 6];
            var outlineNormals = new Vector3[_outlineVertices.Length];
            var outlineUV = new Vector2[_outlineVertices.Length];
            for (int i = 0; i < boundaryCount; i++)
            {
                int next = (i + 1) % boundaryCount;
                int index = i * 6;
                outlineTriangles[index] = i;
                outlineTriangles[index + 1] = i + boundaryCount;
                outlineTriangles[index + 2] = next;
                outlineTriangles[index + 3] = next;
                outlineTriangles[index + 4] = i + boundaryCount;
                outlineTriangles[index + 5] = next + boundaryCount;
                outlineNormals[i] = Vector3.back;
                outlineNormals[i + boundaryCount] = Vector3.back;
                outlineUV[i] = new Vector2(0.5f, 0.5f);
                outlineUV[i + boundaryCount] = new Vector2(0.5f, 0.5f);
            }

            var outlineObject = new GameObject("Enemy attack telegraph outline");
            outlineObject.transform.SetParent(parent, false);
            var outlineFilter = outlineObject.AddComponent<MeshFilter>();
            _outlineRenderer = outlineObject.AddComponent<MeshRenderer>();
            _outlineRenderer.sharedMaterial = outlineMaterial;
            _outlineRenderer.sortingLayerName = sortingLayer;
            _outlineRenderer.sortingOrder = sortingOrder;
            _outlineRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _outlineRenderer.receiveShadows = false;
            _outlineMesh = new Mesh { name = "Enemy attack telegraph outline mesh" };
            _outlineMesh.MarkDynamic();
            _outlineMesh.vertices = _outlineVertices;
            _outlineMesh.triangles = outlineTriangles;
            _outlineMesh.normals = outlineNormals;
            _outlineMesh.uv = outlineUV;
            _outlineMesh.colors32 = _outlineColors;
            outlineFilter.sharedMesh = _outlineMesh;

            var fillObject = new GameObject("Enemy attack telegraph fill");
            fillObject.transform.SetParent(parent, false);
            _fillFilter = fillObject.AddComponent<MeshFilter>();
            _fillRenderer = fillObject.AddComponent<MeshRenderer>();
            _fillMaterialInstance = new Material(fillMaterial);
            _fillRenderer.sharedMaterial = _fillMaterialInstance;
            _fillRenderer.sortingLayerName = sortingLayer;
            _fillRenderer.sortingOrder = sortingOrder - 1;
            _fillRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _fillRenderer.receiveShadows = false;
            _fillMesh = new Mesh { name = "Enemy attack telegraph fill mesh" };
            _fillMesh.MarkDynamic();
            _fillFilter.sharedMesh = _fillMesh;

            _boundaryPoints = new Vector3[boundaryCount];
            _meshVertices = new Vector3[boundaryCount + 1];
            _meshTriangles = new int[boundaryCount * 3];
            for (int i = 0; i < boundaryCount; i++)
            {
                int next = i + 1;
                if (next == boundaryCount)
                    next = 0;
                int triIndex = i * 3;
                _meshTriangles[triIndex] = 0;
                _meshTriangles[triIndex + 1] = i + 1;
                _meshTriangles[triIndex + 2] = next + 1;
            }

            Hide();
        }

        public void Show(in EnemyAttackState attack, EnemyAttackHitShape shape, Color outlineColor, Color fillColor)
        {
            Vector2 fullStart = new Vector2(attack.Start.x, attack.Start.y);
            Vector2 direction = new Vector2(attack.Direction.x, attack.Direction.y);
            Vector2 fullEnd = fullStart + direction * attack.PathLength;
            Vector2 outlineStart = fullStart;
            if (shape == EnemyAttackHitShape.Circle)
            {
                outlineStart = fullEnd = new Vector2(attack.TargetPosition.x, attack.TargetPosition.y);
            }
            else if (attack.Phase == EnemyAttackPhase.Active)
                outlineStart += direction * attack.Travelled;

            BuildOutline(outlineStart, fullEnd, attack.HitRadius, outlineColor);
            _outlineRenderer.gameObject.SetActive(true);

            float progress = GetFillProgress(attack);
            if (progress <= 0f)
            {
                _fillRenderer.gameObject.SetActive(false);
                return;
            }

            BuildFill(in attack, shape, progress, fillColor);
        }

        public void Hide()
        {
            _outlineRenderer.gameObject.SetActive(false);
            _fillRenderer.gameObject.SetActive(false);
        }

        private float GetFillProgress(in EnemyAttackState attack)
        {
            if (attack.Phase == EnemyAttackPhase.Active)
                return 1f;
            if (attack.Phase != EnemyAttackPhase.Windup)
                return 0f;
            if (attack.WindupDuration <= 0.0001f)
                return 1f;
            return Mathf.Clamp01(1f - attack.Remaining / attack.WindupDuration);
        }

        private void BuildOutline(Vector2 start, Vector2 end, float radius, Color color)
        {
            BuildCapsuleBoundary(start, end, radius + _halfLineWidth, _outlinePoints);
            BuildCapsuleBoundary(start, end, Mathf.Max(0f, radius - _halfLineWidth), _innerPoints);
            int count = _outlinePoints.Length;
            Color32 tint = color;
            Transform outlineTransform = _outlineRenderer.transform;
            for (int i = 0; i < count; i++)
            {
                _outlineVertices[i] = outlineTransform.InverseTransformPoint(_outlinePoints[i]);
                _outlineVertices[i + count] = outlineTransform.InverseTransformPoint(_innerPoints[i]);
                _outlineColors[i] = tint;
                _outlineColors[i + count] = tint;
            }
            _outlineMesh.vertices = _outlineVertices;
            _outlineMesh.colors32 = _outlineColors;
            _outlineMesh.RecalculateBounds();
        }

        public void Dispose()
        {
            if (_outlineMesh != null) Object.Destroy(_outlineMesh);
            if (_fillMesh != null) Object.Destroy(_fillMesh);
            if (_fillMaterialInstance != null) Object.Destroy(_fillMaterialInstance);
            if (_outlineRenderer != null) Object.Destroy(_outlineRenderer.gameObject);
            if (_fillRenderer != null) Object.Destroy(_fillRenderer.gameObject);
        }

        private void BuildFill(in EnemyAttackState attack, EnemyAttackHitShape shape, float progress, Color fillColor)
        {
            Vector2 start = new Vector2(attack.Start.x, attack.Start.y);
            Vector2 direction = new Vector2(attack.Direction.x, attack.Direction.y);
            Vector2 end = start + direction * attack.PathLength;
            if (attack.Phase == EnemyAttackPhase.Active)
                start += direction * attack.Travelled;

            Vector2 fillStart;
            Vector2 fillEnd;
            float outlineLength = Vector2.Distance(start, end);
            float radius = attack.HitRadius;

            if (shape == EnemyAttackHitShape.Circle)
            {
                fillStart = fillEnd = new Vector2(attack.TargetPosition.x, attack.TargetPosition.y);
                radius *= progress;
            }
            else if (attack.Phase == EnemyAttackPhase.Active)
            {
                fillStart = start;
                fillEnd = end;
            }
            else
            {
                switch (attack.TelegraphFillMode)
                {
                    case EnemyAttackTelegraphFillMode.FromCenter:
                    {
                        Vector2 center = start + direction * (outlineLength * 0.5f);
                        float halfLength = outlineLength * progress * 0.5f;
                        fillStart = center - direction * halfLength;
                        fillEnd = center + direction * halfLength;
                        break;
                    }
                    default:
                    {
                        fillStart = start;
                        fillEnd = start + direction * (outlineLength * progress);
                        break;
                    }
                }
            }

            BuildCapsuleBoundary(fillStart, fillEnd, radius, _boundaryPoints);

            Vector2 centerPoint = 0.5f * (fillStart + fillEnd);
            Transform fillTransform = _fillRenderer.transform;
            _meshVertices[0] = fillTransform.InverseTransformPoint(new Vector3(centerPoint.x, centerPoint.y, _z));
            for (int i = 0; i < _boundaryPoints.Length; i++)
                _meshVertices[i + 1] = fillTransform.InverseTransformPoint(_boundaryPoints[i]);

            _fillMesh.Clear(false);
            _fillMesh.vertices = _meshVertices;
            _fillMesh.triangles = _meshTriangles;
            _fillMesh.RecalculateBounds();
            _fillMaterialInstance.color = fillColor;
            _fillRenderer.gameObject.SetActive(true);
        }

        private void BuildCapsuleBoundary(Vector2 start, Vector2 end, float radius, Vector3[] output)
        {
            Vector2 axis = end - start;
            float length = axis.magnitude;
            Vector2 direction = length > MinRenderableLength ? axis / length : Vector2.right;
            Vector2 side = new Vector2(-direction.y, direction.x);
            if (length <= MinRenderableLength)
            {
                int circleSegments = output.Length;
                for (int i = 0; i < circleSegments; i++)
                {
                    float angle = Mathf.PI * 2f * i / circleSegments;
                    Vector2 p = start + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    output[i] = new Vector3(p.x, p.y, _z);
                }
                return;
            }

            for (int i = 0; i <= _arcSegments; i++)
            {
                float angle = -Mathf.PI * 0.5f + Mathf.PI * i / _arcSegments;
                Vector2 offset = (direction * Mathf.Cos(angle) + side * Mathf.Sin(angle)) * radius;
                Vector2 p = end + offset;
                output[i] = new Vector3(p.x, p.y, _z);
                p = start - offset;
                output[_arcSegments + 1 + i] = new Vector3(p.x, p.y, _z);
            }
        }
    }
}
