using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Палитра уровня: мир всегда одного цвета. Первые три уровня — голубой из ролика.</summary>
    public struct Palette
    {
        public Color Dark, Mid, Light, Fog, Sky, Gate;
        static Color H(int rgb, float a = 1) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, a);
        public static Color Hex(int rgb, float a = 1) => H(rgb, a);
        static Palette P(int d, int m, int l, int f, int s, int g) => new Palette { Dark = H(d), Mid = H(m), Light = H(l), Fog = H(f), Sky = H(s), Gate = H(g) };
        static readonly Palette[] All = // по районам: Blocks, Village, Site, Park, Market, Night, Space
        {
            P(0x2F74DB, 0x74B6F9, 0xD9F0FF, 0x7EBEFA, 0x2FA3F6, 0x16BEFF), P(0x2B9A62, 0x7FDDA0, 0xE9FFE6, 0x97E8B3, 0x3FC77C, 0x12C4F0), P(0xD8653F, 0xFFB38A, 0xFFF0DF, 0xFFBE98, 0xFF8F5E, 0x35B7F5), P(0xD14C86, 0xFFA0C6, 0xFFEAF3, 0xFFAFD0, 0xFF76AE, 0x3FB4FF),
            P(0x1C9C8E, 0x6FDCC6, 0xDDFFF4, 0x80E2CF, 0x23C4AE, 0x12B4F8), P(0x141C58, 0x4152BE, 0xA3B4FF, 0x2F3C9C, 0x1A2266, 0x10D8FF), P(0x4A31A8, 0x9A80EE, 0xEBE2FF, 0x7458CC, 0x2C1C6C, 0x4FA8FF),
        };
        public static Palette For(Mamalyga.Core.District d) => All[(int)d];
        public static Palette Mix(Palette a, Palette b, float k) => new Palette { Dark = Color.Lerp(a.Dark, b.Dark, k), Mid = Color.Lerp(a.Mid, b.Mid, k), Light = Color.Lerp(a.Light, b.Light, k), Fog = Color.Lerp(a.Fog, b.Fog, k), Sky = Color.Lerp(a.Sky, b.Sky, k), Gate = a.Gate };
        /// <summary>Огни дискотеки: четыре ярких мира, сменяются в такт.</summary>
        public static readonly Palette[] Disco = { P(0x6A1FD0, 0xC46BFF, 0xF6DCFF, 0xB05CF5, 0x7A2BE8, 0x35B7F5), P(0xD01F6A, 0xFF6BB0, 0xFFE0EE, 0xFF5CA0, 0xF02B80, 0x35B7F5), P(0x1F7AD0, 0x5CD0FF, 0xDCF8FF, 0x40C0FF, 0x1F90F0, 0x35B7F5), P(0xD0901F, 0xFFD45C, 0xFFF7DC, 0xFFC640, 0xF5A21F, 0x35B7F5) };
    }

    /// <summary>Материалы и общие параметры шейдеров.</summary>
    public static class Kit
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Material Get(string key, string shader)
        {
            if (Cache.TryGetValue(key, out var m) && m) return m;
            m = new Material(Shader.Find(shader)); Cache[key] = m; return m;
        }
        public static Material Clay { get { var m = Get("clay", "Mama/Clay"); return m; } }
        /// <summary>Та же глина, но тает между камерой и героем (двор, кусты, улицы).</summary>
        public static Material ClaySee { get { bool n = !Cache.ContainsKey("claysee"); var m = Get("claysee", "Mama/Clay"); if (n) m.EnableKeyword("SEE_ON"); return m; } }
        public static void See(Vector3 p, bool on) => Shader.SetGlobalVector("_See", new Vector4(p.x, p.y, p.z, on ? 1 : 0));
        public static Material NewClay(Color c, float gloss = 0.25f) { var m = new Material(Shader.Find("Mama/Clay")); m.SetColor("_Color", c); m.SetFloat("_Gloss", gloss); return m; }
        public static Material Flat { get { return Get("flat", "Mama/Flat"); } }
        public static Material FlatUi { get { bool n = !Cache.ContainsKey("flatui"); var m = Get("flatui", "Mama/Flat"); if (n) m.SetFloat("_ZTest", 8); return m; } }
        /// <summary>Прямоугольники интерфейса и картинки (иконки, портреты).</summary>
        public static Material Box { get { return Get("uibox", "Mama/Ui"); } }
        public static Material Pic(Texture2D t) { string k = "pic" + t.GetInstanceID(); bool n = !Cache.ContainsKey(k); var m = Get(k, "Mama/Pic"); if (n) m.SetTexture("_MainTex", t); return m; }
        public static Material Soft { get { bool n = !Cache.ContainsKey("soft"); var m = Get("soft", "Mama/Flat"); if (n) { m.SetFloat("_Soft", 1); m.renderQueue = 2900; } return m; } }

        public static Palette Pal; public static bool Dark;
        /// <summary>Изгиб мира: вбок и по высоте, начинается за 15 м от камеры.</summary>
        public static void Bend(float x, float y, float camZ) { Shader.SetGlobalVector("_Bend", new Vector4(x, y, 0, 0)); Shader.SetGlobalVector("_BendO", new Vector4(0, 0, camZ, 0)); }
        public static void Apply(Palette p, Camera cam)
        {
            Pal = p; Shader.SetGlobalColor("_PalDark", p.Dark); Shader.SetGlobalColor("_PalMid", p.Mid); Shader.SetGlobalColor("_PalLight", p.Light); Shader.SetGlobalColor("_PalFog", p.Fog);
            Shader.SetGlobalVector("_FogP", new Vector4(24f, 1f / 62f, 0.92f, 0)); if (cam) cam.backgroundColor = p.Sky;
        }

        public static GameObject Obj(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos = default, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos;
            if (mesh != null)
            {
                g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = true;
            }
            return g;
        }
        public static void Layer(GameObject g, int layer) { g.layer = layer; foreach (Transform t in g.transform) Layer(t.gameObject, layer); }

        static Mesh _blob;
        /// <summary>Мягкое пятно под ногами — «привязывает» героя к дороге даже без теней.</summary>
        public static GameObject Blob(Transform parent, float size)
        {
            if (_blob == null) { var b = new MeshB(); b.Disc(Vector3.zero, 1, new Color(1, 1, 1, 1), true); _blob = b.ToMesh("blob"); }
            var g = Obj("blob", parent, _blob, Soft, new Vector3(0, 0.03f, 0), false); g.transform.localScale = new Vector3(size, 1, size);
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", new Color(0.05f, 0.2f, 0.55f, 0.42f)); g.GetComponent<MeshRenderer>().SetPropertyBlock(mpb); return g;
        }
        /// <summary>Тон палитры (0 тёмный … 1 светлый).</summary>
        public static Color Tone(float t) => new Color(t, 0, 0, 0);
    }

    /// <summary>Сборщик мягких скруглённых форм: одна сетка — много деталей.</summary>
    public sealed class MeshB
    {
        public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector3> N = new List<Vector3>(); public readonly List<Color32> C = new List<Color32>();
        public readonly List<Vector4> U = new List<Vector4>(); // такт, свечение, фактура, повторов на метр (минус — повернуть на 90°)
        public readonly List<int> T = new List<int>();
        Vector3 _p = Vector3.zero; Quaternion _r = Quaternion.identity; float _s = 1;
        public float BobBase = 0, Bob = 0, Glow = 0; public bool Fix; Tx _tx; float _tile; Color _paint; bool _own; // Fix — эту часть не перекрашивает материал
        // Bob > 0 — вершины подпрыгивают в такт пропорционально высоте над BobBase

        /// <summary>Чем покрыто всё, что рисуется дальше. paint — краска для деталей, заданных тоном (Kit.Tone: 0.9 — сама краска, меньше — темнее); k — во сколько раз крупнее обычного; turn — рисунок поперёк.</summary>
        public MeshB Mat(Tx t, int paint = -1, float k = 1, bool turn = false) { _tx = t; _tile = t == Tx.None ? 0 : (turn ? -1 : 1) / (Tex.Size[(int)t] * k); _own = paint >= 0; if (_own) _paint = Palette.Hex(paint); return this; }
        Color32 Dye(Color c) { if (!_own || c.a > 0.01f) return c; float k = c.r / 0.9f; return new Color(_paint.r * k, _paint.g * k, _paint.b * k, 1); }
        /// <summary>Вершина «как есть», в координатах сетки.</summary>
        public int Raw(Vector3 p, Vector3 n, Color c) { V.Add(p); N.Add(n); C.Add(Dye(c)); U.Add(new Vector4(0, Glow, (int)_tx, _tile)); return V.Count - 1; }
        public MeshB At(Vector3 p, Quaternion r = default, float s = 1) { _p = p; _r = r.x == 0 && r.y == 0 && r.z == 0 && r.w == 0 ? Quaternion.identity : r; _s = s; return this; }
        public MeshB Reset() => At(Vector3.zero);
        int Add(Vector3 p, Vector3 n, Color c)
        {
            var w = _p + _r * (p * _s); V.Add(w); N.Add(_r * n); C.Add(Dye(c)); U.Add(new Vector4(Fix ? -1 : Bob > 0 ? Mathf.Max(0, w.y - BobBase) * Bob : 0, Glow, (int)_tx, _tile)); return V.Count - 1;
        }
        void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        /// <summary>Четырёхугольник; порядок a→b→c→d по часовой, если смотреть спереди.</summary>
        public MeshB Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col) => Quad(a, b, c, d, col, col);
        public MeshB Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ab, Color cd)
        {
            var n = Vector3.Cross(b - a, c - a).normalized; int i = Add(a, n, ab); Add(b, n, ab); Add(c, n, cd); Add(d, n, cd); Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3); return this;
        }

        /// <summary>Скруглённый брусок: центр, полный размер, радиус фаски, сегменты фаски.</summary>
        public MeshB Box(Vector3 c, Vector3 size, float r, Color col, int s = 2)
        {
            var h = size * 0.5f; r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.999f);
            if (r <= 0.0005f)
            {
                Vector3 X = new Vector3(h.x, 0, 0), Y = new Vector3(0, h.y, 0), Z = new Vector3(0, 0, h.z);
                Quad(c - X - Y - Z, c - X + Y - Z, c + X + Y - Z, c + X - Y - Z, col); Quad(c + X - Y + Z, c + X + Y + Z, c - X + Y + Z, c - X - Y + Z, col);
                Quad(c - X - Y + Z, c - X + Y + Z, c - X + Y - Z, c - X - Y - Z, col); Quad(c + X - Y - Z, c + X + Y - Z, c + X + Y + Z, c + X - Y + Z, col);
                Quad(c - X + Y - Z, c - X + Y + Z, c + X + Y + Z, c + X + Y - Z, col); Quad(c - X - Y + Z, c - X - Y - Z, c + X - Y - Z, c + X - Y + Z, col); return this;
            }
            int cols = 4 * (s + 1), rows = 2 * (s + 1), b0 = V.Count; var inner = h - new Vector3(r, r, r);
            for (int j = 0; j < rows; j++)
            {
                bool top = j > s; float la = (top ? (j - s - 1) : (j - s)) * (90f / s) * Mathf.Deg2Rad; float cy = Mathf.Sin(la), cr = Mathf.Cos(la);
                for (int i = 0; i < cols; i++)
                {
                    int q = i / (s + 1); float lo = (q * 90f + (i % (s + 1)) * (90f / s)) * Mathf.Deg2Rad; var n = new Vector3(Mathf.Cos(lo) * cr, cy, Mathf.Sin(lo) * cr);
                    float sx = q == 0 || q == 3 ? 1 : -1, sz = q < 2 ? 1 : -1; Add(c + n * r + new Vector3(sx * inner.x, top ? inner.y : -inner.y, sz * inner.z), n, col);
                }
            }
            for (int j = 0; j < rows - 1; j++) for (int i = 0; i < cols; i++) { int a = b0 + j * cols + i, b = b0 + j * cols + (i + 1) % cols; Tri(a, a + cols, b + cols); Tri(a, b + cols, b); }
            int tp = b0 + (rows - 1) * cols, k = s + 1; Tri(tp, tp + 3 * k, tp + 2 * k); Tri(tp, tp + 2 * k, tp + k); Tri(b0, b0 + k, b0 + 2 * k); Tri(b0, b0 + 2 * k, b0 + 3 * k);
            return this;
        }

        public MeshB Ball(Vector3 c, float r, Color col, int seg = 14) => Ball(c, new Vector3(r, r, r), col, seg);
        public MeshB Ball(Vector3 c, Vector3 r, Color col, int seg = 14)
        {
            int rows = seg / 2 + 1, b0 = V.Count;
            for (int j = 0; j <= rows; j++)
            {
                float la = Mathf.PI * (j / (float)rows - 0.5f); float y = Mathf.Sin(la), cr = Mathf.Cos(la);
                for (int i = 0; i <= seg; i++) { float lo = i * 2 * Mathf.PI / seg; var n = new Vector3(Mathf.Cos(lo) * cr, y, Mathf.Sin(lo) * cr); Add(c + new Vector3(n.x * r.x, n.y * r.y, n.z * r.z), new Vector3(n.x / r.x, n.y / r.y, n.z / r.z).normalized, col); }
            }
            Grid(b0, rows, seg + 1); return this;
        }
        void Grid(int b0, int rows, int cols) { for (int j = 0; j < rows; j++) for (int i = 0; i < cols - 1; i++) { int a = b0 + j * cols + i; Tri(a, a + cols, a + cols + 1); Tri(a, a + cols + 1, a + 1); } }

        /// <summary>Тело вращения вокруг оси Y. Профиль снизу вверх: x — радиус, y — высота; резкие углы — повтор точки.</summary>
        public MeshB Lathe(Vector3 c, IList<Vector2> prof, Color col, int seg = 18, IList<Color> cols = null)
        {
            int b0 = V.Count, n = prof.Count;
            for (int j = 0; j < n; j++)
            {
                Vector2 a = prof[Mathf.Max(0, j - 1)], b = prof[Mathf.Min(n - 1, j + 1)]; if (j > 0 && (prof[j] - prof[j - 1]).sqrMagnitude < 1e-8f) a = prof[j]; if (j < n - 1 && (prof[j + 1] - prof[j]).sqrMagnitude < 1e-8f) b = prof[j];
                var d = b - a; if (d.sqrMagnitude < 1e-10f) d = new Vector2(0, 1); var nn = new Vector2(d.y, -d.x).normalized;
                for (int i = 0; i <= seg; i++) { float lo = i * 2 * Mathf.PI / seg; float cx = Mathf.Cos(lo), sz = Mathf.Sin(lo); Add(c + new Vector3(cx * prof[j].x, prof[j].y, sz * prof[j].x), new Vector3(cx * nn.x, nn.y, sz * nn.x), cols != null ? cols[j] : col); }
            }
            Grid(b0, n - 1, seg + 1); return this;
        }
        /// <summary>Цилиндр с фаской от a до b.</summary>
        public MeshB Cyl(Vector3 a, Vector3 b, float ra, float rb, float bevel, Color col, int seg = 18)
        {
            float h = (b - a).magnitude; bevel = Mathf.Min(bevel, Mathf.Min(h * 0.49f, Mathf.Min(ra, rb) * 0.99f)); float k = 0.3f;
            var pr = new List<Vector2> { new Vector2(0, 0), new Vector2(ra - bevel, 0), new Vector2(ra - bevel, 0), new Vector2(ra - bevel * k, bevel * k), new Vector2(ra, bevel), new Vector2(rb, h - bevel), new Vector2(rb - bevel * k, h - bevel * k), new Vector2(rb - bevel, h), new Vector2(rb - bevel, h), new Vector2(0, h) };
            Vector3 p0 = _p; var r0 = _r; float s0 = _s; At(p0 + r0 * (a * s0), r0 * Quaternion.FromToRotation(Vector3.up, (b - a) / h), s0); Lathe(Vector3.zero, pr, col, seg); At(p0, r0, s0); return this;
        }
        public MeshB Torus(Vector3 c, float R, float r, Color col, int seg = 24, int ring = 8)
        {
            int b0 = V.Count; for (int j = 0; j <= ring; j++) { float a = -j * 2 * Mathf.PI / ring; for (int i = 0; i <= seg; i++) { float lo = i * 2 * Mathf.PI / seg; var n = new Vector3(Mathf.Cos(lo) * Mathf.Cos(a), -Mathf.Sin(a), Mathf.Sin(lo) * Mathf.Cos(a)); Add(c + new Vector3(Mathf.Cos(lo) * R, 0, Mathf.Sin(lo) * R) + n * r, n, col); } }
            Grid(b0, ring, seg + 1); return this;
        }
        /// <summary>Горизонтальный диск; mask — uv для круглой маски шейдера Flat.</summary>
        public MeshB Disc(Vector3 c, float r, Color col, bool mask = false)
        {
            int i = V.Count; for (int k = 0; k < 4; k++) { float x = k == 0 || k == 1 ? -1 : 1, z = k == 1 || k == 2 ? 1 : -1; V.Add(_p + _r * ((c + new Vector3(x * r, 0, z * r)) * _s)); N.Add(_r * Vector3.up); C.Add(col); U.Add(mask ? new Vector4(x, z, 0, 0) : new Vector4(0, 0, 0, 0)); }
            Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3); return this;
        }

        // --- плоские фигуры интерфейса (плоскость XY)
        public MeshB Round(float cx, float cy, float w, float h, float r, Color top, Color bottom, int s = 7)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f); int c0 = V.Count; V.Add(new Vector3(cx, cy, 0)); N.Add(Vector3.back); C.Add(Color.Lerp(bottom, top, 0.5f)); U.Add(new Vector4(0, 0, 0, 0)); int n = 0;
            for (int q = 0; q < 4; q++) for (int i = 0; i <= s; i++)
                { float a = (90 - q * 90 - i * 90f / s) * Mathf.Deg2Rad; float sx = q == 0 || q == 1 ? 1 : -1, sy = q == 0 || q == 3 ? 1 : -1; float y = sy * (h * 0.5f - r) + Mathf.Sin(a) * r; V.Add(new Vector3(cx + sx * (w * 0.5f - r) + Mathf.Cos(a) * r, cy + y, 0)); N.Add(Vector3.back); C.Add(Color.Lerp(bottom, top, y / h + 0.5f)); U.Add(new Vector4(0, 0, 0, 0)); n++; }
            for (int i = 0; i < n; i++) Tri(c0, c0 + 1 + i, c0 + 1 + (i + 1) % n); return this;
        }
        public MeshB RingXY(float r0, float r1, Color c, int seg = 48, float from = 0, float to = 1)
        {
            int b = V.Count; for (int i = 0; i <= seg; i++) { float a = Mathf.PI * 0.5f - Mathf.Lerp(from, to, i / (float)seg) * 2 * Mathf.PI; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); V.Add(d * r0); V.Add(d * r1); for (int k = 0; k < 2; k++) { N.Add(Vector3.back); C.Add(c); U.Add(new Vector4(0, 0, 0, 0)); } }
            for (int i = 0; i < seg; i++) { int k = b + i * 2; Tri(k, k + 1, k + 3); Tri(k, k + 3, k + 2); } return this;
        }

        /// <summary>Скруглённый прямоугольник интерфейса: форму, мягкий край и обводку считает шейдер Mama/Ui, поэтому углы гладкие на любом экране.</summary>
        public MeshB Pill(float w, float h, float r, Color top, Color bottom, float soft = 0, float stroke = 0)
        {
            float hx = w * 0.5f, hy = h * 0.5f, e = Mathf.Max(3, soft + 2); r = Mathf.Min(r, Mathf.Min(hx, hy)); int b = V.Count; for (int k = 0; k < 4; k++) { float x = (k == 0 || k == 1 ? -1 : 1) * (hx + e), y = (k == 1 || k == 2 ? 1 : -1) * (hy + e); V.Add(new Vector3(x, y, 0)); N.Add(new Vector3(hx, hy, r)); C.Add(Color.LerpUnclamped(bottom, top, y / h + 0.5f)); U.Add(new Vector4(x, y, soft, stroke)); } Tri(b, b + 1, b + 2); Tri(b, b + 2, b + 3); return this;
        }
        public Mesh ToMesh(string name) { var m = new Mesh { name = name }; Fill(m); return m; }
        public void Fill(Mesh m)
        {
            m.Clear(); if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateBounds();
        }
    }
}
