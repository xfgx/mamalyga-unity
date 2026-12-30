using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Свои объёмные иконки вместо эмодзи: общий лист из Tools/assets/make_icons.py. Label сам ставит их на место символов.</summary>
    public static class Icons
    {
        public struct I { public Vector2 uv0, uv1; public bool Color; }
        /// <summary>Сторона иконки и её шаг в строке, в долях размера шрифта.</summary>
        public const float Side = 1.16f, Step = 1.22f;
        static Dictionary<int, I> _map; public static Texture2D Sheet;
        static void Load()
        {
            _map = new Dictionary<int, I>(); var a = Resources.Load<TextAsset>("Data/icons"); if (a == null) return; var b = a.bytes; int n = BitConverter.ToInt32(b, 0), cell = BitConverter.ToInt32(b, 4), cols = BitConverter.ToInt32(b, 8), o = 12, rows = (n + cols - 1) / cols; float W = cols * cell, H = rows * cell; const float e = 0.5f;
            for (int i = 0; i < n; i++, o += 8) { float x = i % cols * cell, y = i / cols * cell; _map[BitConverter.ToInt32(b, o)] = new I { uv0 = new Vector2((x + e) / W, 1 - (y + cell - e) / H), uv1 = new Vector2((x + cell - e) / W, 1 - (y + e) / H), Color = BitConverter.ToInt32(b, o + 4) == 1 }; }
            int len = BitConverter.ToInt32(b, o); var png = new byte[len]; Buffer.BlockCopy(b, o + 4, png, 0, len); Sheet = Tex.Picture(png, true);
        }
        public static bool Get(int cp, out I i) { if (_map == null) Load(); return _map.TryGetValue(cp, out i); }
    }

    /// <summary>Название игры картинкой: русское и английское.</summary>
    public static class Logo
    {
        static Texture2D _t; static int _w, _h; static readonly int[] Y = new int[2], Hh = new int[2];
        public static Shape Make(Transform parent, Vector2 pos, float width, int order)
        {
            if (_t == null) { var b = Resources.Load<TextAsset>("Data/logo").bytes; _w = BitConverter.ToInt32(b, 0); _h = BitConverter.ToInt32(b, 4); for (int k = 0; k < 2; k++) { Y[k] = BitConverter.ToInt32(b, 8 + k * 8); Hh[k] = BitConverter.ToInt32(b, 12 + k * 8); } int len = BitConverter.ToInt32(b, 24); var png = new byte[len]; Buffer.BlockCopy(b, 28, png, 0, len); _t = Tex.Picture(png, true); }
            int i = Mamalyga.Core.Loc.En ? 1 : 0; float hw = width * 0.5f, hh = hw * (Hh[i] + 8) / _w, v1 = 1 - (Y[i] - 4) / (float)_h, v0 = v1 - (Hh[i] + 8) / (float)_h; var m = new MeshB(); m.Pic(-hw, -hh, hw, hh, new Vector2(0, v0), new Vector2(1, v1), Color.white); return new Shape(parent, pos, m, order, Kit.Pic(_t));
        }
    }
}
