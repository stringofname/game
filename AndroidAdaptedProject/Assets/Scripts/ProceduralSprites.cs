using System;
using System.Collections.Generic;
using UnityEngine;

namespace PersonalStardust
{
    public static class ProceduralSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Circle(int size, Color fill, Color edge)
        {
            string key = "circle" + size + ColorKey(fill) + ColorKey(edge);
            return GetOrCreate(key, size, delegate(float x, float y)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d > 1f)
                {
                    return Color.clear;
                }

                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - d) * 18f));
                Color c = Color.Lerp(fill, edge, Mathf.SmoothStep(0.72f, 1f, d));
                c.a *= alpha;
                return c;
            });
        }

        public static Sprite Ring(int size, Color fill, Color edge)
        {
            string key = "ring" + size + ColorKey(fill) + ColorKey(edge);
            return GetOrCreate(key, size, delegate(float x, float y)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d > 1f || d < 0.68f)
                {
                    return Color.clear;
                }

                float band = Mathf.InverseLerp(0.68f, 1f, d);
                Color c = Color.Lerp(fill, edge, band);
                c.a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - d) * 16f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.68f) * 16f));
                return c;
            });
        }

        public static Sprite Triangle(int size, Color fill, Color edge)
        {
            string key = "triangle" + size + ColorKey(fill) + ColorKey(edge);
            Vector2 a = new Vector2(0f, 0.98f);
            Vector2 b = new Vector2(-0.78f, -0.82f);
            Vector2 c = new Vector2(0.78f, -0.82f);
            return GetOrCreate(key, size, delegate(float x, float y)
            {
                Vector2 p = new Vector2(x, y);
                if (!PointInTriangle(p, a, b, c))
                {
                    return Color.clear;
                }

                float edgeFactor = Mathf.Min(DistanceToLine(p, a, b), Mathf.Min(DistanceToLine(p, b, c), DistanceToLine(p, c, a)));
                Color color = Color.Lerp(edge, fill, Mathf.Clamp01(edgeFactor * 7f));
                return color;
            });
        }

        public static Sprite Diamond(int size, Color fill, Color edge)
        {
            string key = "diamond" + size + ColorKey(fill) + ColorKey(edge);
            return GetOrCreate(key, size, delegate(float x, float y)
            {
                float d = Mathf.Abs(x) + Mathf.Abs(y);
                if (d > 1f)
                {
                    return Color.clear;
                }

                Color c = Color.Lerp(fill, edge, Mathf.SmoothStep(0.72f, 1f, d));
                c.a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - d) * 18f));
                return c;
            });
        }

        public static Sprite Star(int size, Color fill, Color edge)
        {
            string key = "star" + size + ColorKey(fill) + ColorKey(edge);
            Vector2[] points = CreateStarPoints(0.95f, 0.42f, 5);
            return GetOrCreate(key, size, delegate(float x, float y)
            {
                Vector2 p = new Vector2(x, y);
                if (!PointInPolygon(points, p))
                {
                    return Color.clear;
                }

                float d = Mathf.Sqrt(x * x + y * y);
                Color c = Color.Lerp(edge, fill, Mathf.Clamp01(1f - d * 0.55f));
                return c;
            });
        }

        public static Sprite Asteroid(int size, Color rock, Color hotEdge, float seed)
        {
            string key = "asteroid" + size + ColorKey(rock) + ColorKey(hotEdge) + Mathf.RoundToInt(seed * 100f);
            return GetOrCreate(key, size, delegate(float x, float y)
            {
                float angle = Mathf.Atan2(y, x);
                float d = Mathf.Sqrt(x * x + y * y);
                float radius = 0.78f +
                    Mathf.Sin(angle * 3.1f + seed) * 0.1f +
                    Mathf.Sin(angle * 6.7f + seed * 0.37f) * 0.06f +
                    Mathf.Sin(angle * 11.9f + seed * 1.7f) * 0.04f;

                if (d > radius)
                {
                    return Color.clear;
                }

                float edgeAmount = Mathf.SmoothStep(radius - 0.18f, radius, d);
                float shade = 0.76f + Mathf.Sin((x + seed) * 9f) * 0.08f + Mathf.Cos((y - seed) * 7f) * 0.06f;
                Color baseColor = rock * shade;
                baseColor.a = 1f;
                Color c = Color.Lerp(baseColor, hotEdge, edgeAmount * 0.38f);
                c.a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((radius - d) * 20f));
                return c;
            });
        }

        private static Sprite GetOrCreate(string key, int size, Func<float, float, Color> draw)
        {
            Sprite sprite;
            if (Cache.TryGetValue(key, out sprite))
            {
                return sprite;
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size) * 2f - 1f;
                    float ny = ((y + 0.5f) / size) * 2f - 1f;
                    pixels[y * size + x] = draw(nx, ny);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            Cache[key] = sprite;
            return sprite;
        }

        private static string ColorKey(Color color)
        {
            return Mathf.RoundToInt(color.r * 255f).ToString("X2") +
                Mathf.RoundToInt(color.g * 255f).ToString("X2") +
                Mathf.RoundToInt(color.b * 255f).ToString("X2") +
                Mathf.RoundToInt(color.a * 255f).ToString("X2");
        }

        private static Vector2[] CreateStarPoints(float outer, float inner, int points)
        {
            Vector2[] result = new Vector2[points * 2];
            for (int i = 0; i < result.Length; i++)
            {
                float radius = i % 2 == 0 ? outer : inner;
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / points;
                result[i] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            }

            return result;
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static float DistanceToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ba) / ba.sqrMagnitude);
            return Vector2.Distance(p, a + ba * t);
        }

        private static bool PointInPolygon(Vector2[] polygon, Vector2 point)
        {
            bool inside = false;
            int j = polygon.Length - 1;
            for (int i = 0; i < polygon.Length; i++)
            {
                if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                    point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                {
                    inside = !inside;
                }

                j = i;
            }

            return inside;
        }
    }
}
