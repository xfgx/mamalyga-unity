using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Шапки, очки и прочее, что надевается на голову. Координаты — от кости головы; центр шара — (0, 0.28, 0), радиус 0.285.</summary>
    public static class Hats
    {
        static readonly Color Gold = Palette.Hex(0xFFC62E), Dark = Palette.Hex(0x1B2440), White = Color.white;
        static GameObject Attach(Body b, MeshB m, string n) { var g = Kit.Obj(n, b.HeadT, m.ToMesh(n), Kit.Clay); return g; }

        public static GameObject Glasses(Body b)
        {
            var m = new MeshB(); for (int s = -1; s <= 1; s += 2) { m.At(new Vector3(s * 0.115f, 0.30f, 0.262f), Quaternion.Euler(0, s * 22, 0)); m.Box(Vector3.zero, new Vector3(0.20f, 0.135f, 0.035f), 0.017f, Dark); m.Box(new Vector3(-0.04f, 0.03f, 0.019f), new Vector3(0.06f, 0.02f, 0.004f), 0, Palette.Hex(0x7FA6E8)); m.At(new Vector3(s * 0.262f, 0.315f, 0.10f), Quaternion.Euler(0, s * 10, 0)); m.Box(Vector3.zero, new Vector3(0.022f, 0.035f, 0.26f), 0.01f, Dark); }
            m.Reset().Box(new Vector3(0, 0.325f, 0.288f), new Vector3(0.08f, 0.03f, 0.03f), 0.012f, Dark); return Attach(b, m, "glasses");
        }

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
                    m.Ball(new Vector3(0, 0.33f, -0.005f), new Vector3(0.302f, 0.27f, 0.302f), Palette.Hex(0x2B3354), 18); m.At(new Vector3(0, 0.40f, 0.31f), Quaternion.Euler(10, 0, 0)).Box(Vector3.zero, new Vector3(0.36f, 0.03f, 0.24f), 0.014f, Palette.Hex(0x2B3354)); m.Reset(); for (int i = -1; i <= 1; i++) m.Box(new Vector3(i * 0.06f, 0.47f, 0.262f), new Vector3(0.025f, 0.10f, 0.02f), 0.005f, White); break;
                case Hat.Corn:
                    for (int i = 0; i < 5; i++) { float a = i * 72; m.At(top + Vector3.up * -0.03f, Quaternion.Euler(0, a, 0) * Quaternion.Euler(28, 0, 0)); m.Ball(new Vector3(0, 0.17f, 0), new Vector3(0.07f, 0.20f, 0.025f), Palette.Hex(0x58B947), 10); } m.Reset(); break;
                case Hat.Antenna: for (int s = -1; s <= 1; s += 2) { var e = top + new Vector3(s * 0.17f, 0.24f, 0); m.Cyl(top + new Vector3(s * 0.08f, -0.02f, 0), e, 0.016f, 0.012f, 0.004f, Palette.Hex(0x57D94B), 8); m.Ball(e, 0.055f, Palette.Hex(0xFFE14A), 10); } break;
                case Hat.Pigeon: return Kit.Obj("pigeon", b.HeadT, PigeonMesh(), Kit.Clay, top + new Vector3(0, 0.03f, 0));
                case Hat.Pot:
                    m.Lathe(top - Vector3.up * 0.06f, new[] { new Vector2(0, 0.02f), new Vector2(0.20f, 0), new Vector2(0.23f, 0.03f), new Vector2(0.24f, 0.17f), new Vector2(0.24f, 0.17f), new Vector2(0.215f, 0.17f) }, Palette.Hex(0x3C4A6E), 20); m.Ball(top + Vector3.up * 0.10f, new Vector3(0.215f, 0.10f, 0.215f), Gold, 14); m.Box(top + new Vector3(0.02f, 0.20f, 0), new Vector3(0.08f, 0.04f, 0.08f), 0.012f, Palette.Hex(0xFFF3B0)); for (int s = -1; s <= 1; s += 2) m.Box(top + new Vector3(s * 0.27f, 0.06f, 0), new Vector3(0.08f, 0.03f, 0.10f), 0.014f, Palette.Hex(0x3C4A6E)); break;
                case Hat.Halo: m.Glow = 1; m.At(top + Vector3.up * 0.20f, Quaternion.Euler(8, 0, 6)).Torus(Vector3.zero, 0.20f, 0.028f, Palette.Hex(0xFFE36B)); break;
                case Hat.Bucket: m.Lathe(new Vector3(0, 0.36f, 0), new[] { new Vector2(0.315f, 0), new Vector2(0.31f, 0.02f), new Vector2(0.235f, 0.34f), new Vector2(0.235f, 0.34f), new Vector2(0, 0.35f) }, Palette.Hex(0xC9D6EA), 20); m.Torus(new Vector3(0, 0.36f, 0), 0.315f, 0.018f, Palette.Hex(0x93A6C6)); break;
                case Hat.Party: m.Cyl(top - Vector3.up * 0.03f, top + Vector3.up * 0.34f, 0.15f, 0.012f, 0.006f, Palette.Hex(0x35B7F5)); m.Ball(top + Vector3.up * 0.35f, 0.055f, Palette.Hex(0xFFE14A), 10); for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad, y = 0.04f + 0.045f * i, rr = 0.15f * (1 - y / 0.34f) + 0.012f; m.Ball(top + new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr), 0.024f, White, 8); } break;
            }
            return Attach(b, m, "hat");
        }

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
