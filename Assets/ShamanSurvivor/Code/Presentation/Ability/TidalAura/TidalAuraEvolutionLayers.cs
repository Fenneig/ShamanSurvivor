using ShamanSurvivor.Runtime;
using ShamanSurvivor.Shared;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class TidalAuraEvolutionLayers : MonoBehaviour
    {
        [Header("Ocean Storm")]
        [SerializeField] private SpriteRenderer _innerSurface;
        [SerializeField] private SpriteRenderer _outerSurface;
        [SerializeField] private SpriteRenderer _foam;
        [SerializeField] private float _innerRotationSpeed = 12f;
        [SerializeField] private float _outerRotationSpeed = -8f;
        [SerializeField, Range(0, 1)] private float _innerOpacity = 0.9f;
        [SerializeField, Range(0, 1)] private float _outerOpacity = 0.4f;
        [SerializeField, Range(0, 1)] private float _foamOpacity = 0.65f;
        [SerializeField] private float _foamRotationSpeed = 5f;
        [Header("Tidal Surge")]
        [SerializeField] private SpriteRenderer _chargeRing;
        [SerializeField] private bool _chargeEnabled = true;
        [SerializeField, Min(0)] private float _chargeIntensity = 0.5f;
        [SerializeField, Range(0, 1)] private float _chargeOpacity = 0.8f;

        private SpriteRenderer _baseSurface;
        private Color _baseColor;
        private Color _chargeColor;
        private Color _innerColor;
        private Color _outerColor;
        private Color _foamColor;
        private bool _initialized;

        public void Render(TidalAuraVisualState state, SpriteRenderer baseSurface, float dt)
        {
            if (!_initialized)
                Initialize(baseSurface);

            bool storm = state.Evolution == EvolutionId.TidalAura_OceanStorm;
            bool surge = state.Evolution == EvolutionId.TidalAura_TidalWave;
            if (_baseSurface != null)
            {
                _baseSurface.enabled = !storm || _innerSurface == null || _innerSurface.sprite == null;
                _baseSurface.color = _baseColor;
            }
            RenderLayer(_innerSurface, storm, state.InnerRadius, _innerColor, _innerOpacity, _innerRotationSpeed, dt);
            RenderLayer(_outerSurface, storm, state.OuterRadius, _outerColor, _outerOpacity, _outerRotationSpeed, dt);
            RenderLayer(_foam, storm, state.OuterRadius, _foamColor, _foamOpacity, _foamRotationSpeed, dt);
            RenderCharge(state, surge);
        }

        private void Initialize(SpriteRenderer baseSurface)
        {
            _baseSurface = baseSurface;
            _baseColor = GetColor(baseSurface);
            _innerColor = GetColor(_innerSurface);
            _outerColor = GetColor(_outerSurface);
            _foamColor = GetColor(_foam);
            _chargeColor = GetColor(_chargeRing);
            _initialized = true;
        }

        private void RenderCharge(TidalAuraVisualState state, bool surge)
        {
            float charge = 0f;
            if (surge && _chargeEnabled && state.WaveTicks > 0)
            {
                int start = Mathf.Max(0, state.TicksPerWave - 2);
                if (state.WaveTicks >= start)
                    charge = Mathf.Clamp01((state.WaveTicks - start + 1f + state.CooldownPhase) / 3f);
            }
            RenderLayer(_chargeRing, charge > 0f, state.InnerRadius, _chargeColor, charge * _chargeOpacity, 0f, 0f);
            if (_baseSurface != null && charge > 0f)
            {
                Color color = Color.Lerp(_baseColor, Color.white, Mathf.Clamp01(charge * _chargeIntensity));
                color.a = Mathf.Clamp01(_baseColor.a + charge * _chargeIntensity * (1f - _baseColor.a));
                _baseSurface.color = color;
            }
        }

        private static Color GetColor(SpriteRenderer renderer) => renderer != null ? renderer.color : Color.white;

        private static void RenderLayer(SpriteRenderer renderer, bool visible, float radius, Color color, float opacity, float speed, float dt)
        {
            if (renderer == null) return;
            renderer.enabled = visible && renderer.sprite != null;
            if (!renderer.enabled) return;
            TidalAuraSpriteUtility.SetDiameter(renderer, radius * 2f);
            color.a *= opacity;
            renderer.color = color;
            renderer.transform.Rotate(0f, 0f, speed * dt, Space.Self);
        }
    }
}
