using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class DeepPressureEffectView : MonoBehaviour
    {
        [Header("Layers")]
        [SerializeField] private SpriteRenderer _pressureSurface;
        [SerializeField] private SpriteRenderer[] _pressureRings = new SpriteRenderer[4];
        [SerializeField, Min(0.01f)] private float _pressureRingScale = 1.6f;
        [SerializeField] private int[] _stageThresholds = { 1, 3, 5, 8 };
        [SerializeField] private float[] _stageOpacity = { 0.35f, 0.55f, 0.75f, 1f };
        [Header("Compression")]
        [SerializeField, Min(0.01f)] private float _compressionDuration = 0.2f;
        [SerializeField] private AnimationCurve _compressionScaleCurve = new(
            new Keyframe(0f, 1f), new Keyframe(0.35f, 0.7f), new Keyframe(1f, 1f));
        [Header("Particles")]
        [SerializeField] private bool _impactEnabled = true;
        [SerializeField] private ParticleSystem _impactParticles;
        [SerializeField, Min(0)] private int _impactCount = 4;
        [SerializeField] private bool _bubblesEnabled;
        [SerializeField] private ParticleSystem _bubbleParticles;

        private Color[] _ringColors;
        private Color _surfaceColor;
        private int _lastTicks;
        private float _compressionElapsed;

        public void Begin(Vector3 position)
        {
            CacheColors();
            transform.position = position;
            _lastTicks = 0;
            _compressionElapsed = _compressionDuration;
            gameObject.SetActive(true);
            StopParticles(_impactParticles);
            StopParticles(_bubbleParticles);
            if (_bubblesEnabled && _bubbleParticles != null)
            {
                _bubbleParticles.Play(true);
                _bubbleParticles.Pause(true);
            }
        }

        public void Render(Vector3 position, float targetRadius, int ticks, float dt)
        {
            transform.position = position;
            if (ticks != _lastTicks)
            {
                if (ticks > _lastTicks)
                    BeginCompression();
                else
                    _compressionElapsed = _compressionDuration;
                _lastTicks = ticks;
            }
            int stage = GetStage(ticks);
            float opacity = GetOpacity(stage);
            float compression = GetCompressionScale();
            float diameter = targetRadius * 2f * _pressureRingScale;
            RenderLayer(_pressureSurface, stage > 0, diameter, _surfaceColor, opacity * 0.65f);
            for (int i = 0; i < _pressureRings.Length; i++)
            {
                float fraction = 1f - 0.16f * i;
                RenderLayer(_pressureRings[i], i < stage, diameter * fraction * compression, _ringColors[i], opacity);
            }
            _compressionElapsed += dt;
            if (dt <= 0f) return;
            if (_impactEnabled && _impactParticles != null)
                _impactParticles.Simulate(dt, true, false, false);
            if (_bubblesEnabled && _bubbleParticles != null)
                _bubbleParticles.Simulate(dt, true, false, false);
        }

        public void Hide()
        {
            StopParticles(_impactParticles);
            StopParticles(_bubbleParticles);
            gameObject.SetActive(false);
        }

        private void CacheColors()
        {
            if (_ringColors != null) return;
            _ringColors = new Color[_pressureRings.Length];
            for (int i = 0; i < _pressureRings.Length; i++)
                _ringColors[i] = _pressureRings[i] != null ? _pressureRings[i].color : Color.white;
            _surfaceColor = _pressureSurface != null ? _pressureSurface.color : Color.white;
        }

        private void BeginCompression()
        {
            _compressionElapsed = 0f;
            if (!_impactEnabled || _impactParticles == null || _impactCount == 0) return;
            _impactParticles.Emit(_impactCount);
            _impactParticles.Pause(true);
        }

        private int GetStage(int ticks)
        {
            int stage = 0;
            int count = Mathf.Min(4, _stageThresholds.Length);
            for (int i = 0; i < count; i++)
                if (ticks >= Mathf.Max(1, _stageThresholds[i])) stage = i + 1;
            return stage;
        }

        private float GetOpacity(int stage)
        {
            if (stage == 0 || _stageOpacity.Length == 0) return 0f;
            return Mathf.Clamp01(_stageOpacity[Mathf.Min(stage - 1, _stageOpacity.Length - 1)]);
        }

        private float GetCompressionScale()
        {
            if (_compressionElapsed >= _compressionDuration) return 1f;
            float phase = Mathf.Clamp01(_compressionElapsed / Mathf.Max(0.01f, _compressionDuration));
            return Mathf.Max(0.01f, _compressionScaleCurve.Evaluate(phase));
        }

        private static void RenderLayer(SpriteRenderer renderer, bool visible, float diameter, Color color, float opacity)
        {
            if (renderer == null) return;
            renderer.enabled = visible && renderer.sprite != null;
            if (!renderer.enabled) return;
            TidalAuraSpriteUtility.SetDiameter(renderer, diameter);
            color.a *= opacity;
            renderer.color = color;
        }

        private static void StopParticles(ParticleSystem particles)
        {
            if (particles != null)
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
