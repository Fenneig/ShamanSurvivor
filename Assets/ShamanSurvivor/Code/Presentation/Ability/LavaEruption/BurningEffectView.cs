using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class BurningEffectView : MonoBehaviour
    {
        [SerializeField] private Transform _visualRoot;
        [SerializeField, Min(0f)] private float _pulseSpeed = 6f;
        [SerializeField, Range(0f, 0.3f)] private float _pulseAmount = 0.08f;
        private Vector3 _baseScale;
        private float _time;
        private bool _initialized;

        public void Show(Vector3 position)
        {
            if (!_initialized)
            {
                _baseScale = _visualRoot != null ? _visualRoot.localScale : Vector3.one;
                _initialized = true;
            }
            transform.position = position;
            _time = Random.Range(0f, 6.28f);
            gameObject.SetActive(true);
            Tick(position, 0f);
        }

        public void Tick(Vector3 position, float deltaTime)
        {
            transform.position = position;
            _time += deltaTime * _pulseSpeed;
            if (_visualRoot != null)
                _visualRoot.localScale = _baseScale * (1f + Mathf.Sin(_time) * _pulseAmount);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}