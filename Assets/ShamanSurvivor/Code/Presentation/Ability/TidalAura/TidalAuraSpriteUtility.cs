using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    internal static class TidalAuraSpriteUtility
    {
        public static void SetDiameter(SpriteRenderer renderer, float diameter)
        {
            if (renderer == null || renderer.sprite == null) return;
            Vector3 size = renderer.sprite.bounds.size;
            if (size.x <= 0f || size.y <= 0f) return;
            float d = Mathf.Max(0.001f, diameter);
            renderer.transform.localScale = new Vector3(d / size.x, d / size.y, 1f);
        }
    }
}