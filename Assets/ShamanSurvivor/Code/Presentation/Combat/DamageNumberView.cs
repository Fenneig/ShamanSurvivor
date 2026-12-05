using TMPro;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class DamageNumberView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField, Min(0.01f)] private float _lifetime = 0.8f;
        [SerializeField] private float _riseDistance = 0.8f;
        [SerializeField] private AnimationCurve _rise = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private AnimationCurve _scale = new(new Keyframe(0f, 0.7f), new Keyframe(0.15f, 1.2f), new Keyframe(1f, 0.9f));
        [SerializeField] private AnimationCurve _alpha = new(new Keyframe(0f, 1f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));

        private Vector3 _baseScale, _origin;
        private Color _baseColor, _hitColor;
        private float _age, _horizontalDrift;
        private bool _initialized;
        private bool _fountainMode;
        private Vector2 _launchVelocity;
        private float _gravity;

        private void Initialize()
        {
            if (_initialized) return;
            _baseScale = transform.localScale;
            _baseColor = _label.color;
            _initialized = true;
        }

        public void Show(Vector3 position, float amount, float horizontalDrift,
            bool fountainMode = false, Vector2 launchVelocity = default, float gravity = 0f, Color? tint = null)
        {
            Initialize();
            _hitColor = tint ?? _baseColor;
            _origin = position;
            _horizontalDrift = horizontalDrift;
            _fountainMode = fountainMode;
            _launchVelocity = launchVelocity;
            _gravity = Mathf.Max(0f, gravity);
            _age = 0f;
            
            if (amount < 0.05f) 
                _label.SetText("<0.1");
            else if (Mathf.Abs(amount - Mathf.Round(amount)) < 0.005f)
                _label.SetText("{0:0}", amount);
            else 
                _label.SetText("{0:1}", amount);
            
            ApplyAnimation(0f);
            gameObject.SetActive(true);
        }

        public bool Tick(float deltaTime)
        {
            _age += Mathf.Max(0f, deltaTime);
            float t = Mathf.Clamp01(_age / Mathf.Max(0.01f, _lifetime));
            ApplyAnimation(t);
            return t >= 1f;
        }

        public void Hide() => 
            gameObject.SetActive(false);

        private void ApplyAnimation(float t)
        {
            if (_fountainMode)
            {
                float seconds = t * Mathf.Max(0.01f, _lifetime);
                Vector2 offset = _launchVelocity * seconds;
                offset.y -= 0.5f * _gravity * seconds * seconds;
                transform.position = _origin + new Vector3(offset.x, offset.y, 0f);
            }
            else
            {
                transform.position = _origin + new Vector3(_horizontalDrift * t, _rise.Evaluate(t) * _riseDistance, 0f);
            }
            
            transform.localScale = _baseScale * Mathf.Max(0f, _scale.Evaluate(t));
            Color color = _hitColor;
            color.a *= Mathf.Clamp01(_alpha.Evaluate(t));
            _label.color = color;
        }
    }
}
