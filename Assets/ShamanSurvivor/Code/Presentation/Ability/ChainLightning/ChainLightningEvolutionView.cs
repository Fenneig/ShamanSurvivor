using ShamanSurvivor.Runtime;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class ChainLightningEvolutionView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _flash, _glow, _shockwave, _groundDischarge;
        [SerializeField] private LineRenderer _bolt;
        [SerializeField] private ParticleSystem _sparks;
        [SerializeField, Min(0.01f)] private float _flashDuration = 0.12f, _glowDuration = 0.18f;
        [SerializeField, Min(0.01f)] private float _shockwaveDuration = 0.3f, _groundDuration = 0.45f;
        [SerializeField, Min(0.01f)] private float _boltDuration = 0.15f, _boltLength = 3f, _boltWidth = 0.3f;
        [SerializeField, Min(0f)] private float _boltJitter = 0.35f;
        [SerializeField, Min(2)] private int _boltPoints = 10;
        [SerializeField, Min(0.01f)] private float _flickerInterval = 0.025f;
        [SerializeField, Min(0.01f)] private float _flashDiameter = 0.65f, _glowDiameter = 0.9f;
        [SerializeField, Min(0.01f)] private float _strikeFlashRadiusFraction = 0.45f;
        private float _delay, _age, _radius, _flicker;
        private bool _started, _paused, _initialized;
        private Color _flashColor, _glowColor, _waveColor, _groundColor, _boltStart, _boltEnd;
        private Vector3 _boltOrigin;
        public ChainLightningEffectKind Kind { get; private set; }

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            if (_flash) _flashColor = _flash.color;
            if (_glow) _glowColor = _glow.color;
            if (_shockwave) _waveColor = _shockwave.color;
            if (_groundDischarge) _groundColor = _groundDischarge.color;
            if (_bolt) { _boltStart = _bolt.startColor; _boltEnd = _bolt.endColor; }
        }
        public void Play(ChainLightningEffectKind kind, Vector3 position, float radius, float delay)
        {
            Initialize();
            Kind = kind; transform.position = position;
            _radius = Mathf.Max(0f, radius); _delay = Mathf.Max(0f, delay);
            _age = 0f; _started = false; _paused = false;
            gameObject.SetActive(true);
            ResetRenderers();
            if (_delay <= 0f) Begin();
        }
        private void Begin()
        {
            _started = true;
            if (_sparks) _sparks.Play(true);
            if (_bolt && Kind == ChainLightningEffectKind.Strike)
            {
                _boltOrigin = transform.position + new Vector3(Random.Range(-0.8f, 0.8f), _boltLength, 0f);
                _bolt.useWorldSpace = true;
                _bolt.startWidth = _boltWidth; _bolt.endWidth = _boltWidth * 0.65f;
                BuildBolt(); _flicker = _flickerInterval;
            }
            Render(0f);
        }
        public bool Tick(float dt)
        {
            if (!_started)
            {
                _delay -= dt;
                if (_delay <= 0f) Begin();
                return true;
            }
            _age += dt;
            Render(dt);
            float duration = Mathf.Max(_flashDuration, _glowDuration);
            if (Kind == ChainLightningEffectKind.Strike)
                duration = Mathf.Max(duration, Mathf.Max(_boltDuration, Mathf.Max(_shockwaveDuration, _groundDuration)));
            return _age < duration || (_sparks && _sparks.IsAlive(true));
        }
        private void Render(float dt)
        {
            bool strike = Kind == ChainLightningEffectKind.Strike;
            float diameter = 2f * _radius;
            float flashSize = strike ? diameter * _strikeFlashRadiusFraction : _flashDiameter;
            Draw(_flash, _flashColor, _flashDuration, flashSize * Mathf.Lerp(0.65f, 1f, Progress(_flashDuration)));
            Draw(_glow, _glowColor, _glowDuration, strike ? flashSize * 1.5f : _glowDiameter);
            if (!strike) return;
            Draw(_shockwave, _waveColor, _shockwaveDuration, diameter * Mathf.Lerp(0.1f, 1f, Progress(_shockwaveDuration)));
            Draw(_groundDischarge, _groundColor, _groundDuration, diameter);
            if (!_bolt) return;
            _bolt.enabled = _age < _boltDuration;
            if (!_bolt.enabled) return;
            _flicker -= dt;
            if (_flicker <= 0f) { BuildBolt(); _flicker = _flickerInterval; }
            _bolt.startColor = Fade(_boltStart, 1f - Progress(_boltDuration));
            _bolt.endColor = Fade(_boltEnd, 1f - Progress(_boltDuration));
        }
        private float Progress(float duration) => Mathf.Clamp01(_age / Mathf.Max(0.01f, duration));
        private static Color Fade(Color color, float alpha) { color.a *= alpha; return color; }
        private void Draw(SpriteRenderer sprite, Color color, float duration, float diameter)
        {
            if (!sprite) return;
            sprite.enabled = _age < duration;
            if (!sprite.enabled || !sprite.sprite) return;
            sprite.color = Fade(color, 1f - Progress(duration));
            var size = sprite.sprite.bounds.size;
            sprite.transform.localScale = new Vector3(diameter / Mathf.Max(0.001f,size.x), diameter / Mathf.Max(0.001f,size.y), 1f);
        }
        private void BuildBolt()
        {
            int count = Mathf.Max(2, _boltPoints);
            _bolt.positionCount = count;
            Vector3 end = transform.position;
            Vector3 direction = (end - _boltOrigin).normalized;
            Vector3 side = new Vector3(-direction.y, direction.x, 0f);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float offset = i == 0 || i == count - 1 ? 0f : Random.Range(-_boltJitter,_boltJitter) * Mathf.Sin(t * Mathf.PI);
                _bolt.SetPosition(i, Vector3.Lerp(_boltOrigin,end,t) + side * offset);
            }
        }
        public void SetPaused(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            if (!_sparks || !_started) return;
            if (paused) _sparks.Pause(true);
            else if (_sparks.isPaused) _sparks.Play(true);
        }
        private void ResetRenderers()
        {
            if (_flash) _flash.enabled = false;
            if (_glow) _glow.enabled = false;
            if (_shockwave) _shockwave.enabled = false;
            if (_groundDischarge) _groundDischarge.enabled = false;
            if (_bolt) _bolt.enabled = false;
            if (_sparks) _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        public void Hide()
        {
            Initialize(); ResetRenderers(); gameObject.SetActive(false);
        }
    }
}
