using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class TidalSurgeWaveView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _waveRing;
        [SerializeField] private AnimationCurve _surgeAlphaCurve = new(
            new Keyframe(0f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f));
        [Header("Splash")]
        [SerializeField] private bool _splashEnabled = true;
        [SerializeField] private ParticleSystem _splashParticles;
        [SerializeField, Min(0)] private int _splashCount = 12;
        [SerializeField, Min(0.01f)] private float _splashLifetime = 0.4f;

        private Color _ringColor;
        private bool _initialized;

        public void Begin(Vector3 center)
        {
            if (!_initialized)
            {
                _ringColor = _waveRing != null ? _waveRing.color : Color.white;
                _initialized = true;
            }
            transform.position = center;
            gameObject.SetActive(true);
            if (_splashParticles == null) return;
            _splashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!_splashEnabled || _splashCount == 0) return;
            var main = _splashParticles.main;
            main.startLifetime = _splashLifetime;
            _splashParticles.Emit(_splashCount);
            _splashParticles.Pause(true);
        }

        public void Render(Vector3 center, float radius, float maxRadius, float dt)
        {
            transform.position = center;
            if (_waveRing != null)
            {
                TidalAuraSpriteUtility.SetDiameter(_waveRing, radius * 2f);
                float progress = Mathf.Clamp01(radius / Mathf.Max(0.001f, maxRadius));
                Color color = _ringColor;
                color.a *= Mathf.Clamp01(_surgeAlphaCurve.Evaluate(progress));
                _waveRing.color = color;
                _waveRing.enabled = radius > 0f;
            }
            if (_splashParticles != null && _splashEnabled && dt > 0f)
                _splashParticles.Simulate(dt, true, false, false);
        }

        public void Hide()
        {
            if (_splashParticles != null)
                _splashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            gameObject.SetActive(false);
        }
    }
}
