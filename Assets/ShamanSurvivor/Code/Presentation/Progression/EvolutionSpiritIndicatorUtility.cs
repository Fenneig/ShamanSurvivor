using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    internal static class EvolutionSpiritIndicatorUtility
    {
        public static bool TryGetLayout(Camera worldCamera, RectTransform root, Camera canvasCamera,
            Vector3 worldPosition, float padding, out Vector2 position, out float angle)
        {
            position = default;
            angle = 0f;
            Vector3 viewport = worldCamera.WorldToViewportPoint(worldPosition);
            if (viewport.z <= 0f ||
                (viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f))
                return false;

            Rect screen = worldCamera.pixelRect;
            Vector2 projected = new Vector2(screen.xMin + screen.width * viewport.x,
                screen.yMin + screen.height * viewport.y);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen.min, canvasCamera, out var screenMin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen.max, canvasCamera, out var screenMax) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen.center, canvasCamera, out var center) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, projected, canvasCamera, out var target))
                return false;

            Vector2 lower = Vector2.Max(root.rect.min, Vector2.Min(screenMin, screenMax));
            Vector2 upper = Vector2.Min(root.rect.max, Vector2.Max(screenMin, screenMax));
            if (upper.x <= lower.x || upper.y <= lower.y)
                return false;

            float inset = Mathf.Min(Mathf.Max(0f, padding),
                Mathf.Max(0f, Mathf.Min(upper.x - lower.x, upper.y - lower.y) * 0.5f - 0.5f));
            lower += Vector2.one * inset;
            upper -= Vector2.one * inset;
            center = new Vector2(Mathf.Clamp(center.x, lower.x, upper.x), Mathf.Clamp(center.y, lower.y, upper.y));
            Vector2 direction = target - center;
            if (direction.sqrMagnitude <= 0.000001f)
                return false;

            float tx = Mathf.Abs(direction.x) > 0.000001f
                ? ((direction.x > 0f ? upper.x : lower.x) - center.x) / direction.x
                : float.PositiveInfinity;
            float ty = Mathf.Abs(direction.y) > 0.000001f
                ? ((direction.y > 0f ? upper.y : lower.y) - center.y) / direction.y
                : float.PositiveInfinity;
            position = center + direction * Mathf.Min(tx, ty);
            angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            return true;
        }
    }
}
