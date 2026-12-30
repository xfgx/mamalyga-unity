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
        public float Clouds, Stars, Sun, Mood; // небо: облака, звёзды, солнце; Mood — сила цветного света
        static Palette Day(int d, int m, int l, int f, int s, int g, float clouds, float sun) { var p = P(d, m, l, f, s, g); p.Clouds = clouds; p.Sun = sun; return p; }
        static Palette Deep(int d, int m, int l, int f, int s, int g, float clouds, float stars) { var p = P(d, m, l, f, s, g); p.Clouds = clouds; p.Stars = stars; return p; }
        static Palette Club(int c, int f, int s) { var p = P(c, c, 0xFFFFFF, f, s, 0x35B7F5); p.Mood = 0.62f; p.Gate = H(c); return p; }
        static readonly Palette[] All = // по районам: Blocks, Village, Site, Park, Market, Night, Space. Воздух и небо; у вещей цвета свои
        {
            Day(0x56657A, 0xA9B6C4, 0xEAF4FC, 0xCBE2F3, 0x3E93DC, 0x1FA8F0, 0.50f, 1), Day(0x55663E, 0xA8BC84, 0xF6FBE6, 0xD3E8EC, 0x469EE0, 0x12B4F0, 0.44f, 1), Day(0x7A5F48, 0xCBB293, 0xFFF3DE, 0xCFDDE4, 0x5FA6DA, 0x24A6EA, 0.38f, 1), Day(0x6E5668, 0xC7A9BC, 0xFFF0F5, 0xD6E0F4, 0x5AAAF0, 0x3FA9FF, 0.52f, 1),
            Day(0x6E5B48, 0xC4AE92, 0xFFF4E0, 0xC9DFEA, 0x45A2DA, 0x12A8F0, 0.46f, 1), Deep(0x1A2148, 0x46528E, 0xB9C6FF, 0x34407E, 0x0D1236, 0x10C8F8, 0.40f, 0.9f), Deep(0x2B2748, 0x7D78A6, 0xE6E2FF, 0x4A4478, 0x0C0A22, 0x4FA8FF, 0, 1),
        };
        public static Palette For(Mamalyga.Core.District d) => All[(int)d];
        public static Palette Mix(Palette a, Palette b, float k) => new Palette { Dark = Color.Lerp(a.Dark, b.Dark, k), Mid = Color.Lerp(a.Mid, b.Mid, k), Light = Color.Lerp(a.Light, b.Light, k), Fog = Color.Lerp(a.Fog, b.Fog, k), Sky = Color.Lerp(a.Sky, b.Sky, k), Gate = Color.Lerp(a.Gate, b.Gate, k), Clouds = Mathf.Lerp(a.Clouds, b.Clouds, k), Stars = Mathf.Lerp(a.Stars, b.Stars, k), Sun = Mathf.Lerp(a.Sun, b.Sun, k), Mood = Mathf.Lerp(a.Mood, b.Mood, k) };
        /// <summary>Огни дискотеки: весь мир красится прожектором, цвета сменяются в такт.</summary>
        public static readonly Palette[] Disco = { Club(0xC46BFF, 0x6A2FC0, 0x2A1060), Club(0xFF6BB0, 0xB83274, 0x4A0E30), Club(0x5CD0FF, 0x2478B8, 0x0C2C54), Club(0xFFD45C, 0xB8842A, 0x4A2E0A) };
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
        /// <summary>Та же картинка, но стоит в мире: её загораживают предметы и съедает дымка.</summary>
        public static Material PicWorld(Texture2D t) { string k = "picw" + t.GetInstanceID(); bool n = !Cache.ContainsKey(k); var m = Get(k, "Mama/Pic"); if (n) { m.SetTexture("_MainTex", t); m.SetFloat("_ZTest", 4); } return m; }
        public static Material Soft { get { bool n = !Cache.ContainsKey("soft"); var m = Get("soft", "Mama/Flat"); if (n) { m.SetFloat("_Soft", 1); m.renderQueue = 2900; } return m; } }

        public static Palette Pal; public static bool Dark;
        /// <summary>Изгиб мира: вбок и по высоте, начинается за 15 м от камеры.</summary>
        public static void Bend(float x, float y, float camZ) { Shader.SetGlobalVector("_Bend", new Vector4(x, y, 0, 0)); Shader.SetGlobalVector("_BendO", new Vector4(0, 0, camZ, 0)); }
        public static void Apply(Palette p, Camera cam)
        {
            Pal = p; Shader.SetGlobalColor("_PalDark", p.Dark); Shader.SetGlobalColor("_PalMid", p.Mid); Shader.SetGlobalColor("_PalLight", p.Light); Shader.SetGlobalColor("_PalFog", p.Fog);
            Shader.SetGlobalColor("_PalSky", p.Sky); Shader.SetGlobalVector("_Mood", new Vector4(p.Mid.r, p.Mid.g, p.Mid.b, p.Mood)); Shader.SetGlobalVector("_FogP", new Vector4(34f, 1f / 82f, p.Stars > 0.5f ? 0.80f : 0.86f, 0)); if (cam) { cam.backgroundColor = p.Sky; Heaven(cam); }
        }

        static GameObject _sky; public static Transform Sun;
        /// <summary>Купол неба вокруг камеры.</summary>
        static void Heaven(Camera cam)
        {
            if (!_sky) { var b = new MeshB(); b.Ball(Vector3.zero, 205, Color.white, 20); _sky = Obj("sky", cam.transform, b.ToMesh("sky"), Get("sky", "Mama/Sky"), Vector3.zero, false); }
            SkyTick();
        }
        /// <summary>Облака плывут, солнце — там же, откуда светит лампа.</summary>
        public static void SkyTick() { Shader.SetGlobalVector("_SkyP", new Vector4(Pal.Clouds, Pal.Stars, Clock.UNow, Pal.Sun)); if (Sun) { var d = -Sun.forward; Shader.SetGlobalVector("_SkySun", new Vector4(d.x, d.y, d.z, 0)); } }

        public static GameObject Obj(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos = default, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos;
            if (mesh != null)
            {
                Slots.Seen(g, mesh); var more = Slots.Of(mesh); int k = 0; bool see = more != null && mat == ClaySee; if (more != null && mesh.vertexCount == 0) { mesh = more[0].mesh; mat = Slots.Mat(more[0].tex, see); shadows &= more[0].tex != Slots.Glass; k = 1; }
                Show(g, mesh, mat, shadows); if (more != null) for (; k < more.Count; k++) { var c = new GameObject("art"); c.transform.SetParent(g.transform, false); Show(c, more[k].mesh, Slots.Mat(more[k].tex, see), shadows && more[k].tex != Slots.Glass); }
            }
            return g;
        }
        static void Show(GameObject g, Mesh mesh, Material mat, bool shadows)
        {
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = true;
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
        /// <summary>Отметка «дальше — такая-то часть»: в игре ничего не делает, а при выгрузке для художника режет сетку на предметы.</summary>
        public List<(string name, int from)> Cuts = AllCuts ? new List<(string name, int from)>() : null; public static bool AllCuts; public void Cut(string name) => Cuts?.Add((name, T.Count));
        Color32 Dye(Color c) { if (!_own || c.a > 0.01f) return c; float k = c.r / 0.9f; return new Color(_paint.r * k, _paint.g * k, _paint.b * k, 1); }
        /// <summary>Вершина «как есть», в координатах сетки.</summary>
        public int Raw(Vector3 p, Vector3 n, Color c) { V.Add(p); N.Add(n); C.Add(Dye(c)); U.Add(new Vector4(0, Glow, (int)_tx, _tile)); return V.Count - 1; }
        public MeshB At(Vector3 p, Quaternion r = default, float s = 1) { _p = p; _r = r.x == 0 && r.y == 0 && r.z == 0 && r.w == 0 ? Quaternion.identity : r; _s = s; return this; }
        public MeshB Reset() => At(Vector3.zero);
        // готовые модели: на каждую картинку своя сетка с развёрткой, см. Slots
        public Dictionary<int, MeshB> Own; public List<Vector2> W; public bool Any => T.Count > 0 || Own != null; public Vector3 Place(Vector3 p) => _p + _r * (p * _s); public Vector3 Turn(Vector3 n) => _r * n;
        public MeshB Layer(int tex) { if (Own == null) Own = new Dictionary<int, MeshB>(); if (!Own.TryGetValue(tex, out var b)) Own[tex] = b = new MeshB { W = tex >= 0 ? new List<Vector2>() : null, Cuts = null }; return b; }
        int Add(Vector3 p, Vector3 n, Color c)
        {
            var w = _p + _r * (p * _s); V.Add(w); N.Add(_r * n); C.Add(Dye(c)); U.Add(new Vector4(Fix ? -1 : Bob > 0 ? Mathf.Max(0, w.y - BobBase) * Bob : 0, Glow, (int)_tx, _tile)); return V.Count - 1;
        }
        void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        /// <summary>Четырёхугольник; порядок a→b→c→d по часовой, если смотреть спереди.</summary>
        public MeshB Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col) => Quad(a, b, c, d, col, col);
        public MeshB Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ab, Color cd)
        {
            var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-14f) n = Vector3.Cross(c - a, d - a); /* треугольник: b и c в одной точке */ n = n.normalized; int i = Add(a, n, ab); Add(b, n, ab); Add(c, n, cd); Add(d, n, cd); Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3); return this;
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
        /// <summary>Косматая шапка: шар с неровностями, снизу темнее. Крона, куст, камень.</summary>
        public MeshB Lump(Vector3 c, Vector3 r, Color col, int seg, float seed, float amp = 0.13f, float low = 0.5f)
        {
            int rows = seg / 2 + 1, b0 = V.Count;
            for (int j = 0; j <= rows; j++)
            {
                float la = Mathf.PI * (j / (float)rows - 0.5f); float y = Mathf.Sin(la), cr = Mathf.Cos(la);
                for (int i = 0; i <= seg; i++) { float lo = (i % seg) * 2 * Mathf.PI / seg; var n = new Vector3(Mathf.Cos(lo) * cr, y, Mathf.Sin(lo) * cr); float w = Mathf.Sin(n.x * 4.7f + seed * 3.1f) * Mathf.Sin(n.z * 4.3f + seed * 1.7f) + 0.8f * Mathf.Sin(n.y * 6.1f + n.x * 2.3f + seed), d = 1 + amp * w, k = Mathf.Lerp(low, 1.10f, y * 0.5f + 0.5f) + 0.07f * w; Add(c + new Vector3(n.x * r.x, n.y * r.y, n.z * r.z) * d, new Vector3(n.x / r.x, n.y / r.y, n.z / r.z).normalized, new Color(Mathf.Clamp01(col.r * k), Mathf.Clamp01(col.g * k), Mathf.Clamp01(col.b * k), col.a)); }
            }
            Grid(b0, rows, seg + 1); return this;
        }
        /// <summary>Лоскут по формуле: точка от (u, v), гладкие нормали; both — видно с обеих сторон, изнанка темнее.</summary>
        public MeshB Sheet(System.Func<float, float, Vector3> f, int nu, int nv, System.Func<float, float, Color> col, bool both = false)
        {
            const float e = 0.004f; for (int s = 0; s < (both ? 2 : 1); s++)
            {
                int b0 = V.Count; for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++)
                    { float u = i / (float)nu, v = j / (float)nv; var du = f(Mathf.Min(1, u + e), v) - f(Mathf.Max(0, u - e), v); var dv = f(u, Mathf.Min(1, v + e)) - f(u, Mathf.Max(0, v - e)); var n = Vector3.Cross(dv, du); if (n.sqrMagnitude < 1e-14f) n = Vector3.up; n = n.normalized * (s == 0 ? 1 : -1); var c = col(Mathf.Min(u, 0.9999f), Mathf.Min(v, 0.9999f)); if (s == 1) c = new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, c.a); Add(f(u, v), n, c); }
                if (s == 0) Grid(b0, nv, nu + 1); else for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int a = b0 + j * (nu + 1) + i; Tri(a, a + nu + 2, a + nu + 1); Tri(a, a + 1, a + nu + 2); }
            }
            return this;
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
        /// <summary>Прямоугольник с картинкой.</summary>
        public MeshB Pic(float x0, float y0, float x1, float y1, Vector2 uv0, Vector2 uv1, Color32 c)
        {
            int b = V.Count; V.Add(new Vector3(x0, y0, 0)); V.Add(new Vector3(x0, y1, 0)); V.Add(new Vector3(x1, y1, 0)); V.Add(new Vector3(x1, y0, 0)); U.Add(uv0); U.Add(new Vector2(uv0.x, uv1.y)); U.Add(uv1); U.Add(new Vector2(uv1.x, uv0.y)); for (int q = 0; q < 4; q++) { N.Add(Vector3.back); C.Add(c); } T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3); return this;
        }
        public Mesh ToMesh(string name) { var m = new Mesh { name = name }; Fill(m); if (Own != null) Slots.Bind(m, Own, name); if (Slots.Recording && Cuts != null && Cuts.Count > 0) Slots.CutsOf[m.GetInstanceID()] = Cuts; return m; }
        public void Fill(Mesh m)
        {
#if PREVIEW
            m.Cuts = Cuts;
#endif
            m.Clear(); if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, U); if (W != null) m.uv2 = W.ToArray(); m.SetTriangles(T, 0); m.RecalculateBounds();
        }
    }
}
