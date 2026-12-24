using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    public sealed class WanderingRiftTrailView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _template;
        [SerializeField] private Sprite[] _sprites;
        [SerializeField, Min(1)] private int _capacity = 12;
        [SerializeField, Min(.01f)] private float _spacing = .45f, _lifetime = .6f;
        private SpriteRenderer[] _views;
        private Vector3[] _positions;
        private float[] _ages;
        private Vector3 _last;
        private bool _started;
        private int _next;

        public void Sync(Vector3 position, float diameter, float dt)
        {
            if (_template == null || _sprites == null || _sprites.Length == 0) return;
            if (_views == null)
            {
                int count = Mathf.Max(1, _capacity);
                _views = new SpriteRenderer[count]; _positions = new Vector3[count]; _ages = new float[count];
                for (int i = 0; i < count; i++) { _views[i] = Instantiate(_template, transform); _views[i].gameObject.SetActive(false); }
            }
            if (!_started) { _last = position; _started = true; }
            if (dt > 0f && Vector3.Distance(_last, position) >= _spacing)
            {
                int i = _next++ % _views.Length;
                _positions[i] = _last; _ages[i] = 0f;
                _views[i].sprite = _sprites[Random.Range(0, _sprites.Length)];
                _views[i].transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                _views[i].gameObject.SetActive(true); _last = position;
            }
            for (int i = 0; i < _views.Length; i++)
            {
                if (!_views[i].gameObject.activeSelf) continue;
                _ages[i] += dt;
                if (_ages[i] >= _lifetime) { _views[i].gameObject.SetActive(false); continue; }
                _views[i].transform.position = _positions[i];
                EarthquakeEvolutionView.Draw(_views[i], diameter * .35f, .35f * (1f - _ages[i]/_lifetime));
            }
        }
        public void ResetView()
        {
            _started = false; _next = 0;
            if (_views == null) return;
            foreach (var view in _views) view.gameObject.SetActive(false);
        }
    }
}
