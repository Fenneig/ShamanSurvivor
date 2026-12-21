using ShamanSurvivor.Runtime;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class WaterWaveVisual : MonoBehaviour
    {
        [SerializeField] private Transform _waveRoot;
        [SerializeField] private SpriteRenderer _core;
        [SerializeField] private Sprite _returnSprite;
        [SerializeField] private SpriteRenderer _turnSplash;
        [SerializeField] private Transform _upperSegment, _lowerSegment;
        [SerializeField] private Transform _apex;
        [SerializeField] private float _turnDuration = .25f;
        private Sprite _original;
        private bool _initialized, _returning;
        private float _turnAge;

        public void ResetVisual()
        {
            if (!_initialized)
            {
                if (_core != null)
                    _original = _core.sprite; _initialized = true;
            }
           
            if (_core != null)
                _core.sprite = _original;
            
            _returning = false;
            _turnAge = _turnDuration;
            
            if (_turnSplash != null) 
                _turnSplash.enabled = false;
        }

        public void Render(WaterWave wave, WaterWaveEvolutionState phase, float size, float dt)
        {
            float depth = Mathf.Max(.01f, wave.HalfDepth * size * 2f);
            
            if (_upperSegment != null && _lowerSegment != null)
            {
                float width = phase.SplitHalfWidth;
                float slope = WaterWaveSplitUtility.Slope(phase.Settings.SplitOpeningAngle);
                Vector2 upper = new(-width * slope, width);
                Vector2 lower = new(-width * slope, -width);
                SetSegment(_upperSegment, upper, depth, true);
                SetSegment(_lowerSegment, lower, depth, false);
                SetDecoration(_apex, Vector2.zero, depth);
            }
            else if (_waveRoot != null)
                _waveRoot.localScale = new Vector3(depth / 2.56f, wave.HalfWidth * size * 2f / 5.12f, 1f);
            
            if (phase.Returning && !_returning)
            {
                if (_core != null && _returnSprite != null)
                    _core.sprite = _returnSprite;
                
                _turnAge = 0f;
            }
            
            _returning = phase.Returning;
            
            if (_turnSplash == null) 
                return;
            
            _turnAge += dt;
            float t = Mathf.Clamp01(_turnAge / Mathf.Max(.01f, _turnDuration));
            _turnSplash.enabled = t < 1f;
            _turnSplash.color = new Color(1, 1, 1, 1-t);
            _turnSplash.transform.localScale = Vector3.one * (depth / 2.56f) * Mathf.Lerp(.7f, 1.5f, t);
        }

        private static void SetSegment(Transform segment, Vector2 end, float depth, bool flip)
        {
            segment.localPosition = end * .5f;
            segment.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-end.y, -end.x) * Mathf.Rad2Deg);
            segment.localScale = new Vector3(end.magnitude / 5.12f, depth / 1.28f * (flip ? 1f : -1f), 1);
        }

        private static void SetDecoration(Transform item, Vector2 position, float depth)
        {
            if (item == null) return;
            item.localPosition = position;
            item.localScale = Vector3.one * (depth / 1.28f);
        }
    }
}
