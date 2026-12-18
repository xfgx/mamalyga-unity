using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Процедурные текстуры: дорога с шевронами, тротуар, фасад с окнами, пол ПВЗ, картон, штрихкод.</summary>
    public static class TexKit
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        static Texture2D Make(string key, int w, int h, System.Func<int, int, Color> f, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = key };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels(px); t.Apply(true, true); Cache[key] = t; return t;
        }
        static float Smooth(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3 - 2 * t); }

        /// <summary>Дорога: светло-голубой матовый настил, молочные шевроны по центру, светлые боковые полосы. U — поперёк, V — вдоль.</summary>
        public static Texture2D Track => Make("track", 128, 256, (x, y) =>
        {
            float u = x / 127f, v = y / 255f;
            Color baseC = new Color(0.80f, 0.89f, 0.98f);
            float edge = Smooth(0.06f, 0.03f, u) + Smooth(0.94f, 0.97f, u);
            float edgeLine = (u > 0.075f && u < 0.095f) || (u > 0.905f && u < 0.925f) ? 1 : 0;
            // шеврон «^» по центру, два на период
            float vv = (v * 2f) % 1f; float cu = Mathf.Abs(u - 0.5f);
            float chev = cu < 0.22f ? Smooth(0.07f, 0.03f, Mathf.Abs(vv - (0.35f + cu * 1.2f))) : 0;
            var c = Color.Lerp(baseC, new Color(0.96f, 0.98f, 1f), Mathf.Clamp01(chev * 0.85f + edgeLine * 0.7f));
            c = Color.Lerp(c, new Color(0.70f, 0.80f, 0.92f), edge * 0.6f);
            return c;
        });

        public static Texture2D Sidewalk => Make("sidewalk", 128, 128, (x, y) =>
        {
            bool seam = x % 64 < 2 || y % 64 < 2;
            float n = Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.04f;
            return seam ? new Color(0.72f, 0.79f, 0.87f) : new Color(0.86f + n, 0.90f + n, 0.95f + n);
        });

        public static Texture2D Ground => Make("ground", 128, 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.05f;
            bool line = (x % 128) < 2; // разметка улицы
            return line ? new Color(0.9f, 0.93f, 0.97f) : new Color(0.76f + n, 0.82f + n, 0.89f + n);
        });

        /// <summary>Фасад: панели и окна. Период 4×3 м при тайлинге 0.25/0.333.</summary>
        public static Texture2D Facade => Make("facade", 128, 128, (x, y) =>
        {
            float u = x / 128f, v = y / 128f;
            bool win = u > 0.22f && u < 0.78f && v > 0.3f && v < 0.82f;
            bool frame = win && (Mathf.Abs(u - 0.5f) < 0.015f || u < 0.25f || u > 0.75f || v < 0.33f || v > 0.79f);
            bool seam = u < 0.02f || v < 0.02f;
            if (frame) return new Color(0.93f, 0.96f, 1f);
            if (win) { float g = 0.62f + v * 0.18f; return new Color(g * 0.85f, g * 0.93f, g * 1.05f); }
            return seam ? new Color(0.84f, 0.89f, 0.95f) : new Color(0.93f, 0.95f, 0.98f);
        });

        public static Texture2D Floor => Make("floor", 128, 128, (x, y) =>
        {
            bool seam = x % 64 < 1 || y % 64 < 1;
            return seam ? new Color(0.86f, 0.9f, 0.95f) : ((x / 64 + y / 64) % 2 == 0 ? new Color(0.97f, 0.98f, 1f) : new Color(0.94f, 0.96f, 0.99f));
        });

        public static Texture2D Cardboard => Make("cardboard", 64, 64, (x, y) =>
        {
            bool tape = x > 26 && x < 38;
            float n = Mathf.PerlinNoise(x * 0.3f, y * 0.3f) * 0.05f;
            return tape ? new Color(0.92f, 0.85f, 0.66f) : new Color(0.79f + n, 0.6f + n, 0.38f + n);
        });

        /// <summary>Белый экран телефона с отчётливым линейным штрихкодом.</summary>
        public static Texture2D Barcode => Make("barcode", 128, 64, (x, y) =>
        {
            if (y < 10 || y > 54 || x < 10 || x > 118) return Color.white;
            int k = (x - 10) / 3; int[] pat = { 1, 0, 1, 1, 0, 0, 1, 0, 1, 1, 1, 0, 1, 0, 0, 1, 1, 0, 1, 0, 1, 1, 0, 0, 1, 1, 0, 1, 0, 1, 1, 0, 0, 1, 0, 1 };
            return pat[k % pat.Length] == 1 ? Color.black : Color.white;
        }, TextureWrapMode.Clamp);

        public static Texture2D Leaves => Make("leaves", 64, 64, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.2f, y * 0.2f);
            return Color.Lerp(new Color(0.55f, 0.78f, 0.62f), new Color(0.75f, 0.9f, 0.76f), n);
        });
    }
}
