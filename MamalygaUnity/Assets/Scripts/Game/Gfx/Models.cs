using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Животные и машины Quaternius (CC0) из Resources/Data/models.bytes, генератор Tools/assets/make_models.py. Морда смотрит на +Z.</summary>
    public static class Models
    {
        static Dictionary<string, Mesh> _m;
        public static Mesh Get(string name)
        {
            if (Slots.Has(name)) return Slots.Solo(name);
            if (_m == null || !_m[name])
            {
                _m = new Dictionary<string, Mesh>(); using (var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Data/models").bytes)))
                    for (int n = r.ReadInt32(); n > 0; n--)
                    {
                        string id = Encoding.ASCII.GetString(r.ReadBytes(r.ReadInt32())); int vc = r.ReadInt32(), ic = r.ReadInt32(); var b = new MeshB(); var fur = id == "sheep" ? new Vector4(0, 0, (int)Tx.Knit, 1 / 0.55f) : id == "llama" || id == "dog" ? new Vector4(0, 0, (int)Tx.Straw, 1 / 0.5f) : id == "cow" || id == "pig" || id == "horse" ? new Vector4(0, 0, (int)Tx.Leather, 1 / 0.8f) : new Vector4(0, 0, (int)Tx.Paint, 1 / 2.4f);
                        for (int i = 0; i < vc; i++) { b.V.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle())); b.U.Add(fur); } for (int i = 0; i < vc; i++) b.N.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                        for (int i = 0; i < vc; i++) b.C.Add(new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255)); for (int i = 0; i < ic; i++) b.T.Add(r.ReadUInt16()); _m[id] = b.ToMesh(id);
                    }
            }
            return _m[name];
        }
        public static GameObject Put(string name, Transform parent, Vector3 pos, float yaw = 0, float scale = 1) { var g = Kit.Obj(name, parent, Get(name), Kit.Clay, pos); g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = new Vector3(scale, scale, scale); return g; }
    }

    /// <summary>Мамалыга как настоящая: плотный круглый каравай кукурузной каши, вывернутый из казана на тарелку, разрезан ниткой на клинья, один клин вынут.
    /// Зерно — разброс цвета и нормалей по вершинам, внутри мякиш ярче корочки.</summary>
    public static class Dish
    {
        static readonly Color Crust = Palette.Hex(0xF2B51D), Pale = Palette.Hex(0xFFD75E), Inside = Palette.Hex(0xFFC93A), Speck = Palette.Hex(0xFFEFA8);
        static float H(int i) { uint h = (uint)i * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xFFFF) / 65536f; }
        static int _n; /// <summary>Крупность зерна: у каравая размером с дом — своя.</summary>
        public static float Grain = 1;
        static void Vert(MeshB m, Vector3 p, Vector3 n, bool inner) { int i = _n++; float a = H(i), b = H(i + 7717), c = H(i + 1933); var col = Color.Lerp(inner ? Inside : Crust, inner ? Speck : Pale, a * a * (inner ? 0.55f : 0.75f)); if (c > 0.93f) col = Speck; m.V.Add(p); m.N.Add((n + new Vector3(a - 0.5f, b - 0.5f, c - 0.5f) * 0.42f).normalized); m.C.Add(col); m.U.Add(new Vector4(-1, inner ? 0.10f : 0.04f, (int)Tx.Plaster, 1 / (0.42f * Grain))); }
        static void Tri(MeshB m, int a, int b, int c) { m.T.Add(a); m.T.Add(b); m.T.Add(c); }
        /// <summary>Профиль каравая: r и h в долях. Верх чуть выпуклый, край скруглён, книзу слегка расходится.</summary>
        static readonly Vector2[] Prof = { new Vector2(0, 1f), new Vector2(0.45f, 0.995f), new Vector2(0.76f, 0.965f), new Vector2(0.90f, 0.88f), new Vector2(0.965f, 0.72f), new Vector2(0.99f, 0.42f), new Vector2(1f, 0) };

        /// <summary>Один клин от угла a0 до a1 (радианы) вокруг центра c; seg — делений по дуге, sub — по радиусу на срезе.</summary>
        public static void Wedge(MeshB m, Vector3 c, float R, float h, float a0, float a1, int seg)
        {
            int cols = seg + 1, b0 = m.V.Count, rows = Prof.Length; Vector3 D(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            for (int j = 0; j < rows; j++) { var pa = Prof[Mathf.Max(0, j - 1)]; var pb = Prof[Mathf.Min(rows - 1, j + 1)]; var t = new Vector2((pb.x - pa.x) * R, (pb.y - pa.y) * h); var nn = new Vector2(-t.y, t.x).normalized; if (j == 0) nn = new Vector2(0, 1); for (int i = 0; i < cols; i++) { var d = D(Mathf.Lerp(a0, a1, i / (float)seg)); float bump = 1 + 0.012f * (H(i * 31 + j * 17 + (int)(a0 * 100)) - 0.5f); Vert(m, c + d * (Prof[j].x * R * bump) + Vector3.up * (Prof[j].y * h), d * nn.x + Vector3.up * nn.y, false); } }
            for (int j = 0; j < rows - 1; j++) for (int i = 0; i < seg; i++) { int a = b0 + j * cols + i; Tri(m, a, a + 1, a + cols + 1); Tri(m, a, a + cols + 1, a + cols); }
            for (int s = 0; s < 2; s++) // срезы ниткой: светлый зернистый мякиш
            {
                float a = s == 0 ? a0 : a1; var d = D(a); var n = s == 0 ? new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a)) : new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)); int k0 = m.V.Count; const int rad = 6, ver = 4;
                for (int j = 0; j <= ver; j++) for (int i = 0; i <= rad; i++) { float fr = i / (float)rad, r = fr * R, top = Top(fr) * h; float y = top * j / ver; Vert(m, c + d * (r * (i == rad ? Out(j / (float)ver) : 1)) + Vector3.up * y, n, true); }
                for (int j = 0; j < ver; j++) for (int i = 0; i < rad; i++) { int q = k0 + j * (rad + 1) + i; if (s == 0) { Tri(m, q, q + rad + 1, q + rad + 2); Tri(m, q, q + rad + 2, q + 1); } else { Tri(m, q, q + rad + 2, q + rad + 1); Tri(m, q, q + 1, q + rad + 2); } }
            }
        }
        static float Top(float r) { for (int i = 1; i < Prof.Length; i++) if (Prof[i].x >= r) { float k = (r - Prof[i - 1].x) / Mathf.Max(1e-4f, Prof[i].x - Prof[i - 1].x); float y = Mathf.Lerp(Prof[i - 1].y, Prof[i].y, k); return Mathf.Max(0.45f, y); } return 0.45f; }
        static float Out(float v) => 1 - 0.01f * v;

        /// <summary>Весь каравай: cuts клиньев с тонкими щелями от нитки, первые missing штук вынуты.</summary>
        public static void Loaf(MeshB m, Vector3 c, float R, float h, int cuts, int missing, float gap = 0.03f, int seg = 4, float turn = 0.4f)
        {
            float st = 2 * Mathf.PI / cuts; for (int i = missing; i < cuts; i++) { float a = turn + i * st, g = gap * 0.5f; var mid = new Vector3(Mathf.Cos(a + st * 0.5f), 0, Mathf.Sin(a + st * 0.5f)); Wedge(m, c + mid * (gap * R * 0.35f), R, h, a + g, a + st - g, seg); }
        }
        /// <summary>Белая фарфоровая тарелка с волнистым краем и рельефом, как на фото.</summary>
        public static void Plate(MeshB m, Vector3 c, float R, int seg = 28, int waves = 12)
        {
            var pr = new[] { new Vector2(0, 0.10f), new Vector2(0.62f, 0.10f), new Vector2(0.72f, 0.13f), new Vector2(0.97f, 0.22f), new Vector2(1f, 0.235f), new Vector2(0.99f, 0.20f), new Vector2(0.70f, 0.06f), new Vector2(0.45f, 0), new Vector2(0, 0) }; int b0 = m.V.Count, n = pr.Length; var w = Palette.Hex(0xFAFCFF); var sh = Palette.Hex(0xC9D8F0); m.Fix = true;
            for (int j = 0; j < n; j++) for (int i = 0; i <= seg; i++) { float a = i * 2 * Mathf.PI / seg, wv = j >= 3 && j <= 5 ? 1 + 0.045f * Mathf.Abs(Mathf.Sin(a * waves * 0.5f)) : 1; var p = pr[j]; var q0 = pr[Mathf.Max(0, j - 1)]; var q1 = pr[Mathf.Min(n - 1, j + 1)]; var nn = new Vector2(-(q1.y - q0.y), q1.x - q0.x).normalized; float rel = j == 3 && i % 2 == 0 ? 0.6f : 0; m.V.Add(c + new Vector3(Mathf.Cos(a) * p.x * wv, p.y, Mathf.Sin(a) * p.x * wv) * R); m.N.Add(new Vector3(Mathf.Cos(a) * nn.x, nn.y, Mathf.Sin(a) * nn.x)); m.C.Add(Color.Lerp(w, sh, rel)); m.U.Add(new Vector2(-1, 0)); }
            for (int j = 0; j < n - 1; j++) for (int i = 0; i < seg; i++) { int a = b0 + j * (seg + 1) + i; Tri(m, a, a + 1, a + seg + 2); Tri(m, a, a + seg + 2, a + seg + 1); } m.Fix = false;
        }
        static Mesh _coin, _gold, _whole;
        /// <summary>Монетка на дороге: маленькая мамалыга на тарелочке, один клин вынут.</summary>
        public static Mesh Coin { get { if (_coin) return _coin; if (Slots.Has("mamalyga_coin")) return _coin = Slots.Solo("mamalyga_coin"); _n = 0; var m = new MeshB(); Plate(m, Vector3.zero, 0.56f, 14, 7); Loaf(m, new Vector3(0, 0.055f, 0), 0.43f, 0.30f, 6, 1, 0.07f, 2); return _coin = m.ToMesh("coin"); } }
        /// <summary>Большая: для меню, памятника, бабушки.</summary>
        public static Mesh Whole { get { if (_whole) return _whole; if (Slots.Has("mamalyga_big")) return _whole = Slots.Solo("mamalyga_big"); _n = 0; var m = new MeshB(); Plate(m, Vector3.zero, 1.36f, 40, 16); Loaf(m, new Vector3(0, 0.14f, 0), 1f, 0.62f, 8, 1, 0.035f, 5); return _whole = m.ToMesh("mamalyga"); } }
        /// <summary>Чугунный казан: внутри на уровне fill — каша.</summary>
        public static Mesh Pot(bool porridge)
        {
            _n = 0; var m = new MeshB(); var c = Palette.Hex(0x39435F); var d = Palette.Hex(0x222A42); m.Lathe(Vector3.zero, new[] { new Vector2(0, 0), new Vector2(0.45f, 0.02f), new Vector2(0.78f, 0.22f), new Vector2(0.92f, 0.55f), new Vector2(0.90f, 0.86f), new Vector2(0.96f, 0.92f), new Vector2(0.96f, 0.98f), new Vector2(0.86f, 0.98f) }, c, 26); m.Lathe(Vector3.zero, new[] { new Vector2(0.86f, 0.98f), new Vector2(0.84f, 0.80f), new Vector2(0.80f, 0.50f), new Vector2(0.55f, 0.18f), new Vector2(0, 0.12f) }, d, 26);
            for (int s = -1; s <= 1; s += 2) { m.At(new Vector3(s * 1.0f, 0.74f, 0), Quaternion.Euler(90, 0, 0)); m.Torus(Vector3.zero, 0.14f, 0.035f, c, 14, 6); m.Reset(); }
            if (porridge) { int b0 = m.V.Count; const int R = 5, S = 22; for (int j = 0; j <= R; j++) for (int i = 0; i <= S; i++) { float a = i * 2 * Mathf.PI / S, r = 0.86f * j / R; Vert(m, new Vector3(Mathf.Cos(a) * r, 0.74f + 0.03f * H((j == 0 ? 0 : i % S) * 7 + j * 131), Mathf.Sin(a) * r), Vector3.up, false); } for (int j = 0; j < R; j++) for (int i = 0; i < S; i++) { int a = b0 + j * (S + 1) + i; Tri(m, a, a + 1, a + S + 2); Tri(m, a, a + S + 2, a + S + 1); } }
            return m.ToMesh("pot");
        }
        public static Mesh One(float R, float h, float angle, int seg = 5) { if (Slots.Has("mamalyga_slice") && Mathf.Abs(angle - 0.75f) < 0.25f) return Slots.Solo("mamalyga_slice", new Vector3(R / 0.9f, h / 0.55f, R / 0.9f)); _n = 500; var m = new MeshB(); Wedge(m, Vector3.zero, R, h, -angle * 0.5f, angle * 0.5f, seg); return m.ToMesh("wedge"); }
        public static Mesh Sector(float R, float h, float a0, float a1) { _n = 900; var m = new MeshB(); Wedge(m, Vector3.zero, R, h, a0, a1, Mathf.Max(2, (int)((a1 - a0) * 5))); return m.ToMesh("sector"); }
    }
}
