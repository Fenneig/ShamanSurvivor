using System;
using ShamanSurvivor.Configs;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public enum EnemyProjectileEffectMode : byte { Profile, BodyOnly, OutlineOnly }

    public sealed class EnemyProjectileRenderResources : ScriptableObject
    {
        [Serializable]
        internal struct BodyResource
        {
            public Mesh Mesh;
            public Material Material;
        }

        [SerializeField] private EnemyProjectileVisualConfig _config;
        [SerializeField] private Sprite _sprite;
        [SerializeField] private Color _tint;
        [SerializeField] private bool _flipX;
        [SerializeField] private bool _flipY;
        [SerializeField] private BodyResource _profile;
        [SerializeField] private BodyResource _bodyOnly;
        [SerializeField] private BodyResource _outlineOnly;
        [SerializeField] private Material _trailMaterial;

        internal Material TrailMaterial => _trailMaterial;

        internal bool Matches(EnemyProjectileVisualConfig config, SpriteRenderer source)
            => source != null && _config == config && _sprite == source.sprite &&
               _tint.Equals(source.color) && _flipX == source.flipX && _flipY == source.flipY;

        internal bool TryGetBody(EnemyProjectileEffectMode mode, out BodyResource resource)
        {
            resource = mode switch
            {
                EnemyProjectileEffectMode.BodyOnly => _bodyOnly,
                EnemyProjectileEffectMode.OutlineOnly => _outlineOnly,
                _ => _profile
            };
            return resource.Mesh != null && resource.Material != null;
        }

#if UNITY_EDITOR
        internal void Initialize(EnemyProjectileVisualConfig config, SpriteRenderer source,
            BodyResource profile, BodyResource bodyOnly, BodyResource outlineOnly, Material trailMaterial)
        {
            _config = config;
            _sprite = source.sprite;
            _tint = source.color;
            _flipX = source.flipX;
            _flipY = source.flipY;
            _profile = profile;
            _bodyOnly = bodyOnly;
            _outlineOnly = outlineOnly;
            _trailMaterial = trailMaterial;
        }
#endif
    }
}
