using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Шапки, очки и прочее, что надевается на голову. Координаты — от кости головы; центр шара — (0, 0.28, 0), радиус 0.285.</summary>
    public static class Hats
    {
        static readonly Color Gold = Palette.Hex(0xFFC62E), Dark = Palette.Hex(0x1B2440), White = Color.white;
        static GameObject Attach(Body b, MeshB m, string n) { var g = Kit.Obj(n, b.HeadT, m.ToMesh(n), Kit.Clay); return g; }

        public static bool ShowsHair(Hat h) => h == Hat.None || h == Hat.Halo || h == Hat.Shades || h == Hat.Pigeon || h == Hat.Antenna;
        public static GameObject Glasses(Body b)
        {
            var m = new MeshB(); for (int s = -1; s <= 1; s += 2) { m.At(new Vector3(s * 0.115f, 0.30f, 0.262f), Quaternion.Euler(0, s * 22, 0)); m.Box(Vector3.zero, new Vector3(0.20f, 0.135f, 0.035f), 0.017f, Dark); m.Box(new Vector3(-0.04f, 0.03f, 0.019f), new Vector3(0.06f, 0.02f, 0.004f), 0, Palette.Hex(0x7FA6E8)); m.At(new Vector3(s * 0.262f, 0.315f, 0.115f), Quaternion.Euler(0, s * -20, 0)); m.Box(Vector3.zero, new Vector3(0.022f, 0.035f, 0.26f), 0.01f, Dark); }
            m.Reset().Box(new Vector3(0, 0.325f, 0.288f), new Vector3(0.08f, 0.03f, 0.03f), 0.012f, Dark); return Attach(b, m, "glasses");
        }

        /// <summary>Купол ровно по голове: e0 — где кончается край (градусы от экватора), дальше поворачивай рамку как шапку.</summary>
        static void Dome(MeshB m, float e0, float r, Color c, int seg = 28)
        {
            var p = new Vector2[9]; float a0 = e0 * Mathf.Deg2Rad; p[0] = new Vector2(0.286f * Mathf.Cos(a0), 0.286f * Mathf.Sin(a0)); for (int i = 0; i < 8; i++) { float a = Mathf.Lerp(a0, Mathf.PI * 0.5f, i / 7f); p[i + 1] = new Vector2(Mathf.Max(0, r * Mathf.Cos(a)), r * Mathf.Sin(a)); } m.Lathe(Vector3.zero, p, c, seg);
        }
        static readonly Vector3 HeadC = new Vector3(0, 0.28f, 0);
        public static GameObject Make(Body b, Hat h)
        {
            var m = new MeshB(); Vector3 top = new Vector3(0, 0.50f, 0);
            switch (h)
            {
                case Hat.None: return null;
                case Hat.Crown:
                    m.Lathe(top, new[] { new Vector2(0.17f, 0), new Vector2(0.19f, 0), new Vector2(0.19f, 0), new Vector2(0.20f, 0.09f), new Vector2(0.20f, 0.09f), new Vector2(0.17f, 0.09f) }, Gold, 20);
                    for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); m.Cyl(top + d * 0.185f + Vector3.up * 0.07f, top + d * 0.21f + Vector3.up * 0.19f, 0.045f, 0.012f, 0.01f, Gold, 8); m.Ball(top + d * 0.212f + Vector3.up * 0.20f, 0.026f, Palette.Hex(0xE0283C), 8); } break;
                case Hat.Cone:
                    m.Box(top + Vector3.up * 0.0f, new Vector3(0.44f, 0.035f, 0.44f), 0.015f, Palette.Hex(0xFF7A1F)); m.Cyl(top, top + Vector3.up * 0.42f, 0.17f, 0.035f, 0.01f, Palette.Hex(0xFF7A1F)); m.Cyl(top + Vector3.up * 0.13f, top + Vector3.up * 0.23f, 0.136f, 0.104f, 0.002f, White); break;
                case Hat.Chef:
                    m.Cyl(top - Vector3.up * 0.03f, top + Vector3.up * 0.14f, 0.20f, 0.20f, 0.01f, White); for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; m.Ball(top + new Vector3(Mathf.Cos(a) * 0.13f, 0.21f, Mathf.Sin(a) * 0.13f), 0.115f, White, 10); } m.Ball(top + Vector3.up * 0.27f, 0.14f, White, 12); break;
                case Hat.Cap:
{
                    var q = Quaternion.Euler(-13, 0, 0); var navy = Palette.Hex(0x2B3354); var brim = Palette.Hex(0x3A4470); m.At(HeadC, q); Dome(m, 20, 0.304f, navy); m.Ball(new Vector3(0, 0.306f, 0), new Vector3(0.026f, 0.014f, 0.026f), brim, 8); m.At(HeadC + q * new Vector3(0, 0.100f, 0.275f), q * Quaternion.Euler(9, 0, 0)); m.Ball(new Vector3(0, 0, 0.05f), new Vector3(0.185f, 0.016f, 0.155f), brim, 18);
                    for (int i = -1; i <= 1; i++) { var d = q * (Quaternion.Euler(-44, i * 13, 0) * Vector3.forward); m.At(HeadC + d * 0.302f, Quaternion.LookRotation(d, Vector3.up)); m.Box(Vector3.zero, new Vector3(0.024f, 0.095f, 0.018f), 0.005f, White); } m.Reset(); break; }
                case Hat.Corn:
                    for (int i = 0; i < 5; i++) { float a = i * 72; m.At(top + Vector3.up * -0.03f, Quaternion.Euler(0, a, 0) * Quaternion.Euler(28, 0, 0)); m.Ball(new Vector3(0, 0.17f, 0), new Vector3(0.07f, 0.20f, 0.025f), Palette.Hex(0x58B947), 10); } m.Reset(); break;
                case Hat.Antenna: for (int s = -1; s <= 1; s += 2) { var e = top + new Vector3(s * 0.17f, 0.24f, 0); m.Cyl(top + new Vector3(s * 0.08f, -0.02f, 0), e, 0.016f, 0.012f, 0.004f, Palette.Hex(0x57D94B), 8); m.Ball(e, 0.055f, Palette.Hex(0xFFE14A), 10); } break;
                case Hat.Pigeon: return Kit.Obj("pigeon", b.HeadT, PigeonMesh(), Kit.Clay, top + new Vector3(0, 0.03f, 0));
                case Hat.Pot:
                    m.Lathe(top - Vector3.up * 0.06f, new[] { new Vector2(0, 0.02f), new Vector2(0.20f, 0), new Vector2(0.23f, 0.03f), new Vector2(0.24f, 0.17f), new Vector2(0.24f, 0.17f), new Vector2(0.215f, 0.17f) }, Palette.Hex(0x3C4A6E), 20); m.Ball(top + Vector3.up * 0.10f, new Vector3(0.215f, 0.10f, 0.215f), Gold, 14); m.Box(top + new Vector3(0.02f, 0.20f, 0), new Vector3(0.08f, 0.04f, 0.08f), 0.012f, Palette.Hex(0xFFF3B0)); for (int s = -1; s <= 1; s += 2) m.Box(top + new Vector3(s * 0.27f, 0.06f, 0), new Vector3(0.08f, 0.03f, 0.10f), 0.014f, Palette.Hex(0x3C4A6E)); break;
                case Hat.Halo: m.Glow = 1; m.At(top + Vector3.up * 0.20f, Quaternion.Euler(8, 0, 6)).Torus(Vector3.zero, 0.20f, 0.028f, Palette.Hex(0xFFE36B)); break;
                case Hat.Bucket: m.Lathe(new Vector3(0, 0.36f, 0), new[] { new Vector2(0.315f, 0), new Vector2(0.31f, 0.02f), new Vector2(0.235f, 0.34f), new Vector2(0.235f, 0.34f), new Vector2(0, 0.35f) }, Palette.Hex(0xC9D6EA), 20); m.Torus(new Vector3(0, 0.36f, 0), 0.315f, 0.018f, Palette.Hex(0x93A6C6)); break;
                case Hat.Party: m.Cyl(top - Vector3.up * 0.03f, top + Vector3.up * 0.34f, 0.15f, 0.012f, 0.006f, Palette.Hex(0x35B7F5)); m.Ball(top + Vector3.up * 0.35f, 0.055f, Palette.Hex(0xFFE14A), 10); for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad, y = 0.04f + 0.045f * i, rr = 0.15f * (1 - y / 0.34f) + 0.012f; m.Ball(top + new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr), 0.024f, White, 8); } break;
                case Hat.Mama: return MamaHat(b);
                case Hat.Shades: { for (int s = -1; s <= 1; s += 2) { m.At(new Vector3(s * 0.112f, 0.345f, 0.270f), Quaternion.Euler(0, s * 20, s * -4)); m.Box(Vector3.zero, new Vector3(0.195f, 0.158f, 0.040f), 0.018f, Palette.Hex(0xFF5CA8), 3); m.Box(new Vector3(0, 0, 0.018f), new Vector3(0.155f, 0.120f, 0.012f), 0.005f, Dark); m.Box(new Vector3(-0.03f, 0.018f, 0.026f), new Vector3(0.05f, 0.014f, 0.003f), 0, Palette.Hex(0xFFD0EA)); m.At(new Vector3(s * 0.262f, 0.350f, 0.120f), Quaternion.Euler(0, s * -20, 0)); m.Box(Vector3.zero, new Vector3(0.022f, 0.035f, 0.27f), 0.01f, Palette.Hex(0xFF5CA8)); } m.Reset(); break; }
                case Hat.Ushanka:
                {
                    var fur = Palette.Hex(0x8A5A34); var cloth = Palette.Hex(0x4C5F3A); m.At(HeadC, Quaternion.identity); Dome(m, 26, 0.306f, cloth); m.Reset(); for (int i = 0; i < 18; i++) { float a = i * 20 * Mathf.Deg2Rad; m.Ball(new Vector3(Mathf.Cos(a) * 0.285f, 0.445f + 0.012f * (i % 2), Mathf.Sin(a) * 0.285f - 0.005f), 0.062f, fur, 8); } for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) m.Ball(new Vector3(s * (0.305f + 0.02f * i), 0.40f - i * 0.075f, -0.01f), new Vector3(0.050f, 0.062f, 0.085f), fur, 8); m.At(new Vector3(0, 0.520f, 0.262f), Quaternion.Euler(-20, 0, 0)).Box(Vector3.zero, new Vector3(0.07f, 0.07f, 0.02f), 0.008f, Palette.Hex(0xE0283C)); m.Reset(); break;
                }
                case Hat.Scarf:
                {
                    var c = Palette.Hex(0xE0405E); var hood = Quaternion.Euler(-56, 0, 0); m.At(HeadC, hood); Dome(m, -14, 0.306f, c, 32); m.Torus(new Vector3(0, -0.070f, 0), 0.294f, 0.017f, Palette.Hex(0xC22C4A), 32, 8); m.Reset(); for (int i = 0; i < 26; i++) { float a = i * 2.39996f, y = 1 - i / 25f * 1.05f, rr = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)); m.Ball(HeadC + hood * new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr) * 0.302f, 0.024f, i % 2 == 0 ? White : Palette.Hex(0xFFD94A), 8); } for (int s = -1; s <= 1; s += 2) m.At(new Vector3(s * 0.055f, 0.015f, 0.215f), Quaternion.Euler(20, 0, s * 38)).Ball(Vector3.zero, new Vector3(0.030f, 0.085f, 0.022f), c, 8); m.Reset(); m.Ball(new Vector3(0, 0.045f, 0.225f), 0.034f, c, 8); break;
                }
                case Hat.Box:
                {
                    var k = Palette.Hex(0xD9B98C); float w = 0.66f, y0 = 0.12f, hh = 0.56f, d = 0.62f; m.Box(new Vector3(0, y0 + hh * 0.5f + 0.06f, -0.34f), new Vector3(w, hh, 0.03f), 0.01f, k); for (int s = -1; s <= 1; s += 2) m.Box(new Vector3(s * w * 0.5f, y0 + hh * 0.5f + 0.06f, -0.03f), new Vector3(0.03f, hh, d), 0.01f, k); m.Box(new Vector3(0, y0 + hh + 0.06f, -0.03f), new Vector3(w + 0.03f, 0.03f, d + 0.02f), 0.01f, k); m.Box(new Vector3(0, y0 + hh + 0.078f, -0.03f), new Vector3(0.10f, 0.006f, d + 0.02f), 0, Palette.Hex(0xC39B66)); m.Box(new Vector3(0, y0 + hh - 0.02f, 0.285f), new Vector3(w, 0.16f, 0.03f), 0.01f, k); for (int s = -1; s <= 1; s += 2) m.At(new Vector3(s * 0.26f, y0 + hh + 0.12f, 0.02f), Quaternion.Euler(0, 0, s * -34)).Box(Vector3.zero, new Vector3(0.26f, 0.018f, d * 0.9f), 0.006f, Palette.Hex(0xE6CBA0)); m.Reset(); break;
                }
            }
            return Attach(b, m, "hat");
        }

        /// <summary>Каравай вместо шапки: корочка, зерно, один клин вынут.</summary>
        static GameObject MamaHat(Body b) { var g = Kit.Obj("hat", b.HeadT, Dish.Whole, Kit.Clay, new Vector3(0, 0.50f, 0)); g.transform.localScale = new Vector3(0.27f, 0.27f, 0.27f); g.transform.localRotation = Quaternion.Euler(6, 200, 4); return g; }
        static Mesh _pigeon;
        public static Mesh PigeonMesh()
        {
            if (_pigeon) return _pigeon; var m = new MeshB(); Color g = Palette.Hex(0x9FB0CC), d = Palette.Hex(0x6B7C9E), n = Palette.Hex(0x4FAE9B);
            m.At(new Vector3(0, 0.12f, 0), Quaternion.Euler(-12, 0, 0)); m.Ball(Vector3.zero, new Vector3(0.10f, 0.10f, 0.16f), g, 14); m.Box(new Vector3(0, 0.01f, -0.19f), new Vector3(0.10f, 0.02f, 0.14f), 0.009f, d); for (int s = -1; s <= 1; s += 2) m.Ball(new Vector3(s * 0.085f, 0.015f, -0.02f), new Vector3(0.03f, 0.07f, 0.14f), d, 10);
            m.Reset(); m.Cyl(new Vector3(0, 0.14f, 0.09f), new Vector3(0, 0.27f, 0.13f), 0.06f, 0.045f, 0.01f, n, 10); m.Ball(new Vector3(0, 0.29f, 0.14f), 0.058f, g, 12); m.Cyl(new Vector3(0, 0.285f, 0.19f), new Vector3(0, 0.275f, 0.245f), 0.018f, 0.004f, 0.002f, Palette.Hex(0xFFB03A), 8);
            for (int s = -1; s <= 1; s += 2) { m.Ball(new Vector3(s * 0.045f, 0.305f, 0.165f), 0.017f, Palette.Hex(0xFF6A3D), 8); m.Ball(new Vector3(s * 0.055f, 0.307f, 0.172f), 0.008f, Color.black, 6); m.Cyl(new Vector3(s * 0.04f, 0, 0.01f), new Vector3(s * 0.04f, 0.06f, 0), 0.010f, 0.010f, 0.002f, Palette.Hex(0xFF7A4F), 6); }
            return _pigeon = m.ToMesh("pigeon");
        }
    }
}
