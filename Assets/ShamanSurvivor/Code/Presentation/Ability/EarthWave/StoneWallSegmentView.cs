using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    internal sealed class StoneWallSegmentView
    {
        private readonly GameObject _root;
        private readonly SpriteRenderer _stone, _shadow, _cracks;
        private float _stoneDepthScale;

        public StoneWallSegmentView(Transform parent, string sortingLayer, int sortingOrder)
        {
            _root = new GameObject("Wall segment");
            _root.transform.SetParent(parent, false);
            _shadow = CreateLayer("Shadow", sortingLayer, sortingOrder - 2);
            _cracks = CreateLayer("Cracks", sortingLayer, sortingOrder - 1);
            _stone = CreateLayer("Stone", sortingLayer, sortingOrder);
        }

        public void SetActive(bool active) => _root.SetActive(active);

        public void Configure(float center, Sprite stone, Sprite shadow, Sprite cracks,
            Vector2 stoneSize, Vector2 shadowSize, Vector2 cracksSize)
        {
            _root.transform.localPosition = new Vector3(center, 0, 0);
            Fit(_stone, stone, stoneSize.x, stoneSize.y);
            _stoneDepthScale = _stone.transform.localScale.y;
            Fit(_shadow, shadow, shadowSize.x, shadowSize.y);
            Fit(_cracks, cracks, cracksSize.x, cracksSize.y);
        }

        public void ApplyVisual(float height, float alpha)
        {
            _root.transform.localScale = Vector3.one;
            if (_stone.sprite != null)
            {
                Vector3 scale = _stone.transform.localScale;
                scale.y = _stoneDepthScale * Mathf.Max(0.001f, height);
                _stone.transform.localScale = scale;
                _stone.transform.localPosition = -Vector3.Scale(_stone.sprite.bounds.center, scale);
            }
            SetAlpha(_stone, alpha);
            SetAlpha(_shadow, alpha);
            SetAlpha(_cracks, alpha);
        }

        private SpriteRenderer CreateLayer(string name, string sortingLayer, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingLayerName = sortingLayer;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static void Fit(SpriteRenderer renderer, Sprite sprite, float width, float depth)
        {
            renderer.sprite = sprite;
            renderer.enabled = sprite != null;
            renderer.color = Color.white;
            if (sprite == null) return;
            Vector3 size = sprite.bounds.size;
            Vector3 scale = new(width / Mathf.Max(0.0001f, size.x), depth / Mathf.Max(0.0001f, size.y), 1);
            renderer.transform.localScale = scale;
            renderer.transform.localPosition = -Vector3.Scale(sprite.bounds.center, scale);
        }

        private static void SetAlpha(SpriteRenderer renderer, float alpha)
        {
            Color c = renderer.color;
            c.a = alpha;
            renderer.color = c;
        }
    }
}
