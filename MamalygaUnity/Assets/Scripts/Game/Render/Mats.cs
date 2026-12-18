using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Материалы: мягкий свет с тенями (Mamalyga/Lit), прозрачные панели, текстуры в мировых координатах. Шейдеры лежат в Resources.</summary>
    public static class Mats
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Shader _lit, _alpha, _blob;
        static Shader Lit { get { if (_lit == null) _lit = Shader.Find("Mamalyga/Lit") ?? Shader.Find("Standard"); return _lit; } }
        static Shader Alpha { get { if (_alpha == null) _alpha = Shader.Find("Mamalyga/FlatAlpha") ?? Shader.Find("Sprites/Default"); return _alpha; } }
        public static Shader BlobShader { get { if (_blob == null) _blob = Shader.Find("Mamalyga/Blob"); return _blob; } }

        public static Color Hex(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        static string Key(Color c, string extra) => ((int)(c.r * 255)) + "," + ((int)(c.g * 255)) + "," + ((int)(c.b * 255)) + "," + ((int)(c.a * 255)) + extra;

        /// <summary>Обычный непрозрачный материал по цвету. gloss/rim — «глянец» персонажей из референса.</summary>
        public static Material Get(Color c, float gloss = 0.12f, float rim = 0.12f)
        {
            if (c.a < 0.999f) return Transparent(c);
            string k = Key(c, "|l" + gloss + "|" + rim);
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Lit) { color = c };
            Set(m, "_Color", c); SetF(m, "_Gloss", gloss); SetF(m, "_Rim", rim); SetF(m, "_WorldUV", 0);
            Cache[k] = m; return m;
        }
        public static Material Get(uint rgb) => Get(Hex(rgb));
        public static Material Get(uint rgb, float alpha) { var c = Hex(rgb); c.a = alpha; return Get(c); }
        public static Material Char(Color c) => Get(c, 0.35f, 0.3f);

        public static Material Transparent(Color c)
        {
            string k = Key(c, "|a");
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Alpha) { color = c }; Set(m, "_Color", c); Cache[k] = m; return m;
        }

        /// <summary>Текстурированный материал. worldUV: 0 — UV меша, 1 — проекция XZ, 2 — автоматически по нормали (фасады).</summary>
        public static Material Textured(string name, Texture2D tex, Color tint, int worldUV, float tiling, float gloss = 0.08f)
        {
            string k = "tex:" + name + Key(tint, "|" + worldUV + "|" + tiling);
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(Lit) { mainTexture = tex, color = tint };
            Set(m, "_Color", tint); SetF(m, "_WorldUV", worldUV); SetF(m, "_Tiling", tiling); SetF(m, "_Gloss", gloss); SetF(m, "_Rim", 0.05f);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            Cache[k] = m; return m;
        }

        static void Set(Material m, string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
        static void SetF(Material m, string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
    }
}
