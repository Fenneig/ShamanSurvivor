using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    // Passive View: only renders supplied data and animates its own sprites.
    // No ECS access, no gameplay decisions.
    public sealed class LavaPoolView : MonoBehaviour
    {
        [Header("Layers")]
        [SerializeField] private SpriteRenderer _surface;
        [SerializeField] private SpriteRenderer _cracks;
        [SerializeField] private SpriteRenderer _glow;
        [SerializeField] private SpriteRenderer _debugHitbox; // Optional; disable its GameObject in prefab.

        [Header("Layer Sizes (relative to gameplay radius)")]
        [SerializeField, Min(0.01f)] private float _surfaceSize = 1f;
        [SerializeField, Min(0.01f)] private float _cracksSize = 0.92f;
        [SerializeField, Min(0.01f)] private float _glowSize = 1.1f;

        [Header("Animation")]
        [SerializeField, Min(0f)] private float _pulseFrequency = 1.25f; // Cycles per second.
        [SerializeField, Range(0f, 0.5f)] private float _glowPulseAmount = 0.08f;
        [SerializeField, Range(0f, 1f)] private float _glowOpacityVariation = 0.15f;
        [SerializeField] private float _glowRotationDegreesPerSecond = 4f;

        [Header("Fades (seconds)")]
        [SerializeField, Min(0.01f)] private float _fadeInSeconds = 0.12f;
        [SerializeField, Min(0.01f)] private float _fadeOutSeconds = 0.4f;

        private Color _surfaceBaseColor;
        private Color _cracksBaseColor;
        private Color _glowBaseColor;
        private Quaternion _glowBaseRotation;

        private float _elapsed;
        private float _glowAngle;
        private float _radius = -1f;
        private float _glowBaseDiameter;

        private void Awake()
        {
            if (_surface != null) _surfaceBaseColor = _surface.color;
            if (_cracks != null) _cracksBaseColor = _cracks.color;
            if (_glow != null)
            {
                _glowBaseColor = _glow.color;
                _glowBaseRotation = _glow.transform.localRotation;
            }
        }

        public void Activate()
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            _elapsed = 0f;
            _glowAngle = 0f;
            _radius = -1f;

            SetAlpha(_surface, _surfaceBaseColor, 1f);
            SetAlpha(_cracks, _cracksBaseColor, 1f);
            SetAlpha(_glow, _glowBaseColor, 1f);
            if (_glow != null)
                _glow.transform.localRotation = _glowBaseRotation;
        }

        public void Sync(Vector2 position, float radius, float remainingDuration,
            float deltaTime, float zPosition)
        {
            transform.position = new Vector3(position.x, position.y, zPosition);
            radius = Mathf.Max(0.01f, radius);

            if (!Mathf.Approximately(_radius, radius))
            {
                _radius = radius;
                float gameplayDiameter = radius * 2f;

                SetDiameter(_surface, gameplayDiameter * _surfaceSize);
                SetDiameter(_cracks, gameplayDiameter * _cracksSize);
                SetDiameter(_debugHitbox, gameplayDiameter); // Exact gameplay radius.
                _glowBaseDiameter = gameplayDiameter * _glowSize;
            }

            _elapsed += Mathf.Max(0f, deltaTime);
            _glowAngle = Mathf.Repeat(
                _glowAngle + _glowRotationDegreesPerSecond * deltaTime, 360f);

            float phase = _elapsed * _pulseFrequency * Mathf.PI * 2f;
            float pulse = Mathf.Sin(phase);
            float alpha = Mathf.Clamp01(_elapsed / _fadeInSeconds)
                        * Mathf.Clamp01(remainingDuration / _fadeOutSeconds);

            SetAlpha(_surface, _surfaceBaseColor, alpha);
            SetAlpha(_cracks, _cracksBaseColor, alpha);
            SetAlpha(_glow, _glowBaseColor,
                alpha * (1f - _glowOpacityVariation * (0.5f - 0.5f * pulse)));

            if (_glow != null)
            {
                SetDiameter(_glow, _glowBaseDiameter * (1f + pulse * _glowPulseAmount));
                _glow.transform.localRotation = _glowBaseRotation
                    * Quaternion.Euler(0f, 0f, _glowAngle);
            }
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private static void SetAlpha(SpriteRenderer renderer, Color baseColor, float multiplier)
        {
            if (renderer == null)
                return;

            baseColor.a *= Mathf.Clamp01(multiplier);
            renderer.color = baseColor;
        }

        private static void SetDiameter(SpriteRenderer renderer, float diameter)
        {
            if (renderer == null || renderer.sprite == null)
                return;

            Vector2 size = renderer.sprite.bounds.size;
            if (size.x <= 0f || size.y <= 0f)
                return;

            renderer.transform.localScale = new Vector3(
                diameter / size.x,
                diameter / size.y,
                1f);
        }
    }
}
