using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class StalagmiteView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _body, _shadow, _cracks, _flash, _ring;
        [SerializeField] private Sprite[] _bodies;
        [SerializeField] private ParticleSystem _appearParticles, _breakParticles;
        private float _diameter, _scale, _height, _breakHeight;
        private bool _paused;
        public bool HasLiveBreakParticles => _breakParticles != null && _breakParticles.IsAlive(true);

        public void Show(Vector3 position, float angle, float width, float thickness, int seed, float rise, float visualScale)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
            _diameter = Mathf.Min(width, thickness);
            _scale = Mathf.Clamp(visualScale, .85f, 1.15f);
            if (_body != null && _bodies != null && _bodies.Length > 0)
                _body.sprite = _bodies[(int)((uint)seed % (uint)_bodies.Length)];
            gameObject.SetActive(true); _paused = false;
            Stop(_appearParticles); Stop(_breakParticles);
            SetRise(rise);
            if (rise < 1f && _appearParticles != null) _appearParticles.Play(true);
        }
        public void SetRise(float progress)
        {
            float t = Mathf.Clamp01(progress);
            _height = Mathf.Lerp(.15f, 1f, Mathf.SmoothStep(0, 1, t));
            DrawBody(_height, 1f);
            EarthquakeEvolutionView.Draw(_flash, _diameter * 2f, 1f-t);
            EarthquakeEvolutionView.Draw(_ring, _diameter * Mathf.Lerp(.5f, 2.5f, t), 1f-t);
        }
        public void BeginBreak()
        {
            _breakHeight = _height;
            Stop(_appearParticles);
            if (_breakParticles != null) _breakParticles.Play(true);
        }
        public void SetBreak(float progress)
        {
            float t = Mathf.Clamp01(progress);
            DrawBody(_breakHeight * (1f-t), 1f-t);
            EarthquakeEvolutionView.Draw(_flash, _diameter, 0);
            EarthquakeEvolutionView.Draw(_ring, _diameter, 0);
        }
        private void DrawBody(float height, float alpha)
        {
            EarthquakeEvolutionView.Draw(_body, _diameter * _scale * Mathf.Max(.01f,height), alpha);
            EarthquakeEvolutionView.Draw(_shadow, _diameter * 1.2f, alpha * .7f);
            EarthquakeEvolutionView.Draw(_cracks, _diameter * 1.6f, alpha * .8f);
        }
        public void SetPaused(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            Pause(_appearParticles, paused); Pause(_breakParticles, paused);
        }
        private static void Pause(ParticleSystem ps, bool paused)
        {
            if (ps == null) return;
            if (paused && ps.isPlaying) ps.Pause(true);
            else if (!paused && ps.isPaused) ps.Play(true);
        }
        private static void Stop(ParticleSystem ps) { if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        public void Hide() { Stop(_appearParticles); Stop(_breakParticles); gameObject.SetActive(false); }
    }
}
