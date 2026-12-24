using ShamanSurvivor.Runtime;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class EarthquakeEvolutionView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _core, _glow, _cracks, _seismicRing;
        [SerializeField] private ParticleSystem _dust;
        [SerializeField] private WanderingRiftTrailView _trail;
        private uint _tick;
        private float _pulse = 1f;
        private bool _initialized;

        public void Sync(in EarthquakeZone zone, float fade, float dt)
        {
            if (!_initialized)
            {
                _initialized = true;
                _tick = zone.VisualTick;
                if (_dust != null) _dust.Play();
            }
            if (_tick != zone.VisualTick) { _tick = zone.VisualTick; _pulse = 0f; }
            else _pulse = Mathf.Min(1f, _pulse + dt / Mathf.Max(.01f, zone.TickInterval));
            float diameter = zone.Radius * 2f;
            float phase = 1f - Mathf.Clamp01(zone.TickTimer / Mathf.Max(.01f, zone.TickInterval));
            Draw(_core, diameter * .45f, fade * .8f);
            Draw(_glow, diameter * (zone.IsEpicenter ? .65f : 1f), fade * (.35f + .25f * (1f-phase)));
            Draw(_cracks, diameter, fade * (.55f + .3f * (1f-phase)));
            Draw(_seismicRing, diameter * Mathf.Lerp(.15f, 1f, _pulse), fade * (1f-_pulse));
            if (_dust != null) { if (dt <= 0f) _dust.Pause(); else if (_dust.isPaused) _dust.Play(); }
            if (_trail != null) _trail.Sync(transform.position, diameter, dt);
        }

        internal static void Draw(SpriteRenderer renderer, float diameter, float alpha)
        {
            if (renderer == null || renderer.sprite == null) return;
            Vector3 size = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(diameter / size.x, diameter / size.y, 1f);
            renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }

        public void ResetView()
        {
            _initialized = false;
            _pulse = 1f;
            if (_dust != null) _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_trail != null) _trail.ResetView();
        }
    }
}
