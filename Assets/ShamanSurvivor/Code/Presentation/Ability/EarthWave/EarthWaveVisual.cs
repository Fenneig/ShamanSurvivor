using ShamanSurvivor.Runtime;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [DisallowMultipleComponent]
    public sealed class EarthWaveVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private SpriteRenderer _core;
        [Header("Size Correction")]
        [SerializeField, Min(0.01f)] private float _widthMultiplier = 1f;
        [SerializeField, Min(0.01f)] private float _depthMultiplier = 1f;
        private Vector2 _baseSize;
        private bool _initialized;

        public void Render(EarthWave wave, float sizeMultiplier)
        {
            if (!TryInitialize()) return;
            float width = wave.HalfWidth * 2f * sizeMultiplier;
            float depth = wave.HalfDepth * 2f * sizeMultiplier;
            _visualRoot.localScale = new Vector3(
                depth / _baseSize.x * _depthMultiplier,
                width / _baseSize.y * _widthMultiplier, 1f);
        }

        private bool TryInitialize()
        {
            if (_initialized) return true;
            if (_visualRoot == null || _core == null || _core.sprite == null)
                return false;
            Vector3 spriteSize = _core.sprite.bounds.size;
            Vector3 coreScale = _core.transform.localScale;
            _baseSize = new Vector2(
                Mathf.Max(0.0001f, spriteSize.x * Mathf.Abs(coreScale.x)),
                Mathf.Max(0.0001f, spriteSize.y * Mathf.Abs(coreScale.y)));
            _initialized = true;
            return true;
        }
    }
}
