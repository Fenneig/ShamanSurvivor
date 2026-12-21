using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class ProjectileView : MonoBehaviour
    {
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private SpriteRenderer _glow;
        [SerializeField] private SpriteRenderer _tail;
        [SerializeField, Min(0f)] private float _pulseSpeed = 12f;
        [SerializeField, Range(0f, 0.3f)] private float _pulseAmount = 0.08f;
        private Vector3 _baseScale;
        private Color _glowColor;
        private float _elapsed;
        private bool _initialized;

        public void Show(Vector3 position, float angle, float scale)
        {
            Initialize();
            _elapsed = 0f;
            if (TryGetComponent<WaterWaveVisual>(out var water)) water.ResetVisual();
            Render(position, angle, scale, 0f);
            gameObject.SetActive(true);
        }

        public void Render(Vector3 position, float angle, float scale, float dt)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            _elapsed += dt;
            if (_visualRoot != null)
                _visualRoot.localScale = _baseScale * scale;
            if (_glow != null)
            {
                Color color = _glowColor;
                color.a *= 1f - _pulseAmount * (0.5f + 0.5f * Mathf.Sin(_elapsed * _pulseSpeed));
                _glow.color = color;
            }
        }

        public void SetTailEnabled(bool enabled)
        {
            if (_tail != null) _tail.enabled = enabled;
        }

        public void Hide() => gameObject.SetActive(false);

        private void Initialize()
        {
            if (_initialized) return;
            if (_visualRoot != null) _baseScale = _visualRoot.localScale;
            if (_glow != null) _glowColor = _glow.color;
            _initialized = true;
        }
    }
}
