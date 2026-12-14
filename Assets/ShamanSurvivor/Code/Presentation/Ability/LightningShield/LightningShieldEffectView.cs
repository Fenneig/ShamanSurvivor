using ShamanSurvivor.Runtime;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class LightningShieldEffectView : MonoBehaviour
    {
        [SerializeField] private LineRenderer _line;
        [Header("Discharge")]
        [SerializeField, Min(0.01f)] private float _dischargeLifetime = 0.14f;
        [SerializeField, Min(0.001f)] private float _dischargeWidth = 0.09f;
        [SerializeField, Min(0f)] private float _jitter = 0.12f;
        [SerializeField, Range(3, 32)] private int _boltPoints = 8;
        [SerializeField] private Color _dischargeColor = new(0.65f, 0.85f, 1f, 1f);
        [Header("Overload")]
        [SerializeField, Min(0.01f)] private float _overloadLifetime = 0.25f;
        [SerializeField, Min(0.001f)] private float _overloadWidth = 0.12f;
        [SerializeField, Range(8, 64)] private int _ringPoints = 32;
        [SerializeField] private Color _overloadColor = new(1f, 0.85f, 0.55f, 1f);
        [SerializeField] private AnimationCurve _alpha = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        [SerializeField, Min(0.01f)] private float _flickerInterval = 0.035f;

        private LightningShieldVisualEvent _event;
        private float _age, _lifetime, _z, _width;
        private int _lastFrame;
        private Color _color;

        public bool IsAlive => _age < _lifetime;

        public void Play(LightningShieldVisualEvent visualEvent, float z)
        {
            _event = visualEvent;
            _z = z;
            _age = 0f;
            _lastFrame = -1;
            bool ring = visualEvent.Kind == LightningShieldVisualKind.Overload;
            _lifetime = Mathf.Max(0.01f, ring ? _overloadLifetime : _dischargeLifetime);
            _width = ring ? _overloadWidth : _dischargeWidth;
            _color = ring ? _overloadColor : _dischargeColor;
            gameObject.SetActive(true);
            _line.useWorldSpace = true;
            _line.loop = ring;
            _line.positionCount = ring ? Mathf.Max(8, _ringPoints) : Mathf.Max(3, _boltPoints);
            Tick(0f);
        }

        public void Tick(float dt)
        {
            _age += dt;
            float phase = Mathf.Clamp01(_age / _lifetime);
            Color color = _color;
            color.a *= Mathf.Clamp01(_alpha.Evaluate(phase));
            _line.startColor = _line.endColor = color;
            _line.startWidth = _line.endWidth = _width * Mathf.Lerp(1f, 0.3f, phase);
            int frame = Mathf.FloorToInt(_age / Mathf.Max(0.01f, _flickerInterval));
            if (frame == _lastFrame || (_event.Kind == LightningShieldVisualKind.Overload && _lastFrame >= 0))
                return;

            _lastFrame = frame;
            if (_event.Kind == LightningShieldVisualKind.Overload)
                DrawRing();
            else
                DrawBolt();
        }

        public void Hide() => gameObject.SetActive(false);

        private void DrawRing()
        {
            Vector3 center = new(_event.From.x, _event.From.y, _z);
            for (int i = 0; i < _line.positionCount; i++)
            {
                float angle = 2f * Mathf.PI * i / _line.positionCount;
                Vector3 direction = new(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                _line.SetPosition(i, center + direction * _event.Radius);
            }
        }

        private void DrawBolt()
        {
            Vector3 from = new(_event.From.x, _event.From.y, _z);
            Vector3 to = new(_event.To.x, _event.To.y, _z);
            Vector3 direction = (to - from).normalized;
            Vector3 normal = new(-direction.y, direction.x, 0f);
            float amplitude = Mathf.Min(_jitter, Vector3.Distance(from, to) * 0.2f);
            for (int i = 0; i < _line.positionCount; i++)
            {
                float t = (float)i / (_line.positionCount - 1);
                float offset = (i == 0 || i == _line.positionCount - 1) ? 0f : Random.Range(-amplitude, amplitude);
                _line.SetPosition(i, Vector3.Lerp(from, to, t) + normal * offset);
            }
        }
    }
}
