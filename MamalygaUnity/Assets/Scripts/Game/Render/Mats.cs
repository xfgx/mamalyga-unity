using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Кэш материалов по цвету. Плоский шейдер лежит в Resources, поэтому гарантированно попадает в сборку.</summary>
    public static class Mats
    {
        static readonly Dictionary<long, Material> Cache = new Dictionary<long, Material>();
        static Shader _flat, _alpha;

        static Shader Flat { get { if (_flat == null) _flat = Shader.Find("Mamalyga/Flat") ?? Shader.Find("Standard") ?? Shader.Find("Unlit/Color"); return _flat; } }
        static Shader Alpha { get { if (_alpha == null) _alpha = Shader.Find("Mamalyga/FlatAlpha") ?? Shader.Find("Sprites/Default"); return _alpha; } }

        public static Color Hex(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

        public static Material Get(Color c)
        {
            long key = ((long)(c.r * 255) << 24) | ((long)(c.g * 255) << 16) | ((long)(c.b * 255) << 8) | (long)(c.a * 255);
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(c.a < 0.999f ? Alpha : Flat) { color = c };
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            Cache[key] = m; return m;
        }
        public static Material Get(uint rgb) => Get(Hex(rgb));
        public static Material Get(uint rgb, float alpha) { var c = Hex(rgb); c.a = alpha; return Get(c); }
    }
}
