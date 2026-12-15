using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LavaImpactView : MonoBehaviour
    {
        [Header("Layers")]
        [SerializeField] private SpriteRenderer _burst;
        [SerializeField] private SpriteRenderer _glow;
        [SerializeField] private SpriteRenderer _sparks;
        [SerializeField] private SpriteRenderer _shockwave;

        [Header("Timing")]
        [SerializeField, Min(0.01f)] private float _lifetime = 0.25f;
        [SerializeField] private AnimationCurve _burstScale = new(
            new Keyframe(0f, 0.45f), new Keyframe(0.25f, 0.9f), new Keyframe(1f, 1f));
        [SerializeField] private AnimationCurve _burstAlpha = new(
            new Keyframe(0f, 1f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f));
        [SerializeField] private AnimationCurve _glowAlpha = new(
            new Keyframe(0f, 1f), new Keyframe(0.5f, 0.3f), new Keyframe(1f, 0f));
        [SerializeField] private AnimationCurve _sparksAlpha = new(
            new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f));
        [SerializeField] private AnimationCurve _shockwaveAlpha = new(
            new Keyframe(0f, 1f), new Keyframe(0.5f, 0.65f), new Keyframe(1f, 0f));

        [Header("Scale")]
        [SerializeField, Min(0.01f)] private float _glowScale = 1.1f;
        [SerializeField, Min(0.01f)] private float _sparksScale = 1f;

        [Header("Repeat Charge")]
        [SerializeField, Range(0f, 1f)] private float _chargeStartAlpha = 0.2f;
        [SerializeField, Range(0f, 0.25f)] private float _chargePulse = 0.05f;
        [SerializeField, Min(0f)] private float _chargePulseSpeed = 18f;

        [Header("Optional Burst Particles")]
        [SerializeField] private ParticleSystem _particles;
        [SerializeField, Min(0)] private int _particleCount = 12;
        [SerializeField, Min(0f)] private float _maxParticleTail = 0.25f;

        private Color _burstColor, _glowColor, _sparksColor, _shockwaveColor;
        private bool _initialized;
        private bool _charging;
        private float _diameter;
        private float _elapsed;
        private float _duration;
        private Vector3 _particleBaseScale;

        public bool IsAlive => _charging || _elapsed < _duration ||
            (_particles != null && _elapsed < _duration + _maxParticleTail && _particles.IsAlive(true));

        public void Play(Vector3 position, float radius) => Play(position, radius, false, 0f);

        public void Play(Vector3 position, float radius, bool charging, float duration)
        {
            Initialize();
            transform.position = position;
            transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            _diameter = Mathf.Max(0.01f, radius * 2f);
            _elapsed = 0f;
            _charging = charging;
            _duration = Mathf.Max(0.01f, charging ? duration : _lifetime);
            gameObject.SetActive(true);
            BeginParticles();
            Render(0f);
        }

        public void Tick(float deltaTime)
        {
            float dt = Mathf.Max(0f, deltaTime);
            _elapsed += dt;
            Render(Mathf.Clamp01(_elapsed / _duration));
            if (!_charging && _particles != null && dt > 0f)
                _particles.Simulate(dt, true, false, false);
        }

        public void Hide()
        {
            if (_particles != null)
                _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            gameObject.SetActive(false);
        }

        private void Initialize()
        {
            if (_initialized)
                return;
            _burstColor = GetColor(_burst);
            _glowColor = GetColor(_glow);
            _sparksColor = GetColor(_sparks);
            _shockwaveColor = GetColor(_shockwave);
            if (_particles != null)
                _particleBaseScale = _particles.transform.localScale;
            _initialized = true;
        }

        private void BeginParticles()
        {
            if (_particles == null)
                return;
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_charging || _particleCount <= 0)
                return;
            // Particle prefab authored for one world-unit diameter; Hierarchy scaling.
            _particles.transform.localScale = _particleBaseScale * _diameter;
            _particles.Emit(_particleCount);
            _particles.Pause(true);
        }

        private void Render(float t)
        {
            if (_charging)
            {
                RenderCharge(t);
                return;
            }
            float scale = Mathf.Max(0f, _burstScale.Evaluate(t));
            SetLayer(_burst, _diameter * scale, _burstColor, _burstAlpha.Evaluate(t));
            SetLayer(_glow, _diameter * scale * _glowScale, _glowColor, _glowAlpha.Evaluate(t));
            SetLayer(_sparks, _diameter * Mathf.Lerp(0.5f, 1.2f, t) * _sparksScale,
                _sparksColor, _sparksAlpha.Evaluate(t));
            SetLayer(_shockwave, _diameter * Mathf.Lerp(0.25f, 1f, t),
                _shockwaveColor, _shockwaveAlpha.Evaluate(t));
        }

        private void RenderCharge(float t)
        {
            float alpha = Mathf.Lerp(_chargeStartAlpha, 1f, t);
            float pulse = 1f + Mathf.Sin(_elapsed * _chargePulseSpeed) * _chargePulse * t;
            SetLayer(_burst, _diameter, _burstColor, alpha);
            SetLayer(_glow, _diameter * _glowScale * pulse, _glowColor, alpha * alpha);
            SetLayer(_sparks, _diameter, _sparksColor, 0f);
            SetLayer(_shockwave, _diameter, _shockwaveColor, 0f);
        }

        private static Color GetColor(SpriteRenderer renderer) => renderer != null ? renderer.color : Color.white;

        private static void SetLayer(SpriteRenderer renderer, float diameter, Color color, float alpha)
        {
            if (renderer == null || renderer.sprite == null)
                return;
            Vector2 size = renderer.sprite.bounds.size;
            if (size.x <= 0f || size.y <= 0f)
                return;
            renderer.transform.localScale = new Vector3(diameter / size.x, diameter / size.y, 1f);
            color.a *= Mathf.Clamp01(alpha);
            renderer.color = color;
        }
    }
}
