using UnityEngine;
namespace ShamanSurvivor.Presentation
{
    public sealed class EarthStatusEffectView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _cracks, _flash, _shockwave, _breakFlash;
        [SerializeField] private ParticleSystem[] _applyParticles, _breakParticles;
        private float _age, _tail, _size;
        private bool _ending;
        public bool Finished => _ending && _tail >= 0.65f;
        public void Show(Vector3 position, float size, bool split)
        {
            _age = _tail = 0; _size = size; _ending = split;
            transform.position = position; transform.localScale = Vector3.one;
            gameObject.SetActive(true); Play(_applyParticles); Render();
        }
        public void Follow(Vector3 position) => transform.position = position;
        public void End() { if (_ending) return; _ending = true; _tail = 0; Play(_breakParticles); }
        public void Tick(float dt) { _age += dt; if (_ending) _tail += dt; Pause(_applyParticles, dt == 0); Pause(_breakParticles, dt == 0); Render(); }
        private void Render()
        {
            Draw(_cracks, _size * 2f, 0.65f * (1f - Mathf.Clamp01(_tail / 0.45f)));
            Draw(_flash, _size * 1.2f, 1f - Mathf.Clamp01(_age / 0.15f));
            Draw(_shockwave, _size * Mathf.Lerp(0.4f, 2.5f, Mathf.Clamp01(_age / 0.25f)), 1f - Mathf.Clamp01(_age / 0.25f));
            Draw(_breakFlash, _size * 1.2f, _ending ? 1f - Mathf.Clamp01(_tail / 0.2f) : 0f);
        }
        private static void Draw(SpriteRenderer r, float diameter, float alpha)
        {
            if (!r || !r.sprite) return;
            r.enabled = alpha > 0; var c = r.color; c.a = alpha; r.color = c;
            var b = r.sprite.bounds.size; r.transform.localScale = new Vector3(diameter / b.x, diameter / b.y, 1);
        }
        private static void Play(ParticleSystem[] systems) { if (systems == null) return; foreach (var p in systems) if (p) p.Play(true); }
        private static void Pause(ParticleSystem[] systems, bool paused) { if (systems == null) return; foreach (var p in systems) if (p) { if (paused && p.isPlaying) p.Pause(true); else if (!paused && p.isPaused) p.Play(true); } }
        private static void Clear(ParticleSystem[] systems) { if (systems == null) return; foreach (var p in systems) if (p) p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        public void Hide() { Clear(_applyParticles); Clear(_breakParticles); gameObject.SetActive(false); }
    }
}
