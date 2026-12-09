using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    internal readonly struct StoneWallLayout
    {
        public readonly int Count;
        public readonly float TileWidth, StoneWidth, StoneDepth;
        private readonly float _width, _pitch;

        private StoneWallLayout(int count, float width, float tileWidth, float pitch,
            float stoneWidth, float stoneDepth)
        {
            Count = count;
            _width = width;
            TileWidth = tileWidth;
            _pitch = pitch;
            StoneWidth = stoneWidth;
            StoneDepth = stoneDepth;
        }

        public float GetCenter(int index) => -_width * 0.5f + TileWidth * 0.5f + _pitch * index;

        public static StoneWallLayout Calculate(float width, float thickness, Sprite[] middle,
            float depthMultiplier, float segmentOverlap, float visibleWidth,
            float visibleDepth, int maxSegments)
        {
            float depth = thickness * Mathf.Max(0.01f, depthMultiplier);
            float visibleX = Mathf.Max(0.1f, visibleWidth);
            float visibleY = Mathf.Max(0.1f, visibleDepth);
            float overlap = Mathf.Clamp(segmentOverlap, 0f, 0.4f);
            float desiredWidth = depth * GetReferenceAspect(middle) * visibleX / visibleY;
            float desiredCount = (width / Mathf.Max(0.001f, desiredWidth) - overlap) / (1f - overlap);
            int count = Mathf.Clamp(Mathf.RoundToInt(desiredCount), 1, Mathf.Max(1, maxSegments));
            float tileWidth = width / (1f + (count - 1) * (1f - overlap));
            return new StoneWallLayout(count, width, tileWidth, tileWidth * (1f - overlap),
                tileWidth / visibleX, depth / visibleY);
        }

        private static float GetReferenceAspect(Sprite[] middle)
        {
            float sum = 0f;
            int count = 0;
            
            if (middle != null)
            {
                foreach (Sprite sprite in middle)
                    if (sprite != null && sprite.bounds.size.y > 0.0001f)
                    {
                        sum += sprite.bounds.size.x / sprite.bounds.size.y;
                        count++;
                    }
            }

            return count > 0 ? sum / count : 1f;
        }
    }
}
