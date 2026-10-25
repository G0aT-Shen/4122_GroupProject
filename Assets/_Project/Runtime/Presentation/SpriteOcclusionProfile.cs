using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Compact samples of the imported silhouette; works with non-readable sprite textures.</summary>
    internal static class SpriteOcclusionProfile
    {
        private static readonly Dictionary<Sprite, Vector2[]> Cache = new();
        private static readonly Dictionary<Sprite, Bounds> BoundsCache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Cache.Clear(); BoundsCache.Clear(); }

        public static Bounds LocalBounds(Sprite sprite)
        {
            if (BoundsCache.TryGetValue(sprite, out var cached)) return cached;
            var vertices = new List<Vector2>();
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            var hasOutline = false;
            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                sprite.GetPhysicsShape(i, vertices);
                if (vertices.Count < 3) continue;
                hasOutline = true;
                foreach (var point in vertices)
                { min = Vector2.Min(min, point); max = Vector2.Max(max, point); }
            }
            cached = hasOutline ? new Bounds((min + max) * .5f, max - min) : sprite.bounds;
            BoundsCache.Add(sprite, cached);
            return cached;
        }

        public static Vector2[] Samples(Sprite sprite)
        {
            if (Cache.TryGetValue(sprite, out var cached)) return cached;
            var polygons = new List<Vector2[]>();
            var vertices = new List<Vector2>();
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                sprite.GetPhysicsShape(i, vertices);
                if (vertices.Count < 3) continue;
                var polygon = vertices.ToArray();
                polygons.Add(polygon);
                foreach (var p in polygon) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            }
            // Procedural sprites may have no imported outline. Their own bounds
            // are the fallback; authored CA-01 frames all have an alpha outline.
            if (polygons.Count == 0)
            {
                min = sprite.bounds.min; max = sprite.bounds.max;
                polygons.Add(new[] { min, new Vector2(max.x, min.y), max, new Vector2(min.x, max.y) });
            }
            var samples = new List<Vector2>();
            float ppu = sprite.pixelsPerUnit;
            float bottom = Mathf.Lerp(min.y, max.y, .18f);
            int x0 = Mathf.FloorToInt(min.x * ppu + sprite.pivot.x);
            int x1 = Mathf.CeilToInt(max.x * ppu + sprite.pivot.x);
            int y0 = Mathf.FloorToInt(bottom * ppu + sprite.pivot.y);
            int y1 = Mathf.CeilToInt(max.y * ppu + sprite.pivot.y);
            // Two source pixels keep narrow pillars detectable without sampling
            // the transparent animation canvas or allocating per rendered frame.
            for (int y = y0; y < y1; y += 2)
            for (int x = x0; x < x1; x += 2)
            {
                var point = new Vector2((x + .5f - sprite.pivot.x) / ppu, (y + .5f - sprite.pivot.y) / ppu);
                foreach (var polygon in polygons)
                {
                    if (!Contains(polygon, point)) continue;
                    samples.Add(point);
                    break;
                }
            }
            cached = samples.ToArray();
            Cache.Add(sprite, cached);
            return cached;
        }

        private static bool Contains(Vector2[] polygon, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[i]; var b = polygon[j];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }
    }
}
