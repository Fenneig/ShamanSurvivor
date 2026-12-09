using Unity.Collections;
using Unity.Mathematics;

namespace ShamanSurvivor.Runtime
{
    // Swept point vs rectangle expanded by enemy radius (conservative at corners).
    public static class StoneWallCollisionUtility
    {
        private const float Skin = 0.001f;
        private const float Epsilon = 0.000001f;

        public static float2 Resolve(float2 start, float2 delta, float radius,
            NativeArray<StoneWall> walls)
        {
            if (walls.Length == 0) return start + delta;
            float2 position = start;
            radius = math.max(0f, radius);
            // A wall can appear on top of an enemy. Push to the nearest face.
            for (int pass = 0; pass < 4; pass++)
            {
                bool moved = false;
                for (int i = 0; i < walls.Length; i++)
                {
                    StoneWall w = walls[i];
                    if (w.RemainingDuration <= 0f) continue;
                    float2 n = w.Normal;
                    float2 t = new float2(-n.y, n.x);
                    float2 p = ToLocal(position - w.Position, n, t);
                    float2 h = new float2(w.HalfThickness, w.HalfWidth) + radius + Skin;
                    float2 depth = h - math.abs(p);
                    if (math.any(depth <= 0f)) continue;
                    if (depth.x <= depth.y)
                        position += n * ((p.x < 0f ? -1f : 1f) * (depth.x + Skin));
                    else
                        position += t * ((p.y < 0f ? -1f : 1f) * (depth.y + Skin));
                    moved = true;
                }
                if (!moved) break;
            }

            // If multiple overlapping walls still contain us, do not apply a sweep
            // from inside; retry depenetration on the next update.
            for (int i = 0; i < walls.Length; i++)
            {
                StoneWall w = walls[i];
                if (w.RemainingDuration <= 0f) continue;
                float2 n = w.Normal;
                float2 p = ToLocal(position - w.Position, n, new float2(-n.y, n.x));
                float2 h = new float2(w.HalfThickness, w.HalfWidth) + radius + Skin;
                if (math.all(math.abs(p) < h)) return position;
            }

            for (int pass = 0; pass < 4 && math.lengthsq(delta) > Epsilon * Epsilon; pass++)
            {
                float best = 1f;
                float2 normal = default;
                bool hit = false;
                for (int i = 0; i < walls.Length; i++)
                {
                    StoneWall w = walls[i];
                    if (w.RemainingDuration <= 0f) continue;
                    float2 n = w.Normal;
                    float2 t = new float2(-n.y, n.x);
                    float2 p = ToLocal(position - w.Position, n, t);
                    float2 d = ToLocal(delta, n, t);
                    float2 h = new float2(w.HalfThickness, w.HalfWidth) + radius + Skin;
                    if (!Sweep(p, d, h, out float time, out float2 localNormal)) continue;
                    if (time > best) continue;
                    best = time;
                    normal = n * localNormal.x + t * localNormal.y;
                    hit = true;
                }
                if (!hit) return position + delta;
                position += delta * best + normal * Skin;
                delta *= 1f - best;
                // Remove only the part directed into the wall, allowing sliding.
                delta -= normal * math.min(0f, math.dot(delta, normal));
            }
            return position;
        }

        private static float2 ToLocal(float2 v, float2 n, float2 t)
            => new float2(math.dot(v, n), math.dot(v, t));

        private static bool Sweep(float2 p, float2 d, float2 h,
            out float time, out float2 normal)
        {
            time = 0f;
            normal = default;
            float enter = -float.MaxValue;
            float exit = float.MaxValue;
            for (int axis = 0; axis < 2; axis++)
            {
                float pos = p[axis];
                float speed = d[axis];
                float extent = h[axis];
                if (math.abs(speed) <= Epsilon)
                {
                    // A tangent segment on a face is not entering the rectangle.
                    if (math.abs(pos) >= extent) return false;
                    continue;
                }
                float a = (-extent - pos) / speed;
                float b = (extent - pos) / speed;
                float near = math.min(a, b);
                float far = math.max(a, b);
                if (near > enter)
                {
                    enter = near;
                    normal = axis == 0 ? new float2(-math.sign(speed), 0f) : new float2(0f, -math.sign(speed));
                }
                exit = math.min(exit, far);
                if (enter > exit) return false;
            }
            if (exit <= 0f || enter < -Epsilon || enter > 1f || enter >= exit) return false;
            time = math.max(0f, enter);
            return math.dot(d, normal) < 0f;
        }
    }
}
