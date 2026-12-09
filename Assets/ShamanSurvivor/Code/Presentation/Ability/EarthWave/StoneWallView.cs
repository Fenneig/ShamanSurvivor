using System.Collections.Generic;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class StoneWallView : MonoBehaviour
    {
        [Header("Sprites: long axis = local X")] [SerializeField]
        private Sprite[] _middle;

        [SerializeField] private Sprite _left, _right, _shadow, _cracks;
        [SerializeField, Min(3)] private int _maxSegments = 64;
        [SerializeField] private string _sortingLayer = "Default";
        [SerializeField] private int _sortingOrder = 10;
        [SerializeField, Min(1f)] private float _shadowWidth = 1.1f, _shadowDepth = 1.4f, _cracksDepth = 1.5f;

        [Header("Stone Visual Size")]
        [SerializeField, Min(0.01f)] private float _visualDepthMultiplier = 1f;

        [SerializeField, Range(0f, 0.4f)] private float _segmentOverlap = 0.12f;
        [SerializeField, Range(0.1f, 1f)] private float _visibleWidthFraction = 1f;
        [SerializeField, Range(0.1f, 1f)] private float _visibleDepthFraction = 1f;

        [Header("Animation")] [SerializeField] private ParticleSystem _appearParticles, _breakParticles;
        [SerializeField] private AnimationCurve _rise = AnimationCurve.EaseInOut(0, 0.15f, 1, 1);
        [SerializeField] private AnimationCurve _sink = AnimationCurve.EaseInOut(0, 1, 1, 0);

        [Header("Particle Scaling")] [SerializeField]
        private bool _scaleParticlesWithWall = true;

        [SerializeField, Min(0.01f)] private float _particleReferenceWidth = 4f;
        [SerializeField, Min(0.01f)] private float _particleReferenceThickness = 0.4f;
        [SerializeField, Min(1)] private int _maxParticlesPerSystem = 256;

        private readonly List<StoneWallSegmentView> _segments = new();
        private StoneWallParticles _particles;
        private int _count;
        private bool _breaking;
        private float _height, _breakHeight;

        public bool HasLiveBreakParticles => _particles != null && _particles.HasLiveBreakParticles;

        public void Show(Vector3 position, float angle, float width, float thickness, int seed, float riseProgress)
        {
            width = Mathf.Max(0.001f, width);
            thickness = Mathf.Max(0.001f, thickness);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
            _breaking = false;
            Rebuild(width, thickness, seed);
            gameObject.SetActive(true);
            _particles ??= new StoneWallParticles(_appearParticles, _breakParticles);
            _particles.Reset();
            _particles.Configure(width, thickness, _scaleParticlesWithWall, _particleReferenceWidth, _particleReferenceThickness, _maxParticlesPerSystem);
            SetRise(riseProgress);
            
            if (riseProgress < 1f)
                _particles.PlayAppear();
        }

        public void SetRise(float progress)
        {
            ApplyVisual(Mathf.Clamp01(_rise.Evaluate(Mathf.Clamp01(progress))), 1f);
        }

        public void BeginBreak()
        {
            if (_breaking) return;
            _breaking = true;
            _breakHeight = _height;
            _particles?.PlayBreak();
        }

        public void SetBreak(float progress)
        {
            float t = Mathf.Clamp01(progress);
            ApplyVisual(_breakHeight * Mathf.Clamp01(_sink.Evaluate(t)), 1f - t);
        }

        public void SetPaused(bool paused) => _particles?.SetPaused(paused);

        public void Hide()
        {
            _particles?.Reset();
            gameObject.SetActive(false);
        }

        private void Rebuild(float width, float thickness, int seed)
        {
            var layout = StoneWallLayout.Calculate(width, thickness, _middle,
                _visualDepthMultiplier, _segmentOverlap, _visibleWidthFraction,
                _visibleDepthFraction, _maxSegments);
            PrepareSegments(layout.Count);
            ApplyLayout(layout, thickness, seed);
        }

        private void PrepareSegments(int count)
        {
            _count = count;
            while (_segments.Count < count)
                _segments.Add(new StoneWallSegmentView(transform, _sortingLayer, _sortingOrder));

            for (int i = 0; i < _segments.Count; i++)
                _segments[i].SetActive(i < count);
        }

        private void ApplyLayout(StoneWallLayout layout, float thickness, int seed)
        {
            for (int i = 0; i < layout.Count; i++)
            {
                _segments[i].Configure(layout.GetCenter(i),
                    PickStone(seed, i), _shadow, _cracks,
                    new Vector2(layout.StoneWidth, layout.StoneDepth),
                    new Vector2(layout.TileWidth * _shadowWidth, thickness * _shadowDepth),
                    new Vector2(layout.TileWidth, thickness * _cracksDepth));
            }
        }

        private Sprite PickStone(int seed, int index)
        {
            Sprite middle = PickMiddle(seed, index);
            if (_count == 1) return middle != null ? middle : (_left != null ? _left : _right);
            if (index == 0 && _left != null) return _left;
            if (index == _count - 1 && _right != null) return _right;
            return middle;
        }

        private Sprite PickMiddle(int seed, int i)
        {
            if (_middle == null || _middle.Length == 0) return null;
            uint hash = unchecked((uint)seed * 747796405u + (uint)i * 2891336453u);
            hash ^= hash >> 16;
            return _middle[(int)(hash % (uint)_middle.Length)];
        }

        private void ApplyVisual(float height, float alpha)
        {
            _height = height;
            for (int i = 0; i < _count; i++)
                _segments[i].ApplyVisual(height, alpha);
        }
    }
}
