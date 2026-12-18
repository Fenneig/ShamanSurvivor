using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LightningImpactView : MonoBehaviour
    {
        [Header("Layers")]
        [SerializeField] private SpriteRenderer _burst;
        [SerializeField] private SpriteRenderer _glow;
        [SerializeField] private SpriteRenderer _shockwave;
        [Tooltip("Optional procedural ring, also usable without sprites.")]
        [SerializeField] private LineRenderer _ring;

        [Header("Animation")]
        [SerializeField, Min(0.01f)] private float _lifetime = 0.2f;
        [SerializeField] private AnimationCurve _scale = new(
            new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1f), new Keyframe(1f, 1f));
        [SerializeField] private AnimationCurve _alpha = new(
            new Keyframe(0f, 1f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f));
        [SerializeField, Min(0.01f)] private float _glowScale = 1.1f;
        [SerializeField, Range(8, 64)] private int _ringPoints = 24;
        [SerializeField, Min(0.001f)] private float _ringWidth = 0.06f;
        [SerializeField] private Color _ringColor = new(0.74f, 0.65f, 1f, 1f);

        private Color _burstColor;
        private Color _glowColor;
        private Color _shockwaveColor;
        private bool _initialized;
        private float _radius;
        private float _elapsed;

        public bool IsAlive => _elapsed < Mathf.Max(0.01f, _lifetime);

        public void Play(Vector3 position, float radius)
        {
            Initialize();
            transform.position = position;
            transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            _radius = Mathf.Max(0.01f, radius);
            _elapsed = 0f;
            gameObject.SetActive(true);
            Render(0f);
        }

        public void Tick(float deltaTime)
        {
            _elapsed += Mathf.Max(0f, deltaTime);
            Render(Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _lifetime)));
        }

        public void Hide() => gameObject.SetActive(false);

        private void Initialize()
        {
            if (_initialized)
                return;
            _burstColor = GetColor(_burst);
            _glowColor = GetColor(_glow);
            _shockwaveColor = GetColor(_shockwave);
            if (_ring != null)
            {
                _ring.useWorldSpace = false;
                _ring.loop = true;
                _ring.positionCount = Mathf.Clamp(_ringPoints, 8, 64);
            }
            _initialized = true;
        }

        private void Render(float t)
        {
            float diameter = _radius * 2f;
            float alpha = Mathf.Clamp01(_alpha.Evaluate(t));
            float burstDiameter = diameter * Mathf.Max(0f, _scale.Evaluate(t));
            float waveDiameter = diameter * Mathf.Lerp(0.25f, 1f, t);
            SetLayer(_burst, burstDiameter, _burstColor, alpha);
            SetLayer(_glow, burstDiameter * _glowScale, _glowColor, alpha * alpha);
            SetLayer(_shockwave, waveDiameter, _shockwaveColor, 1f - t);
            RenderRing(waveDiameter * 0.5f, 1f - t);
        }

        private void RenderRing(float radius, float alpha)
        {
            if (_ring == null)
                return;
            Color color = _ringColor;
            color.a *= Mathf.Clamp01(alpha);
            _ring.startColor = color;
            _ring.endColor = color;
            _ring.startWidth = _ringWidth;
            _ring.endWidth = _ringWidth;
            for (int i = 0; i < _ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / _ring.positionCount;
                float r = radius * (1f + 0.05f * Mathf.Sin(i * 2.4f));
                _ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f));
            }
        }

        private static Color GetColor(SpriteRenderer renderer)
        {
            return renderer != null ? renderer.color : Color.white;
        }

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
