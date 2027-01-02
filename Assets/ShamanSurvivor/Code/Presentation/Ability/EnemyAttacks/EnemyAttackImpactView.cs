using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    [DisallowMultipleComponent]
    public sealed class EnemyAttackImpactView : MonoBehaviour
    {
        [SerializeField] private bool _scaleWithRadius = true;
        [SerializeField, Min(0.01f)] private float _referenceDiameter = 1f;
        [SerializeField] private Animator _animator;
        [SerializeField] private ParticleSystem[] _particleRoots;

        private Vector3 _baseScale;
        private bool _initialized;

        public void Play(Vector3 position, float radius)
        {
            if (!_initialized)
            {
                _baseScale = transform.localScale;
                _initialized = true;
            }
            transform.position = position;
            gameObject.SetActive(true);
            if (_animator != null)
            {
                _animator.speed = 1f;
                _animator.Rebind();
                _animator.Update(0f);
                _animator.speed = 0f;
            }
            transform.position = position;
            transform.localScale = _scaleWithRadius
                ? _baseScale * (radius * 2f / Mathf.Max(0.01f, _referenceDiameter)) : _baseScale;
            if (_particleRoots == null) return;
            foreach (var particles in _particleRoots)
            {
                if (particles == null) continue;
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.Play(true);
                particles.Pause(true);
            }
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (_animator != null)
            {
                _animator.speed = 1f;
                _animator.Update(dt);
                _animator.speed = 0f;
            }
            if (_particleRoots == null) return;
            foreach (var particles in _particleRoots)
            {
                if (particles == null) continue;
                particles.Simulate(dt, true, false, false);
            }
        }

        public void Hide()
        {
            if (_animator != null) _animator.speed = 0f;
            if (_particleRoots != null)
                foreach (var particles in _particleRoots)
                    if (particles != null)
                        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            gameObject.SetActive(false);
        }
    }
}
