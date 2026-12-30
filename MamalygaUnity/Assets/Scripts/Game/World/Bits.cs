using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Детали мира из настоящих материалов: стены, окна, двери, крыши, деревья, заборы, ящики. Из них собраны и дворы, и здания подработок.
    /// Всё пишется в одну сетку: один материал на весь мир, фактура выбирается по вершинам.</summary>
    public static class Bits
    {
        public static readonly Vector3 Vu = Vector3.up, Rt = new Vector3(1, 0, 0), Fw = new Vector3(0, 0, 1);
        public static Color C(int rgb) => Palette.Hex(rgb);
        public static Color K(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);
        /// <summary>Случайное 0…1 от места: одинаковое при каждом запуске.</summary>
        public static float H(float a, float b = 0) { float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return s - Mathf.Floor(s); }

        // ---------------------------------------------------------------- поверхности
        /// <summary>Пол, нарезанный вдоль z: иначе изгиб мира его сломает.</summary>
        public static void Floor(MeshB m, float x0, float x1, float y, float z0, float z1, Color c, float step = 5) { int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step)); float l = (z1 - z0) / n; for (int i = 0; i < n; i++) { float a = z0 + i * l, b = a + l; m.Quad(new Vector3(x0, y, a), new Vector3(x0, y, b), new Vector3(x1, y, b), new Vector3(x1, y, a), c); } }
        /// <summary>Стена вдоль z, смотрит в сторону face; книзу темнее.</summary>
        public static void Side(MeshB m, float x, float y0, float y1, float z0, float z1, int face, Color top, Color low, float step = 5)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step)); float l = (z1 - z0) / n; for (int i = 0; i < n; i++) { float a = z0 + i * l, b = a + l; Vector3 A = new Vector3(x, y1, a), B = new Vector3(x, y1, b), A0 = new Vector3(x, y0, a), B0 = new Vector3(x, y0, b); if (face > 0) m.Quad(A, B, B0, A0, top, low); else m.Quad(B, A, A0, B0, top, low); }
        }
        /// <summary>Стена: o — середина низа, r — вправо, если смотреть снаружи. У земли потемнение.</summary>
        public static void Wall(MeshB m, Vector3 o, Vector3 r, float w, float h, Color c, float ao = 0.72f)
        {
            Vector3 l = o - r * (w * 0.5f), q = o + r * (w * 0.5f); float b = Mathf.Min(h, 0.7f); m.Quad(l + Vu * b, q + Vu * b, q, l, c, K(c, ao)); if (h > b) m.Quad(l + Vu * h, q + Vu * h, q + Vu * b, l + Vu * b, K(c, 1.03f), c);
        }
        /// <summary>Четыре стены коробки.</summary>
        public static void Walls(MeshB m, Vector3 o, float w, float h, float d, Color c, float ao = 0.72f) { Wall(m, o - Fw * (d * 0.5f), Rt, w, h, c, ao); Wall(m, o + Fw * (d * 0.5f), -Rt, w, h, K(c, 0.94f), ao); Wall(m, o + Rt * (w * 0.5f), Fw, d, h, K(c, 0.97f), ao); Wall(m, o - Rt * (w * 0.5f), -Fw, d, h, K(c, 0.97f), ao); }
        /// <summary>Прямоугольник на стене: c — центр, r и u — полуразмеры, off — насколько выступает.</summary>
        public static void Plate(MeshB m, Vector3 c, Vector3 r, Vector3 u, float off, Color top, Color bot) { c += Vector3.Cross(Vu, r).normalized * off; m.Quad(c - r + u, c + r + u, c + r - u, c - r - u, top, bot); }
        public static void Plate(MeshB m, Vector3 c, Vector3 r, Vector3 u, float off, Color col) => Plate(m, c, r, u, off, col, col);
        /// <summary>Брусок без фасок: дешёвый, для мелочей и дальнего плана.</summary>
        public static void Bar(MeshB m, Vector3 c, Vector3 s, Color col) => m.Box(c, s, 0, col);

        // ---------------------------------------------------------------- мелочь отдельно от крупного
        static MeshB[] _fine; static float _fineZ;
        /// <summary>Пока собирается район: мелкие детали уходят в отдельные сетки (ближняя и дальняя половина куска), их видно только рядом с героем.</summary>
        public static void FineInto(MeshB[] two, float midZ) { _fine = two; _fineZ = midZ; }
        public static MeshB Fine(MeshB m, float z) => _fine == null ? m : _fine[z < _fineZ ? 0 : 1];
        /// <summary>Так далеко от дороги мелочь не разглядеть.</summary>
        public static bool Remote(float x) => _fine != null && Mathf.Abs(x) > 27;

        // ---------------------------------------------------------------- окна и двери
        /// <summary>Окно: рама, стекло с отражением неба, занавески, отлив. lit — светится изнутри.</summary>
        public static void Window(MeshB m, Vector3 c, Vector3 r, float hw, float hh, Color frame, Color sky, bool lit, float seed, bool sill = true)
        {
            var n = Vector3.Cross(Vu, r); float k = H(seed, hw); m.Mat(Tx.None); Plate(m, c, r * (hw + 0.09f), Vu * (hh + 0.09f), 0.03f, frame, K(frame, 0.86f)); bool rm = Remote(c.x); var big = m; Color a = Color.Lerp(sky, Color.white, 0.35f), b = Color.Lerp(sky, C(0x1E3246), 0.72f); if (lit) { a = k < 0.7f ? C(0xFFD98A) : k < 0.85f ? C(0xFF9AD8) : C(0x9CE8FF); b = K(a, 0.80f); m.Glow = 0.85f; }
            Plate(m, c, r * hw, Vu * hh, 0.045f, a, b); m.Glow = 0; if (rm) { Plate(m, c, r * 0.035f, Vu * hh, 0.066f, frame); return; } m = Fine(m, c.z); m.Mat(Tx.None); if (!lit) { var w = r * (hw * 0.34f); var s = Color.Lerp(a, Color.white, 0.45f); var q = c + n * 0.052f + r * (hw * (k - 0.5f) * 0.6f); m.Quad(q - w + r * (hw * 0.24f) + Vu * hh, q + w * 0.4f + r * (hw * 0.24f) + Vu * hh, q + w * 0.4f - r * (hw * 0.30f) - Vu * hh, q - w - r * (hw * 0.30f) - Vu * hh, s, Color.Lerp(b, s, 0.35f)); }
            if (k > 0.42f) { var cu = k > 0.8f ? C(0xF3E3C8) : k > 0.6f ? C(0xE9EEF2) : C(0xE8C9B8); if (lit) cu = K(a, 0.86f); m.Glow = lit ? 0.5f : 0; for (int s = -1; s <= 1; s += 2) Plate(m, c + r * (s * hw * 0.76f), r * (hw * 0.24f), Vu * hh, 0.058f, cu, K(cu, 0.80f)); m.Glow = 0; } // занавески
            Plate(m, c, r * 0.032f, Vu * hh, 0.066f, frame); if (hh > 0.62f) Plate(m, c + Vu * (hh * 0.32f), r * hw, Vu * 0.026f, 0.067f, frame);
            if (sill) { var p = c - Vu * (hh + 0.10f) + n * 0.10f; m.Quad(p - r * (hw + 0.14f) - n * 0.09f, p - r * (hw + 0.14f) + n * 0.09f - Vu * 0.03f, p + r * (hw + 0.14f) + n * 0.09f - Vu * 0.03f, p + r * (hw + 0.14f) - n * 0.09f, K(frame, 1.05f)); Plate(big, p - Vu * 0.06f, r * (hw + 0.14f), Vu * 0.035f, 0.088f, K(frame, 0.78f)); if (n.z < 0.5f && k < 0.16f) { m.Mat(Tx.Leaf); for (int i = -1; i <= 1; i++) m.Lump(p + r * (i * hw * 0.55f) + Vu * 0.12f + n * 0.04f, new Vector3(0.15f, 0.13f, 0.15f), C(0x5C9A3E), 6, seed + i); m.Mat(Tx.None); for (int i = -2; i <= 2; i++) m.Ball(p + r * (i * hw * 0.36f) + Vu * (0.20f + 0.03f * (i & 1)) + n * 0.10f, 0.045f, i % 2 == 0 ? C(0xE8475A) : C(0xFFD24A), 5); } } // цветы на окне
        }
        /// <summary>Дверь с филёнками, ручкой и косяком. o — середина низа.</summary>
        public static void Door(MeshB m, Vector3 o, Vector3 r, float w, float h, Color c, Color frame, Tx t = Tx.Wood)
        {
            m.Mat(Tx.None); Plate(m, o + Vu * (h * 0.5f + 0.05f), r * (w * 0.5f + 0.11f), Vu * (h * 0.5f + 0.05f), 0.03f, frame, K(frame, 0.8f)); m.Mat(t, -1, 0.8f, true); Plate(m, o + Vu * (h * 0.5f), r * (w * 0.5f), Vu * (h * 0.5f), 0.05f, c, K(c, 0.82f)); for (int i = 0; i < 2; i++) Plate(m, o + Vu * (h * (i == 0 ? 0.26f : 0.70f)), r * (w * 0.33f), Vu * (h * (i == 0 ? 0.17f : 0.20f)), 0.062f, K(c, 0.74f), K(c, 0.90f)); m.Mat(Tx.None); m.Ball(o + Vu * (h * 0.47f) + r * (w * 0.36f) + Vector3.Cross(Vu, r) * 0.11f, 0.05f, C(0xD9B24A), 7);
        }

        // ---------------------------------------------------------------- крыши
        /// <summary>Двускатная крыша с коньком вдоль X: скаты, фронтоны, подшивка. c — центр верха стен.</summary>
        public static void Gable(MeshB m, Vector3 c, float w, float h, float d, float over, Tx roof, Color rc, Tx wall, Color wc)
        {
            float hw = w * 0.5f, hd = d * 0.5f, hx = hw + over, hz = hd + over, drop = h * over / hd; Vector3 rl = c + new Vector3(-hx, h, 0), rr = c + new Vector3(hx, h, 0); m.Mat(roof);
            Vector3 fl = c + new Vector3(-hx, -drop, -hz), fr = c + new Vector3(hx, -drop, -hz), bl = c + new Vector3(-hx, -drop, hz), br = c + new Vector3(hx, -drop, hz); m.Quad(rl, rr, fr, fl, K(rc, 1.06f), K(rc, 0.90f)); m.Quad(rr, rl, bl, br, K(rc, 0.94f), K(rc, 0.80f));
            m.Mat(wall); m.Quad(c + new Vector3(-hw, 0, hd), c + new Vector3(-hw, h, 0), c + new Vector3(-hw, h, 0), c + new Vector3(-hw, 0, -hd), wc); m.Quad(c + new Vector3(hw, 0, -hd), c + new Vector3(hw, h, 0), c + new Vector3(hw, h, 0), c + new Vector3(hw, 0, hd), wc);
            m.Mat(Tx.None); var t = new Vector3(0, -0.13f, 0); var e = C(0xF1ECE2); m.Quad(fl, fr, fr + t, fl + t, e, K(e, 0.8f)); m.Quad(br, bl, bl + t, br + t, e, K(e, 0.8f)); m.Quad(rl, fl, fl + t, rl + t, e); m.Quad(bl, rl, rl + t, bl + t, e); m.Quad(fr, rr, rr + t, fr + t, e); m.Quad(rr, br, br + t, rr + t, e);
            var dk = K(wc, 0.45f); m.Quad(fl + t, fr + t, rr + t, rl + t, dk); m.Quad(rl + t, rr + t, br + t, bl + t, dk); m.Mat(roof); m.Cyl(rl + Vu * 0.02f, rr + Vu * 0.02f, 0.10f, 0.10f, 0.02f, K(rc, 0.82f), 7);
        }
        public static void Chimney(MeshB m, Vector3 p, float h) { m.Mat(Tx.Brick, -1, 0.6f); Bar(m, p + Vu * (h * 0.5f), new Vector3(0.55f, h, 0.55f), C(0xB4604A)); m.Mat(Tx.Concrete); Bar(m, p + Vu * (h + 0.05f), new Vector3(0.70f, 0.12f, 0.70f), C(0xA39C92)); m.Mat(Tx.None); }

        // ---------------------------------------------------------------- зелень
        /// <summary>Дерево: ствол с корой и крона из нескольких косматых шапок. kind: 0 клён, 1 берёза, 2 ель, 3 тополь, 4 цветущее.</summary>
        public static void Tree(MeshB m, Vector3 p, float k, int kind, float dim = 1, bool far = false)
        { if (!(far && k > 1.6f) && Slots.Put(m, new[] { "tree_maple", "tree_birch", "tree_spruce", "tree_poplar", "tree_blossom" }[kind], p, H(p.x, p.z) * 360, k, 0.035f, false, far && dim > 0.9f ? 1 : 1)) return;
            float s = H(p.x, p.z) * 40; int seg = far ? 7 : 9; m.BobBase = p.y; m.Bob = 0.035f; Color bark = K(kind == 1 ? C(0xE9E5DC) : C(0x7C6350), dim), leaf = K(kind == 1 ? C(0x9CBF55) : kind == 2 ? C(0x3F7A4C) : kind == 3 ? C(0x6E9E45) : kind == 4 ? C(0xF2A9C4) : H(s) < 0.2f ? C(0xB5A33E) : C(0x6B9E42), dim * (0.92f + 0.16f * H(s, 3)));
            if (kind == 2) { m.Mat(Tx.Bark); m.Cyl(p, p + Vu * 0.9f * k, 0.15f * k, 0.12f * k, 0.02f, bark, 7); m.Mat(Tx.Leaf, -1, 1.2f); for (int i = 0; i < 4; i++) { float y = (0.55f + i * 0.85f) * k, r = (1.25f - i * 0.27f) * k; m.Lathe(p + Vu * y, new[] { new Vector2(r * 0.25f, 0.10f * k), new Vector2(r, 0), new Vector2(r * 0.62f, 0.52f * k), new Vector2(r * 0.16f, 1.20f * k), new Vector2(0, 1.28f * k) }, leaf, far ? 8 : 11, new[] { K(leaf, 0.45f), K(leaf, 0.72f), K(leaf, 0.95f), K(leaf, 1.15f), K(leaf, 1.2f) }); } m.Bob = 0; m.Mat(Tx.None); return; }
            float h = (kind == 3 ? 1.1f : 1.75f) * k; m.Mat(Tx.Bark, -1, kind == 1 ? 0.7f : 1); m.Cyl(p, p + new Vector3(0.10f * k * Mathf.Sin(s), h + 0.5f * k, 0.08f * k * Mathf.Cos(s)), (kind == 1 ? 0.11f : 0.17f) * k, 0.07f * k, 0.02f, bark, 8);
            if (kind == 1) { m.Mat(Tx.None); for (int i = 0; i < 5; i++) { float a = i * 2.1f + s, y = (0.3f + i * 0.32f) * k; m.At(p + new Vector3(Mathf.Cos(a) * 0.10f * k, y, Mathf.Sin(a) * 0.10f * k)).Ball(Vector3.zero, new Vector3(0.045f, 0.018f, 0.045f) * k, K(C(0x3A3A3A), dim), 5); } m.Reset(); }
            m.Mat(Tx.Leaf); if (kind == 3) { m.Lump(p + Vu * 2.9f * k, new Vector3(0.72f, 2.15f, 0.72f) * k, leaf, seg + 1, s, 0.10f, 0.50f); m.Lump(p + new Vector3(0.18f, 1.9f, -0.12f) * k, new Vector3(0.66f, 1.2f, 0.66f) * k, leaf, seg, s + 2, 0.12f, 0.45f); m.Bob = 0; m.Mat(Tx.None); return; }
            int n = far ? 2 : 5; for (int i = 0; i < n; i++) { float a = i * 2.4f + s, q = i == 0 ? 0 : 0.62f; var c = p + new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q) * k + Vu * ((i == 0 ? 2.75f : 2.05f + 0.55f * H(s, i)) * k); float r = (i == 0 ? 0.98f : 0.66f + 0.18f * H(i, s)) * k * (far ? 1.25f : 1); var g = m; if (i > 2) { g = Fine(m, p.z); if (g != m) { g.BobBase = p.y; g.Bob = 0.035f; g.Mat(Tx.Leaf); } } g.Lump(c, new Vector3(r, r * 0.86f, r), K(leaf, 0.90f + 0.22f * H(s, i + 5)), seg, s + i, 0.13f, 0.48f); if (g != m) { g.Bob = 0; g.Mat(Tx.None); } }
            m.Bob = 0; m.Mat(Tx.None);
        }
        public static void Bush(MeshB m, Vector3 p, float k, float dim = 1) { if (Slots.Put(m, "bush", p, H(p.x, p.z) * 360, k)) return; float s = H(p.x, p.z) * 30; m.Mat(Tx.Leaf); var c = K(H(s) < 0.3f ? C(0x86A848) : C(0x5F9440), dim); for (int i = 0; i < 3; i++) m.Lump(p + new Vector3((i - 1) * 0.42f, 0.26f + 0.10f * (i & 1), 0.14f * Mathf.Sin(s + i)) * k, new Vector3(0.50f, 0.42f, 0.46f) * k, K(c, 0.92f + 0.1f * i), 8, s + i, 0.15f, 0.42f); m.Mat(Tx.None); if (H(s, 2) < 0.4f) for (int i = 0; i < 6; i++) { float a = i * 1.05f + s; m.Ball(p + new Vector3(Mathf.Cos(a) * 0.62f, 0.42f + 0.14f * Mathf.Sin(a * 3), Mathf.Sin(a) * 0.42f - 0.08f) * k, 0.055f * k, K(H(s, 4) < 0.5f ? C(0xF4F1E6) : C(0xE86A8C), dim), 5); } }
        /// <summary>Пучок травы: пять листьев, видны с двух сторон.</summary>
        public static void Tuft(MeshB m, Vector3 p, float k, Color c)
        { if (Slots.Put(m, "grass_tuft", p, H(p.x, p.z) * 360, k)) return;
            float s = H(p.x, p.z) * 9; for (int i = 0; i < 5; i++) { float a = i * 1.26f + s, h = (0.26f + 0.16f * H(s, i)) * k; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), q = new Vector3(-d.z, 0, d.x) * (0.045f * k), b = p + d * (0.05f * k), t = p + d * (0.17f * k) + Vu * h; m.Quad(b - q, t, t, b + q, K(c, 0.62f), K(c, 1.1f)); m.Quad(b + q, t, t, b - q, K(c, 0.62f), K(c, 1.1f)); }
        }
        public static void Flower(MeshB m, Vector3 p, float k, Color c) { if (Slots.Put(m, "flower", p, H(p.x, p.z) * 360, k / 1.1f)) return; Tuft(m, p, k * 0.8f, C(0x6FA040)); m.Cyl(p, p + Vu * 0.42f * k, 0.014f * k, 0.012f * k, 0.002f, C(0x5E9438), 4); for (int i = 0; i < 5; i++) { float a = i * 1.257f; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), s = new Vector3(-d.z, 0, d.x) * (0.05f * k), o = p + Vu * 0.43f * k, q = o + d * (0.125f * k) + Vu * 0.035f * k, h = o + d * (0.06f * k) + Vu * 0.012f * k; m.Quad(o, h - s, q, h + s, c, K(c, 1.12f)); m.Quad(o, h + s, q, h - s, K(c, 0.75f), K(c, 0.85f)); } m.Ball(p + Vu * 0.45f * k, 0.036f * k, C(0xFFD24A), 4); }

        // ---------------------------------------------------------------- дворовые мелочи
        /// <summary>Забор из досок вдоль r: верх домиком.</summary>
        public static void Picket(MeshB m, Vector3 o, Vector3 r, float len, float h, Color c, float step = 0.26f)
        { if (Slots.Has("picket_fence")) { int n0 = Mathf.Max(1, Mathf.RoundToInt(len / 2.5f)); float l0 = len / n0, yaw = Mathf.Atan2(-r.z, r.x) * Mathf.Rad2Deg; for (int i = 0; i < n0; i++) Slots.Put(m, "picket_fence", o + r * ((i + 0.5f) * l0 - len * 0.5f), yaw, new Vector3(l0 / 2.5f, h / 0.8f, 1)); return; }
            int n = Mathf.Max(1, (int)(len / step)); var nn = Vector3.Cross(Vu, r); m.Mat(Tx.Wood, -1, 0.8f, true); for (int i = 0; i < n; i++) { var p = o + r * ((i + 0.5f) * step - len * 0.5f); float hh = h * (0.95f + 0.10f * H(i, o.x)); var w = r * (step * 0.36f); var cc = K(c, 0.88f + 0.2f * H(i, o.z)); m.Quad(p - w + Vu * hh, p + w + Vu * hh, p + w, p - w, cc, K(cc, 0.7f)); m.Quad(p + w + Vu * hh, p - w + Vu * hh, p - w, p + w, cc, K(cc, 0.7f)); m.Quad(p - w + Vu * hh, p + Vu * (hh + 0.12f), p + Vu * (hh + 0.12f), p + w + Vu * hh, cc); m.Quad(p + w + Vu * hh, p + Vu * (hh + 0.12f), p + Vu * (hh + 0.12f), p - w + Vu * hh, cc); }
            m.Mat(Tx.Wood); for (int i = 0; i < 2; i++) { var p = o + Vu * (h * (i == 0 ? 0.28f : 0.76f)) - nn * 0.05f; var s = new Vector3(Mathf.Abs(r.x) * len + 0.05f, 0.08f, Mathf.Abs(r.z) * len + 0.05f); Bar(m, p, s, K(c, 0.8f)); } m.Mat(Tx.None);
        }
        public static void Bench(MeshB m, Vector3 o, float yaw) { if (Slots.Put(m, "bench", o, yaw)) return; m.At(o, Quaternion.Euler(0, yaw, 0)); m.Mat(Tx.Wood); for (int i = 0; i < 3; i++) m.Box(new Vector3(0, 0.45f, -0.16f + i * 0.16f), new Vector3(1.6f, 0.05f, 0.13f), 0.015f, C(0xB9834E), 1); for (int i = 0; i < 2; i++) m.Box(new Vector3(0, 0.66f + i * 0.17f, 0.25f), new Vector3(1.6f, 0.13f, 0.045f), 0.015f, C(0xB9834E), 1); m.Mat(Tx.Paint); for (int s = -1; s <= 1; s += 2) { Bar(m, new Vector3(s * 0.62f, 0.22f, 0), new Vector3(0.07f, 0.44f, 0.42f), C(0x2F3B46)); Bar(m, new Vector3(s * 0.62f, 0.66f, 0.285f), new Vector3(0.06f, 0.5f, 0.05f), C(0x2F3B46)); } m.Reset(); m.Mat(Tx.None); }
        public static void Bin(MeshB m, Vector3 o, Color c) { if (Slots.Put(m, "bin", o)) return; m.Mat(Tx.Paint); m.Lathe(o, new[] { new Vector2(0.20f, 0), new Vector2(0.27f, 0.62f), new Vector2(0.27f, 0.62f), new Vector2(0.30f, 0.63f), new Vector2(0.30f, 0.70f), new Vector2(0.22f, 0.70f), new Vector2(0.20f, 0.45f), new Vector2(0, 0.45f) }, c, 12, new[] { K(c, 0.7f), c, c, K(c, 1.1f), K(c, 1.1f), K(c, 0.5f), K(c, 0.3f), K(c, 0.25f) }); m.Mat(Tx.None); }
        /// <summary>Фонарный столб с рожком в сторону dir.</summary>
        public static void Lamp(MeshB m, Vector3 o, float h, float dir, bool lit, Color metal) { if (Slots.Put(m, "street_lamp", o, 0, new Vector3(dir * h / 4.2f, h / 4.2f, h / 4.2f), 0, false, 1, lit)) return; m.Mat(Tx.Paint); m.Cyl(o, o + Vu * 0.35f, 0.13f, 0.10f, 0.02f, K(metal, 0.8f), 8); m.Cyl(o, o + Vu * h, 0.065f, 0.045f, 0.01f, metal, 7); m.Cyl(o + Vu * (h - 0.05f), o + new Vector3(dir * 0.95f, h + 0.22f, 0), 0.04f, 0.035f, 0.01f, metal, 6); m.Box(o + new Vector3(dir * 1.15f, h + 0.20f, 0), new Vector3(0.62f, 0.11f, 0.24f), 0.04f, metal, 1); m.Mat(Tx.None); m.Glow = lit ? 1 : 0.25f; m.Box(o + new Vector3(dir * 1.15f, h + 0.13f, 0), new Vector3(0.52f, 0.05f, 0.19f), 0.02f, lit ? C(0xFFF0BE) : C(0xEDF3F6), 1); m.Glow = 0; }
        /// <summary>Картонная посылка: гофра, скотч, бирка со штрихкодом, знаки «верх» и «хрупкое».</summary>
        public static void Parcel(MeshB m, Vector3 c, Vector3 s, float yaw, float seed = 0, float bevel = 0.02f)
        { { float v = s.x * s.y * s.z; int k0 = v > 0.33f ? 0 : v > 0.15f ? 1 : 2; for (int i = 0; i < 3; i++) { int q = (k0 + i) % 3; if (Slots.Put(m, q == 0 ? "parcel_a" : q == 1 ? "parcel_b" : "parcel_c", c - Vu * (s.y * 0.5f), yaw, q == 0 ? new Vector3(s.x / 0.95f, s.y / 0.72f, s.z / 0.75f) : q == 1 ? new Vector3(s.x / 0.70f, s.y / 0.50f, s.z / 0.58f) : new Vector3(s.x / 0.52f, s.y / 0.48f, s.z / 0.5f))) return; } }
            Vector3 p0 = c; m.At(p0, Quaternion.Euler(0, yaw, 0)); var k = K(H(seed, 1) < 0.35f ? C(0xCFA36B) : H(seed, 1) < 0.7f ? C(0xDDB47C) : C(0xC4965E), 0.95f + 0.1f * H(seed, 2)); m.Mat(Tx.Card); m.Box(Vector3.zero, s, bevel, k, 1); Vector3 h = s * 0.5f; float e = 0.004f; m.Mat(Tx.None); var tape = C(0xE9D2A0); float tw = Mathf.Min(0.09f, s.x * 0.11f);
            void Q(Vector3 o, Vector3 r, Vector3 u, Color a, Color b) => m.Quad(o - r + u, o + r + u, o + r - u, o - r - u, a, b);
            Q(new Vector3(0, h.y + e, 0), new Vector3(tw, 0, 0), new Vector3(0, 0, h.z), tape, K(tape, 0.94f)); Q(new Vector3(0, h.y * 0.72f, -h.z - e), new Vector3(tw, 0, 0), new Vector3(0, h.y * 0.28f, 0), K(tape, 0.97f), K(tape, 0.90f)); Q(new Vector3(0, h.y * 0.72f, h.z + e), new Vector3(-tw, 0, 0), new Vector3(0, h.y * 0.28f, 0), K(tape, 0.97f), K(tape, 0.90f)); // скотч с заходом на бок
            Q(new Vector3(0, h.y + e * 0.5f, 0), new Vector3(0.006f, 0, 0), new Vector3(0, 0, h.z), K(k, 0.6f), K(k, 0.6f));
            float lw = Mathf.Min(0.15f, s.x * 0.21f), lh = lw * 0.72f; var lo = new Vector3(h.x - lw - s.x * 0.07f, -h.y + lh + s.y * 0.10f, -h.z - e); Q(lo, new Vector3(lw, 0, 0), new Vector3(0, lh, 0), Color.white, C(0xEDEFF2)); var ink = C(0x1E2430); float x = -lw * 0.82f; for (int i = 0; i < 13; i++) { float w = lw * (0.035f + 0.075f * H(i, seed + 3)); Q(lo + new Vector3(x + w * 0.5f, lh * 0.22f, -e), new Vector3(w * 0.5f, 0, 0), new Vector3(0, lh * 0.50f, 0), ink, ink); x += w + lw * 0.065f; if (x > lw * 0.8f) break; } for (int i = 0; i < 2; i++) Q(lo + new Vector3(-lw * (0.1f + 0.2f * i), -lh * (0.50f + 0.24f * i), -e), new Vector3(lw * (0.72f - 0.2f * i), 0, 0), new Vector3(0, lh * 0.06f, 0), C(0x8A93A3), C(0x8A93A3)); // бирка
            float ik = Mathf.Min(0.085f, s.y * 0.13f); var io = new Vector3(-h.x + ik * 1.9f, -h.y + ik * 1.8f, -h.z - e); var pr = K(k, 0.42f); for (int i = 0; i < 2; i++) { var q = io + new Vector3(i * ik * 1.15f, 0, 0); Q(q - Vu * (ik * 0.25f), new Vector3(ik * 0.13f, 0, 0), new Vector3(0, ik * 0.55f, 0), pr, pr); m.Quad(q + new Vector3(-ik * 0.42f, ik * 0.25f, 0), q + new Vector3(0, ik * 0.85f, 0), q + new Vector3(0, ik * 0.85f, 0), q + new Vector3(ik * 0.42f, ik * 0.25f, 0), pr); } Q(io + new Vector3(ik * 0.57f, -ik * 1.02f, 0), new Vector3(ik * 1.1f, 0, 0), new Vector3(0, ik * 0.09f, 0), pr, pr);
            m.Reset();
        }
        /// <summary>Деревянный ящик из реек.</summary>
        public static void Crate(MeshB m, Vector3 c, Vector3 s, float yaw, Color w)
        { if (Slots.Put(m, "crate", c - Vu * (s.y * 0.5f), yaw, new Vector3(s.x / 0.85f, s.y / 0.56f, s.z / 0.62f))) return;
            m.At(c, Quaternion.Euler(0, yaw, 0)); m.Mat(Tx.Wood); Vector3 h = s * 0.5f; Bar(m, Vector3.zero, s * 0.94f, K(w, 0.45f)); int n = Mathf.Max(2, Mathf.RoundToInt(s.y / 0.17f)); float t = s.y / n; for (int i = 0; i < n; i++) { float y = -h.y + (i + 0.5f) * t; var cc = K(w, 0.90f + 0.18f * H(i, c.x)); for (int q = -1; q <= 1; q += 2) { m.Box(new Vector3(0, y, q * h.z), new Vector3(s.x, t * 0.80f, 0.03f), 0.006f, cc, 1); m.Box(new Vector3(q * h.x, y, 0), new Vector3(0.03f, t * 0.80f, s.z), 0.006f, K(cc, 0.94f), 1); } }
            m.Mat(Tx.Wood, -1, 1, true); for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) Bar(m, new Vector3(a * (h.x - 0.03f), 0, b * (h.z - 0.03f)), new Vector3(0.098f, s.y * 1.01f, 0.098f), K(w, 0.86f)); m.Reset(); m.Mat(Tx.None);
        }
        public static void Barrel(MeshB m, Vector3 o, float r, float h, Color c, bool wood) { if (Slots.Put(m, wood ? "barrel_wood" : "barrel_metal", o, 0, wood ? new Vector3(r / 0.36f, h / 0.95f, r / 0.36f) : new Vector3(r / 0.32f, h / 0.9f, r / 0.32f))) return; if (wood) { m.Mat(Tx.Wood, -1, 0.7f, true); m.Lathe(o, new[] { new Vector2(r * 0.84f, 0), new Vector2(r * 0.97f, h * 0.25f), new Vector2(r, h * 0.5f), new Vector2(r * 0.97f, h * 0.75f), new Vector2(r * 0.84f, h), new Vector2(r * 0.84f, h), new Vector2(r * 0.76f, h), new Vector2(r * 0.74f, h * 0.93f), new Vector2(0, h * 0.93f) }, c, 14); m.Mat(Tx.Paint); for (int i = 0; i < 3; i++) m.Torus(o + Vu * (h * (0.14f + 0.36f * i)), r * (i == 1 ? 0.995f : 0.925f), 0.022f, C(0x4B4F57), 14, 4); } else { m.Mat(Tx.Paint); m.Cyl(o, o + Vu * h, r, r, 0.03f, c, 14); for (int i = 0; i < 2; i++) m.Torus(o + Vu * (h * (0.33f + 0.34f * i)), r, 0.025f, K(c, 0.88f), 14, 4); } m.Mat(Tx.None); }
        /// <summary>Дорожный конус.</summary>
        public static void Cone(MeshB m, Vector3 p, float k = 1) { if (Slots.Put(m, "road_cone", p, 0, k / 1.1f)) return; m.Mat(Tx.Paint); m.Box(p + Vu * 0.03f * k, new Vector3(0.58f, 0.06f, 0.58f) * k, 0.02f * k, C(0x32363F), 1); m.Lathe(p, new[] { new Vector2(0.225f, 0.06f) * k, new Vector2(0.175f, 0.30f) * k, new Vector2(0.175f, 0.30f) * k, new Vector2(0.128f, 0.52f) * k, new Vector2(0.128f, 0.52f) * k, new Vector2(0.105f, 0.63f) * k, new Vector2(0.105f, 0.63f) * k, new Vector2(0.072f, 0.78f) * k, new Vector2(0.072f, 0.78f) * k, new Vector2(0.040f, 0.93f) * k, new Vector2(0, 0.95f) * k }, Color.white, 12, new[] { C(0xE8611C), C(0xF26B22), Color.white, C(0xF3F5F7), C(0xF26B22), C(0xF26B22), Color.white, C(0xF3F5F7), C(0xF26B22), C(0xE8611C), C(0xE8611C) }); m.Mat(Tx.None); }
        /// <summary>Полосатый навес: ткань с воланом. o — середина дальнего верхнего края, выступает на −z.</summary>
        public static void Awning(MeshB m, Vector3 o, float w, float depth, float drop, Color a, Color b, int n) { m.Mat(Tx.Cloth); float s = w / n; for (int i = 0; i < n; i++) { float x = -w * 0.5f + i * s; var c = i % 2 == 0 ? a : b; Vector3 p0 = o + new Vector3(x, 0, 0), p1 = p0 + Rt * s, q0 = p0 + new Vector3(0, -drop, -depth), q1 = q0 + Rt * s, v = Vu * -0.22f; m.Quad(p0, p1, q1, q0, K(c, 1.04f), c); m.Quad(p1, p0, q0, q1, K(c, 0.6f), K(c, 0.7f)); m.Quad(q0, q1, q1 + v, q0 + v, c, K(c, 0.86f)); m.Quad(q1, q0, q0 + v, q1 + v, K(c, 0.6f)); var mid = (q0 + q1) * 0.5f + v; m.Quad(q0 + v, q1 + v, mid + Vu * -0.08f, mid + Vu * -0.08f, K(c, 0.86f)); } m.Mat(Tx.None); }
    }
}
