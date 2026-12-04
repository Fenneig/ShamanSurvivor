using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LightningRodView : MonoBehaviour
    {
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private SpriteRenderer _symbol;
        [SerializeField] private SpriteRenderer _glow;
        [SerializeField, Min(0f)] private float _bobAmplitude = 0.06f;
        [SerializeField, Min(0f)] private float _pulseFrequency = 1.5f;
        [SerializeField, Range(0f, 0.5f)] private float _pulseAmount = 0.1f;
        [SerializeField, Range(0f, 1f)] private float _glowAlphaVariation = 0.25f;
        private Vector3 _basePosition, _baseScale;
        private Color _glowColor;
        private float _phase;
        private bool _initialized;

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            if (_visualRoot != null)
            {
                _basePosition = _visualRoot.localPosition;
                _baseScale = _visualRoot.localScale;
            }
            if (_glow != null) _glowColor = _glow.color;
        }

        public void Show(Vector3 position, float phase)
        {
            Initialize();
            _phase = phase;
            Sync(position, 0f);
            gameObject.SetActive(true);
        }

        public void Sync(Vector3 position, float deltaTime)
        {
            transform.position = position;
            _phase = Mathf.Repeat(_phase + deltaTime * _pulseFrequency * 2f * Mathf.PI, 2f * Mathf.PI);
            float wave = Mathf.Sin(_phase);
            if (_visualRoot != null && _visualRoot != transform)
            {
                _visualRoot.localPosition = _basePosition + Vector3.up * (_bobAmplitude * wave);
                _visualRoot.localScale = _baseScale * (1f + _pulseAmount * wave);
            }
            if (_glow != null)
            {
                Color color = _glowColor;
                color.a *= 1f - _glowAlphaVariation * (0.5f - 0.5f * wave);
                _glow.color = color;
            }
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
