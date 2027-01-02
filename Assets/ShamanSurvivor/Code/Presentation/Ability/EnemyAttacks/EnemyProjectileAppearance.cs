using ShamanSurvivor.Configs;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [DisallowMultipleComponent]
    public sealed class EnemyProjectileAppearance : MonoBehaviour
    {
        [SerializeField] private EnemyProjectileVisualConfig _config;
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private MeshFilter _bodyFilter;
        [SerializeField] private MeshRenderer _bodyMesh;
        [SerializeField] private Renderer _trail;
        [SerializeField] private bool _useProfileTrailMaterial = true;
        [SerializeField] private EnemyProjectileRenderResources _resources;

        private EnemyProjectileEffectMode _mode;
        private bool _configured;
        private bool _attempted;
        private bool _trailEnabled;

        internal bool Configure(EnemyProjectileEffectMode mode)
        {
            if (_attempted && mode == _mode) return _configured;
            _attempted = true;
            _mode = mode;
            _configured = false;
            _trailEnabled = false;
            HideTrail();

            if (!HasValidRenderers() || _config == null || _resources == null ||
                !_resources.Matches(_config, _body) || !_resources.TryGetBody(mode, out var resource))
            {
                if (_bodyMesh != null) _bodyMesh.enabled = false;
                if (_body != null) _body.enabled = true;
                Debug.LogError("EnemyProjectileAppearance requires prefab renderers and baked visual resources matching the profile and sprite.", this);
                return false;
            }

            _bodyFilter.sharedMesh = resource.Mesh;
            _bodyMesh.sharedMaterial = resource.Material;
            _body.enabled = false;
            _bodyMesh.enabled = true;
            _trailEnabled = _trail != null && mode == EnemyProjectileEffectMode.Profile && _config.TrailEnabled;
            _configured = true;
            return true;
        }

        internal void RenderTrail(float travelled, bool show)
        {
            if (_trail != null)
                _trail.enabled = _configured && _trailEnabled && show && travelled > 0.001f;
        }

        internal void HideTrail()
        {
            if (_trail != null) _trail.enabled = false;
        }

        private bool HasValidRenderers()
            => _body != null && _bodyFilter != null && _bodyMesh != null &&
               _bodyFilter.gameObject == _bodyMesh.gameObject && _trail != _body && _trail != _bodyMesh;

#if UNITY_EDITOR
        [ContextMenu("Bake Visual Resources")]
        private void BakeVisualResources()
        {
            if (Application.isPlaying) return;
            if (!HasValidRenderers() || _config == null || _config.SpriteShader == null || _body.sprite == null)
            {
                Debug.LogError("Assign Config, Body, Body Filter and Body Mesh. Trail must be a separate renderer.", this);
                return;
            }
            if (!EnemyProjectileResourceBaker.TryBake(_config, _body, out var resources)) return;
            UnityEditor.Undo.RecordObject(this, "Assign projectile visual resources");
            _resources = resources;
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
            ApplyPrefabPreview();
        }

        [ContextMenu("Apply Profile Preview")]
        private void ApplyPrefabPreview()
        {
            if (Application.isPlaying || !HasValidRenderers() || _config == null || _resources == null ||
                !_resources.Matches(_config, _body) || !_resources.TryGetBody(EnemyProjectileEffectMode.Profile, out var resource))
                return;

            int layerId = ResolveLayer(_config.SortingLayer);
            UnityEditor.Undo.RecordObject(_body, "Preview projectile body");
            UnityEditor.Undo.RecordObject(_bodyFilter, "Preview projectile mesh");
            UnityEditor.Undo.RecordObject(_bodyMesh, "Preview projectile material");
            _body.enabled = false;
            _bodyFilter.sharedMesh = resource.Mesh;
            _bodyMesh.sharedMaterial = resource.Material;
            _bodyMesh.sortingLayerID = layerId;
            _bodyMesh.sortingOrder = _config.SortingOrder;
            _bodyMesh.enabled = true;
            MarkChanged(_body);
            MarkChanged(_bodyFilter);
            MarkChanged(_bodyMesh);

            if (_trail == null) return;
            UnityEditor.Undo.RecordObject(_trail, "Preview projectile trail");
            if (_useProfileTrailMaterial)
                _trail.sharedMaterial = _resources.TrailMaterial;
            _trail.sortingLayerID = layerId;
            _trail.sortingOrder = Mathf.Max(short.MinValue, _config.SortingOrder - 1);
            _trail.enabled = _config.TrailEnabled;
            MarkChanged(_trail);
        }

        private static void MarkChanged(Object target)
        {
            UnityEditor.EditorUtility.SetDirty(target);
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        private static int ResolveLayer(string name)
        {
            int id = string.IsNullOrEmpty(name) ? 0 : SortingLayer.NameToID(name);
            return id != 0 || name == "Default" ? id : SortingLayer.NameToID("VFX_Above");
        }
#endif
    }
}
