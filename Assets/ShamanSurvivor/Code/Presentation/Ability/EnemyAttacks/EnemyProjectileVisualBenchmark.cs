using System.Collections.Generic;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class EnemyProjectileVisualBenchmark : MonoBehaviour
    {
        [SerializeField] private ProjectileView _prefab;
        [SerializeField, Min(1)] private int _projectileCount = 300;
        [SerializeField] private Vector2 _areaCenter;
        [SerializeField] private Vector2 _areaSize = new Vector2(12f, 6f);
        [SerializeField, Min(0.01f)] private float _speed = 6f;
        [SerializeField] private float _zPosition = -0.15f;
        [SerializeField, Min(1f)] private float _warmupSeconds = 5f;
        [SerializeField, Min(1f)] private float _sampleSeconds = 20f;
        [SerializeField] private bool _reverseOrder;

        private readonly List<float> _samples = new(4096);
        private ProjectileView[] _views;
        private EnemyProjectileAppearance[] _appearances;
        private readonly EnemyProjectileEffectMode[] _modes =
        {
            EnemyProjectileEffectMode.BodyOnly,
            EnemyProjectileEffectMode.OutlineOnly,
            EnemyProjectileEffectMode.Profile
        };
        private int _phase;
        private float _elapsed;
        private float _sampleTime;
        private bool _running;

        private void Start()
        {
            if (_prefab == null || _prefab.GetComponent<EnemyProjectileAppearance>() == null)
            {
                Debug.LogError("Benchmark requires a ProjectileView prefab with EnemyProjectileAppearance.", this);
                enabled = false;
                return;
            }
            int count = Mathf.Max(1, _projectileCount);
            _views = new ProjectileView[count];
            _appearances = new EnemyProjectileAppearance[count];
            for (int i = 0; i < count; i++)
            {
                _views[i] = Instantiate(_prefab, transform);
                _appearances[i] = _views[i].GetComponent<EnemyProjectileAppearance>();
            }
            _running = BeginPhase();
        }

        private EnemyProjectileEffectMode CurrentMode => _modes[_reverseOrder ? _modes.Length - 1 - _phase : _phase];

        private bool BeginPhase()
        {
            _elapsed = 0f;
            _sampleTime = 0f;
            _samples.Clear();
            var mode = CurrentMode;
            for (int i = 0; i < _views.Length; i++)
            {
                if (!_appearances[i].Configure(mode))
                {
                    Debug.LogError("Benchmark stopped: invalid projectile visual profile.", this);
                    HideViews();
                    return false;
                }
                GetPose(i, 0f, out var position, out var direction, out var travelled);
                _views[i].Show(position, Angle(direction), 1f);
                _views[i].SetTailEnabled(false);
                _appearances[i].RenderTrail(travelled, true);
            }
            Debug.Log($"EnemyProjectile benchmark START: mode={mode}; count={_views.Length}; screen={Screen.width}x{Screen.height}");
            return true;
        }

        private void Update()
        {
            if (!_running) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            if (_elapsed >= _warmupSeconds)
            {
                _samples.Add(dt * 1000f);
                _sampleTime += dt;
                if (_sampleTime >= _sampleSeconds)
                {
                    Report();
                    _phase++;
                    if (_phase >= _modes.Length)
                    {
                        _running = false;
                        HideViews();
                        Debug.Log("EnemyProjectile benchmark COMPLETE");
                        return;
                    }
                    _running = BeginPhase();
                    return;
                }
            }
            _elapsed += dt;
            for (int i = 0; i < _views.Length; i++)
            {
                GetPose(i, _elapsed, out var position, out var direction, out var travelled);
                _views[i].Render(position, Angle(direction), 1f, dt);
                _appearances[i].RenderTrail(travelled, true);
            }
        }

        private void GetPose(int index, float elapsed, out Vector3 position, out Vector2 direction, out float travelled)
        {
            float width = Mathf.Max(0.1f, _areaSize.x);
            float height = Mathf.Max(0.1f, _areaSize.y);
            float xOffset = Mathf.Repeat(index * 0.61803398875f, 1f) * width;
            float y = Mathf.Repeat(index * 0.75487766625f, 1f) * height - height * 0.5f;
            float motion = Mathf.Repeat(xOffset + elapsed * _speed, width);
            direction = index % 2 == 0 ? Vector2.right : Vector2.left;
            travelled = motion;
            position = new Vector3(_areaCenter.x + direction.x * (motion - width * 0.5f),
                _areaCenter.y + y, _zPosition);
        }

        private static float Angle(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        private void Report()
        {
            if (_samples.Count == 0) return;
            float total = 0f;
            foreach (float sample in _samples) total += sample;
            _samples.Sort();
            float mean = total / _samples.Count;
            int p95Index = Mathf.Clamp(Mathf.CeilToInt(_samples.Count * 0.95f) - 1, 0, _samples.Count - 1);
            float p95 = _samples[p95Index];
            Debug.Log($"EnemyProjectile benchmark RESULT: mode={CurrentMode}; count={_views.Length}; frames={_samples.Count}; mean_ms={mean:F3}; p95_ms={p95:F3}; mean_fps={1000f / mean:F1}; resolution={Screen.width}x{Screen.height}");
        }

        private void HideViews()
        {
            if (_views == null) return;
            foreach (var view in _views) if (view != null) view.Hide();
        }

        private void OnDisable()
        {
            _running = false;
            HideViews();
        }

        private void OnDestroy()
        {
            if (_views != null)
                foreach (var view in _views)
                    if (view != null) Destroy(view.gameObject);
        }
    }
}
