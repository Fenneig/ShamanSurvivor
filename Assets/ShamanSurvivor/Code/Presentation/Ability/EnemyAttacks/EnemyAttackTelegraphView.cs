using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShamanSurvivor.Presentation
{
    internal sealed class EnemyAttackTelegraphView
    {
        private const float MinRenderableLength = 0.0001f;

        private readonly LineRenderer _line;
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

            var outlineObject = new GameObject("Enemy attack telegraph outline");
            outlineObject.transform.SetParent(parent, false);
            _line = outlineObject.AddComponent<LineRenderer>();
            _line.sharedMaterial = outlineMaterial;
            _line.useWorldSpace = true;
            _line.loop = true;
            _line.alignment = LineAlignment.View;
            _line.startWidth = lineWidth;
            _line.endWidth = lineWidth;
            _line.sortingLayerName = sortingLayer;
            _line.sortingOrder = sortingOrder;
            _line.shadowCastingMode = ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.numCornerVertices = 2;
            _outlinePoints = new Vector3[2 * (_arcSegments + 1)];
            _line.positionCount = _outlinePoints.Length;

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

            int boundaryCount = 2 * (_arcSegments + 1);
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

        public void Show(in EnemyAttackState attack, Color outlineColor, Color fillColor)
        {
            Vector2 fullStart = new Vector2(attack.Start.x, attack.Start.y);
            Vector2 direction = new Vector2(attack.Direction.x, attack.Direction.y);
            Vector2 fullEnd = fullStart + direction * attack.PathLength;
            Vector2 outlineStart = fullStart;
            if (attack.Phase == EnemyAttackPhase.Active)
                outlineStart += direction * attack.Travelled;

            BuildOutline(outlineStart, fullEnd, attack.HitRadius);
            _line.startColor = outlineColor;
            _line.endColor = outlineColor;
            _line.SetPositions(_outlinePoints);
            _line.gameObject.SetActive(true);

            float progress = GetFillProgress(attack);
            if (progress <= 0f)
            {
                _fillRenderer.gameObject.SetActive(false);
                return;
            }

            BuildFill(in attack, progress, fillColor);
        }

        public void Hide()
        {
            _line.gameObject.SetActive(false);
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

        private void BuildOutline(Vector2 start, Vector2 end, float radius)
        {
            Vector2 direction = (end - start).normalized;
            if (direction.sqrMagnitude <= 0.000001f)
                direction = Vector2.right;
            Vector2 side = new Vector2(-direction.y, direction.x);
            for (int i = 0; i <= _arcSegments; i++)
            {
                float angle = -Mathf.PI * 0.5f + Mathf.PI * i / _arcSegments;
                Vector2 offset = (direction * Mathf.Cos(angle) + side * Mathf.Sin(angle)) * radius;
                Vector2 p = end + offset;
                _outlinePoints[i] = new Vector3(p.x, p.y, _z);
                p = start - offset;
                _outlinePoints[_arcSegments + 1 + i] = new Vector3(p.x, p.y, _z);
            }
        }

        private void BuildFill(in EnemyAttackState attack, float progress, Color fillColor)
        {
            Vector2 start = new Vector2(attack.Start.x, attack.Start.y);
            Vector2 direction = new Vector2(attack.Direction.x, attack.Direction.y);
            Vector2 end = start + direction * attack.PathLength;
            if (attack.Phase == EnemyAttackPhase.Active)
                start += direction * attack.Travelled;

            Vector2 fillStart;
            Vector2 fillEnd;
            float outlineLength = Vector2.Distance(start, end);

            if (attack.Phase == EnemyAttackPhase.Active)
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

            BuildCapsuleBoundary(fillStart, fillEnd, attack.HitRadius, _boundaryPoints);

            Vector2 centerPoint = 0.5f * (fillStart + fillEnd);
            _meshVertices[0] = new Vector3(centerPoint.x, centerPoint.y, _z);
            for (int i = 0; i < _boundaryPoints.Length; i++)
                _meshVertices[i + 1] = _boundaryPoints[i];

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
