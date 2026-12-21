using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class WaterWhirlpoolView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _base, _streams, _foam, _center, _glow, _splash;
        [SerializeField] private float _baseSpeed = 60, _streamsSpeed = 120, _foamSpeed = 180, _centerSpeed = 90;
        private float _age;

        public void Show(Vector3 position, float radius)
        {
            transform.position = position;
            transform.localScale = Vector3.one * (radius * 2f / 4.77f);
            _age = 0;
            gameObject.SetActive(true);
            Render(0);
        }

        public void Render(float dt)
        {
            _age += dt;
            Rotate(_base, _baseSpeed);
            Rotate(_streams, _streamsSpeed);
            Rotate(_foam, _foamSpeed);
            Rotate(_center, _centerSpeed);
            
            if (_splash == null) 
                return;
            
            float t = Mathf.Clamp01(_age / .3f);
            _splash.enabled = t < 1;
            _splash.color = new Color(1, 1, 1, 1 - t);
            _splash.transform.localScale = Vector3.one * Mathf.Lerp(.6f, 1.15f, t);
        }

        private void Rotate(SpriteRenderer layer, float speed)
        {
            if (layer != null)
                layer.transform.localRotation = Quaternion.Euler(0, 0, _age * speed);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}