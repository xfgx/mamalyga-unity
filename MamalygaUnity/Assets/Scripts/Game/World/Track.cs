using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Дорога-насыпь и двор внизу. Рисунок дороги, дома и мелочи зависят от района; всё собрано в крупные сетки: 1 материал, мало вызовов отрисовки.
    /// Дома и крупные предметы двора попадают в Solids — внизу можно гулять и в них упираться.</summary>
    public sealed class Track
    {
        public struct Solid { public float X, Z, W, D; } // центр и полуразмеры
        public const float W = 3.7f, GY = -5f, Far = 36; readonly Transform _root; readonly LevelPlan _p; readonly Rng _r; public readonly List<LevelItem> Exits = new List<LevelItem>(); public readonly List<Solid> Solids = new List<Solid>(); readonly List<Vector3> _spots = new List<Vector3>(); readonly List<Transform> _spin = new List<Transform>(); District D => _p.District;
        static readonly Color Yel = Palette.Hex(0xFFC62E), RedC = Palette.Hex(0xE93B4E), Wht = Palette.Hex(0xFFFFFF), Navy = Palette.Hex(0x22315F), Org = Palette.Hex(0xFF7A1F);

        public Track(Transform root, LevelPlan plan)
        {
            _root = root; _p = plan; _r = new Rng(plan.Seed * 7 + plan.Number); foreach (var i in plan.Items) if (i.Kind == ItemKind.Exit) Exits.Add(i);
            Road(); for (float z = -70; z < plan.Length + 90; z += 40) Town(z);
        }
        static Color T(float t) => Kit.Tone(t);
        public LevelItem ExitAt(float z, float before = 0) { foreach (var e in Exits) if (!e.Used && z > e.Z - before && z < e.Z + e.Len) return e; return null; }
        public void Tick() { foreach (var s in _spin) if (s) s.localRotation = Quaternion.Euler(0, 0, Clock.Now * 14); }

        // ================================================================= дорога
        void Road()
        {
            float z = -46; var gaps = new List<LevelItem>(); foreach (var i in _p.Items) if (LevelPlan.IsGap(i)) gaps.Add(i); gaps.Add(new LevelItem { Z = _p.Length + 5.5f, Len = 0 });
            foreach (var g in gaps) { for (float a = z; a < g.Z; a += 52.8f) Piece(a, Mathf.Min(a + 52.8f, g.Z), a == z, a + 52.8f >= g.Z); z = g.Z + g.Len; if (g.Kind == ItemKind.Bridge) Bridge(g); }
        }
        void Bridge(LevelItem g)
        {
            for (int k = 0; k < g.N; k++) { float x = k == 0 ? g.X : -g.X; var m = new MeshB(); int n = Mathf.CeilToInt(g.Len / 0.62f); for (int i = 0; i < n; i++) { float z = g.Z + (i + 0.5f) * g.Len / n; m.At(new Vector3(x + 0.05f * Mathf.Sin(i * 2.7f), -0.08f, z), Quaternion.Euler(0, 3.5f * Mathf.Sin(i * 1.9f), 0)).Box(Vector3.zero, new Vector3(1.9f, 0.14f, g.Len / n * 0.86f), 0.03f, T(i % 2 == 0 ? 0.92f : 0.80f)); } m.Reset(); for (int s = -1; s <= 1; s += 2) m.Box(new Vector3(x + s * 0.78f, -0.22f, g.Z + g.Len * 0.5f), new Vector3(0.12f, 0.16f, g.Len + 0.6f), 0.03f, T(0.55f)); Kit.Obj("bridge", _root, m.ToMesh("bridge"), Kit.Clay); }
        }
        public static bool OnPlank(LevelItem g, float x) => Mathf.Abs(x - g.X) < 1.12f || (g.N > 1 && Mathf.Abs(x + g.X) < 1.12f);

        void Piece(float z0, float z1, bool capA, bool capB)
        {
            var m = new MeshB(); Surface(m, z0, z1);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 A = new Vector3(s * W, 0, z0), Bb = new Vector3(s * W, 0, z1), dn = new Vector3(0, GY, 0); if (s > 0) m.Quad(A + dn, A, Bb, Bb + dn, T(0.60f)); else m.Quad(Bb + dn, Bb, A, A + dn, T(0.60f));
                float e0 = z0; foreach (var e in Exits) if (e.Side == s && e.Z < z1 && e.Z + e.Len > e0) { Curb(m, s, e0, Mathf.Min(z1, e.Z)); e0 = e.Z + e.Len; } Curb(m, s, e0, z1);
            }
            if (capB) { m.Quad(new Vector3(W, GY, z1), new Vector3(W, 0, z1), new Vector3(-W, 0, z1), new Vector3(-W, GY, z1), T(0.5f)); m.Box(new Vector3(0, -0.12f, z1 - 0.1f), new Vector3(W * 2 + 0.2f, 0.26f, 0.3f), 0.08f, T(0.98f)); }
            if (capA) { m.Quad(new Vector3(-W, GY, z0), new Vector3(-W, 0, z0), new Vector3(W, 0, z0), new Vector3(W, GY, z0), T(0.62f)); m.Box(new Vector3(0, -0.12f, z0 + 0.1f), new Vector3(W * 2 + 0.2f, 0.26f, 0.3f), 0.08f, T(0.98f)); }
            Kit.Obj("road", _root, m.ToMesh("road"), Kit.Clay);
        }
        void Surface(MeshB m, float z0, float z1)
        {
            switch (D)
            {
                case District.Village: Chevrons(m, z0, z1, 1.2f, 0, 0.83f, 0.765f); break;
                case District.Site: Chevrons(m, z0, z1, 3.0f, 3.4f, 0.86f, 0.70f); break;
                case District.Park: Chevrons(m, z0, z1, 3.3f, -2.6f, 0.93f, 0.77f); break;
                case District.Market:
                    { const float c = 1.85f; for (int i = Mathf.FloorToInt(z0 / c); i * c < z1; i++) { float a = Mathf.Max(z0, i * c), b = Mathf.Min(z1, i * c + c); if (b - a < 0.01f) continue; for (int k = 0; k < 4; k++) { float x = -W + k * c; m.Quad(new Vector3(x, 0, a), new Vector3(x, 0, b), new Vector3(x + c, 0, b), new Vector3(x + c, 0, a), T(((i + k) & 1) == 0 ? 0.88f : 0.77f)); } } break; }
                case District.Night:
                    Chevrons(m, z0, z1, 8, 0, 0.50f, 0.47f); m.Glow = 0.8f; for (int i = Mathf.FloorToInt(z0 / 4); i * 4 < z1; i++) { float a = Mathf.Max(z0, i * 4 + 0.6f), b = Mathf.Min(z1, i * 4 + 2.6f); if (b - a > 0.1f) for (int k = -1; k <= 1; k += 2) m.Quad(new Vector3(k * 1.25f - 0.09f, 0.012f, a), new Vector3(k * 1.25f - 0.09f, 0.012f, b), new Vector3(k * 1.25f + 0.09f, 0.012f, b), new Vector3(k * 1.25f + 0.09f, 0.012f, a), Palette.Hex(0xFFE07A)); } m.Glow = 0; break;
                case District.Space:
                    Chevrons(m, z0, z1, 5.5f, 0, 0.72f, 0.66f); m.Glow = 1; for (int s = -1; s <= 1; s += 2) m.Quad(new Vector3(s * 3.1f - 0.05f, 0.012f, z0), new Vector3(s * 3.1f - 0.05f, 0.012f, z1), new Vector3(s * 3.1f + 0.05f, 0.012f, z1), new Vector3(s * 3.1f + 0.05f, 0.012f, z0), Palette.Hex(0x8FF7E6)); m.Glow = 0; for (int i = Mathf.CeilToInt(z0 / 9); i * 9 < z1 - 1; i++) m.Torus(new Vector3(2.2f * Mathf.Sin(i * 2.3f), 0.0f, i * 9 + 1), 0.45f + 0.25f * Mathf.Sin(i * 5.1f), 0.07f, T(0.60f), 16, 5); break;
                default: Chevrons(m, z0, z1, 4.4f, 2.4f, 0.86f, 0.755f); break;
            }
        }
        /// <summary>Шеврон «^» смотрит вперёд; apex 0 — просто поперечные полосы, меньше нуля — «V».</summary>
        static void Chevrons(MeshB m, float z0, float z1, float band, float apex, float ta, float tb) { for (int i = Mathf.FloorToInt((z0 - Mathf.Abs(apex)) / band) - 1; i * band < z1 + Mathf.Abs(apex); i++) for (int s = -1; s <= 1; s += 2) Half(m, s, i * band, i * band + band, z0, z1, apex, T((i & 1) == 0 ? ta : tb)); }
        static void Half(MeshB m, int s, float a, float b, float z0, float z1, float apex, Color c)
        {
            int N = apex == 0 ? 1 : 4; for (int k = 0; k < N; k++) { float u0 = k / (float)N, u1 = (k + 1) / (float)N; float f0 = apex * (1 - u0), f1 = apex * (1 - u1); float x0 = s * W * u0, x1 = s * W * u1; float a0 = Mathf.Clamp(a + f0, z0, z1), b0 = Mathf.Clamp(b + f0, z0, z1), a1 = Mathf.Clamp(a + f1, z0, z1), b1 = Mathf.Clamp(b + f1, z0, z1); if (b0 - a0 < 0.001f && b1 - a1 < 0.001f) continue;
                var p0 = new Vector3(x0, 0, a0); var p1 = new Vector3(x0, 0, b0); var p2 = new Vector3(x1, 0, b1); var p3 = new Vector3(x1, 0, a1); int i = m.V.Count; foreach (var p in new[] { p0, p1, p2, p3 }) { m.V.Add(p); m.N.Add(Vector3.up); m.C.Add(c); m.U.Add(Vector2.zero); }
                if (s > 0) { m.T.Add(i); m.T.Add(i + 1); m.T.Add(i + 2); m.T.Add(i); m.T.Add(i + 2); m.T.Add(i + 3); } else { m.T.Add(i); m.T.Add(i + 2); m.T.Add(i + 1); m.T.Add(i); m.T.Add(i + 3); m.T.Add(i + 2); } }
        }
        void Curb(MeshB m, int s, float a, float b)
        {
            if (b - a < 0.6f) return; if (D == District.Site || D == District.Park) { int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.6f)); float l = (b - a) / n; for (int i = 0; i < n; i++) m.Box(new Vector3(s * (W - 0.02f), 0.06f, a + (i + 0.5f) * l), new Vector3(0.34f, 0.42f, l - 0.04f), 0.09f, D == District.Site ? (i % 2 == 0 ? Yel : Navy) : (i % 2 == 0 ? Wht : Palette.Hex(0xFF5C9A)), 1); return; }
            m.Box(new Vector3(s * (W - 0.02f), 0.06f, (a + b) * 0.5f), new Vector3(0.34f, 0.42f, b - a), 0.1f, T(D == District.Night ? 0.72f : 0.99f)); if (D == District.Night) { m.Glow = 1; for (float z = a + 1; z < b - 0.5f; z += 3) m.Ball(new Vector3(s * (W - 0.02f), 0.29f, z), 0.10f, Palette.Hex(0x5CF2FF), 8); m.Glow = 0; }
        }

        // ================================================================= двор
        bool Blocked(float x, float z, float r)
        {
            if (Mathf.Abs(x) < W + 3.0f + r) return true; foreach (var e in Exits) if (x * e.Side > 0 && Mathf.Abs(x) < 24 + r && z > e.Z - 6 - r && z < e.Z + 62 + r) return true; return z > _p.Length - 4 - r && Mathf.Abs(x) < 10 + r;
        }
        /// <summary>Свободен ли круг во дворе (для игрушек, животных, батутов).</summary>
        public bool Free(float x, float z, float r) { if (Blocked(x, z, r)) return false; foreach (var q in _spots) if ((new Vector2(q.x - x, q.z - z)).magnitude < q.y + r) return false; return true; }
        public void Take(float x, float z, float r) => _spots.Add(new Vector3(x, r, z));
        bool Spot(float z0, float rad, float x0, float x1, out float x, out float z, bool solid = true, int tries = 5)
        {
            x = z = 0; for (int i = 0; i < tries; i++) { x = _r.Sign * _r.Range(x0, x1); z = z0 + _r.Range(1, 39); if (!Free(x, z, rad)) continue; Take(x, z, rad + 0.3f); if (solid) Solids.Add(new Solid { X = x, Z = z, W = rad, D = rad }); return true; } return false;
        }
        void Box(float x, float z, float w, float d) { var s = Solids[Solids.Count - 1]; s.W = w * 0.5f; s.D = d * 0.5f; Solids[Solids.Count - 1] = s; }

        void Town(float z0)
        {
            var m = new MeshB(); float g = D == District.Night ? 0.40f : D == District.Space ? 0.56f : 0.70f; m.Quad(new Vector3(-95, GY, z0), new Vector3(-95, GY, z0 + 40), new Vector3(95, GY, z0 + 40), new Vector3(95, GY, z0), T(g));
            for (int s = -1; s <= 1; s += 2) m.Quad(new Vector3(s > 0 ? 6 : -9, GY + 0.02f, z0), new Vector3(s > 0 ? 6 : -9, GY + 0.02f, z0 + 40), new Vector3(s > 0 ? 9 : -6, GY + 0.02f, z0 + 40), new Vector3(s > 0 ? 9 : -6, GY + 0.02f, z0), T(g + 0.10f)); // дорожка вдоль насыпи
            switch (D) { case District.Blocks: Blocks(m, z0); break; case District.Village: Village(m, z0); break; case District.Site: Site(m, z0); break; case District.Park: Park(m, z0); break; case District.Market: Market(m, z0); break; case District.Night: Night(m, z0); break; default: Space(m, z0); break; }
            Line(m, z0); Kit.Obj("town", _root, m.ToMesh("town"), Kit.ClaySee);
        }
        /// <summary>Верёвка на столбах вдоль дороги: бельё, флажки, фонарики — у каждого района своё.</summary>
        void Line(MeshB m, float z0)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                if (_r.Chance(0.25f)) continue; float x = s * (W + 1.7f), a = z0 + _r.Range(2, 10), b = a + 22; bool bad = b > _p.Length - 6 || a < -4; foreach (var e in Exits) if (e.Side == s && b > e.Z - 7 && a < e.Z + 36) bad = true; if (bad) continue; float h = 1.9f;
                for (int i = 0; i <= 2; i++) { m.Cyl(new Vector3(x, GY, a + i * 11), new Vector3(x, h + 0.25f, a + i * 11), 0.11f, 0.08f, 0.03f, D == District.Site ? Org : T(0.62f), 8); if (D == District.Night) { m.Glow = 1; m.Ball(new Vector3(x, h + 0.45f, a + i * 11), 0.26f, Palette.Hex(0xFFF0B0), 10); m.Glow = 0; } }
                const int n = 22; for (int i = 0; i < n; i++)
                {
                    float u = i / (float)n, u1 = (i + 1) / (float)n; float Y(float t) { float q = t * 2 % 1; return h - 0.55f * 4 * q * (1 - q) * 0.6f; } var p = new Vector3(x, Y(u), a + 22 * u); m.Cyl(p, new Vector3(x, Y(Mathf.Min(u1, 0.9999f)), a + 22 * u1), 0.018f, 0.018f, 0.004f, T(0.35f), 5); if (i % 2 == 0 || i == 0) continue; float y = p.y;
                    m.BobBase = y - 1; m.Bob = 0.05f; int k = _r.Int(0, 5);
                    switch (D)
                    {
                        case District.Blocks: case District.Village: { var c = new[] { Wht, RedC, Palette.Hex(0x35B7F5), Yel, T(0.98f) }[k]; m.Bob = 0; if (D == District.Village && k > 2) { m.Bob = 0; for (int q = 0; q < 3; q++) m.Ball(new Vector3(x, y - 0.12f - q * 0.13f, p.z + 0.03f * (q % 2)), 0.085f, Wht, 7); break; } if (k % 2 == 0) { m.Box(new Vector3(x, y - 0.38f, p.z), new Vector3(0.05f, 0.62f, 0.52f), 0.02f, c, 1); m.Box(new Vector3(x, y - 0.18f, p.z), new Vector3(0.05f, 0.22f, 0.92f), 0.02f, c, 1); } else { m.Box(new Vector3(x, y - 0.14f, p.z), new Vector3(0.05f, 0.22f, 0.46f), 0.02f, c, 1); for (int q = -1; q <= 1; q += 2) m.Box(new Vector3(x, y - 0.42f, p.z + q * 0.13f), new Vector3(0.05f, 0.42f, 0.18f), 0.02f, c, 1); } break; }
                        case District.Night: case District.Market: m.Bob = 0; m.Glow = 0.9f; m.Ball(new Vector3(x, y - 0.24f, p.z), new Vector3(0.20f, 0.24f, 0.20f), new[] { Yel, RedC, Palette.Hex(0x5CF2FF), Palette.Hex(0xFF7AD9), Palette.Hex(0x8CF26B) }[k], 9); m.Glow = 0; break;
                        case District.Space: m.Bob = 0; m.Glow = 1; m.Ball(new Vector3(x, y - 0.18f, p.z), 0.12f, Palette.Hex(0x8FF7E6), 8); m.Glow = 0; break;
                        default: { m.Bob = 0; var c = D == District.Site ? (k % 2 == 0 ? Org : Wht) : new[] { Yel, RedC, Palette.Hex(0x35B7F5), Palette.Hex(0x57E08A), Wht }[k]; m.Quad(new Vector3(x, y, p.z - 0.24f), new Vector3(x, y, p.z + 0.24f), new Vector3(x, y - 0.5f, p.z + 0.02f), new Vector3(x, y - 0.5f, p.z - 0.02f), c); m.Quad(new Vector3(x, y - 0.5f, p.z - 0.02f), new Vector3(x, y - 0.5f, p.z + 0.02f), new Vector3(x, y, p.z + 0.24f), new Vector3(x, y, p.z - 0.24f), c); break; }
                    }
                    m.Bob = 0;
                }
            }
        }

        public static void Tree(MeshB m, Vector3 p, float k, float tone = 0.93f)
        {
            m.BobBase = p.y; m.Bob = 0.10f; m.Cyl(p, p + Vector3.up * 1.5f * k, 0.13f * k, 0.09f * k, 0.03f, T(0.80f), 8); m.Ball(p + Vector3.up * 2.35f * k, 1.02f * k, T(tone), 14); m.Bob = 0;
        }
        void Greens(MeshB m, float z0, int n, System.Action<Vector3, float> make) { for (int i = 0; i < n; i++) { float x = _r.Sign * _r.Range(6.8f, 36), z = z0 + _r.Range(0, 40), k = _r.Range(0.7f, 1.25f); if (!Free(x, z, 0.8f)) continue; Take(x, z, 0.7f); Solids.Add(new Solid { X = x, Z = z, W = 0.28f, D = 0.28f }); make(new Vector3(x, GY, z), k); } }
        static void Bush(MeshB m, Vector3 p, float k) { m.BobBase = GY; m.Bob = 0.10f; m.Ball(p + Vector3.up * 0.3f * k, new Vector3(0.9f, 0.62f, 0.8f) * k, T(0.88f), 10); m.Bob = 0; }
        static void Prism(MeshB m, Vector3 c, float w, float h, float d, Color a, Color b) // двускатная крыша, конёк вдоль X
        {
            Vector3 l = new Vector3(w * 0.5f, 0, 0), f = new Vector3(0, 0, d * 0.5f), u = new Vector3(0, h, 0); m.Quad(c - l - f, c - l + u, c + l + u, c + l - f, a); m.Quad(c + l + f, c + l + u, c - l + u, c - l + f, b); m.Quad(c - l + f, c - l + u, c - l + u, c - l - f, b); m.Quad(c + l - f, c + l + u, c + l + u, c + l + f, a);
        }

        // ---------------------------------------------------------------- спальный район
        void Blocks(MeshB m, float z0)
        {
            for (int i = 0; i < 6; i++) { float w = _r.Range(4.5f, 9f), d = _r.Range(4.5f, 7f); if (Spot(z0, Mathf.Max(w, d) * 0.6f, 13, 42, out float x, out float z)) { Box(x, z, w, d); House(m, x, z, w, _r.Range(3.6f, 10.5f), d, x > 0 ? -1 : 1, 0.42f, 0.56f, 0); } }
            if (Spot(z0, 2.2f, 10, 24, out float px, out float pz)) // площадка: горка и качели
            { var o = new Vector3(px, GY, pz); m.Box(o + new Vector3(0, 0.9f, 0.9f), new Vector3(1.1f, 1.8f, 1.1f), 0.08f, RedC); m.At(o + new Vector3(0, 0.85f, -0.8f), Quaternion.Euler(-38, 0, 0)).Box(Vector3.zero, new Vector3(0.9f, 0.10f, 2.7f), 0.03f, Yel); m.Reset(); for (int s = -1; s <= 1; s += 2) m.Cyl(o + new Vector3(s * 0.5f, 1.8f, 0.45f), o + new Vector3(s * 0.5f, 2.6f, 0.45f), 0.05f, 0.05f, 0.01f, Palette.Hex(0x35B7F5), 8); Prism(m, o + new Vector3(0, 2.5f, 0.9f), 1.4f, 0.6f, 1.4f, Palette.Hex(0x35B7F5), Palette.Hex(0x2A9ADB)); }
            Greens(m, z0, 24, (p, k) => { if (k > 1.1f) Bush(m, p, k); else Tree(m, p, k); });
        }
        void House(MeshB m, float x, float z, float w, float h, float d, int face, float wa, float wb, float lit)
        {
            m.BobBase = GY; m.Bob = h < 11 ? 0.035f : 0.018f; float tone = D == District.Night ? _r.Range(0.44f, 0.62f) : _r.Range(0.84f, 0.97f); m.Box(new Vector3(x, GY + h * 0.5f, z), new Vector3(w, h, d), 0.10f, T(tone), 1); m.Box(new Vector3(x, GY + h + 0.10f, z), new Vector3(w + 0.35f, 0.32f, d + 0.35f), 0.08f, T(tone + 0.03f), 1);
            if (_r.Chance(0.5f)) m.Box(new Vector3(x + w * 0.2f, GY + h + 0.6f, z), new Vector3(1.1f, 0.9f, 1.1f), 0.06f, T(tone - 0.05f), 1); else { m.Cyl(new Vector3(x - w * 0.25f, GY + h, z), new Vector3(x - w * 0.25f, GY + h + 1.7f, z), 0.04f, 0.03f, 0.01f, T(0.4f), 6); m.Box(new Vector3(x - w * 0.25f, GY + h + 1.4f, z), new Vector3(0.9f, 0.05f, 0.05f), 0.01f, T(0.4f), 1); }
            int nx = Mathf.Max(1, (int)(w / 1.9f)), nz = Mathf.Max(1, (int)(d / 1.9f)), ny = Mathf.Max(1, (int)(h / 2.0f)); bool balc = lit == 0 && _r.Chance(0.5f);
            for (int j = 0; j < ny; j++)
            {
                float y = GY + 1.25f + j * 1.95f; if (y + 0.6f > GY + h) break; for (int i = 0; i < nx; i++) { float wx = x + (i - (nx - 1) * 0.5f) * 1.8f; Win(m, new Vector3(wx, y, z - d * 0.5f - 0.012f), new Vector3(0.42f, 0, 0), wa, wb, _r.Chance(lit)); if (balc && j > 0 && i % 2 == 0) m.Box(new Vector3(wx, y - 0.48f, z - d * 0.5f - 0.28f), new Vector3(1.25f, 0.5f, 0.55f), 0.04f, T(tone - 0.10f), 1); }
                for (int i = 0; i < nz; i++) { float wz = z + (i - (nz - 1) * 0.5f) * 1.8f; Win(m, new Vector3(x + face * (w * 0.5f + 0.012f), y, wz), new Vector3(0, 0, -face * 0.42f), wa, wb, _r.Chance(lit)); }
            }
            m.Bob = 0;
        }
        void Win(MeshB m, Vector3 c, Vector3 r, float a, float b, bool lit) { var u = new Vector3(0, 0.55f, 0); if (lit) { m.Glow = 0.9f; var y = _r.Chance(0.75f) ? Palette.Hex(0xFFE28A) : _r.Chance(0.5f) ? Palette.Hex(0xFF8AD6) : Palette.Hex(0x7AF0FF); m.Quad(c - r - u, c - r + u, c + r + u, c + r - u, y); m.Glow = 0; } else m.Quad(c - r - u, c - r + u, c + r + u, c + r - u, T(a), T(b)); }

        // ---------------------------------------------------------------- деревня
        void Village(MeshB m, float z0)
        {
            for (int i = 0; i < 5; i++) if (Spot(z0, 3.4f, 12.5f, 36, out float x, out float z))
                {
                    float w = _r.Range(3.8f, 5.2f), d = _r.Range(3.4f, 4.2f), h = _r.Range(2.0f, 2.6f); Box(x, z, w, d); var o = new Vector3(x, GY, z); m.BobBase = GY; m.Bob = 0.04f; m.Box(o + Vector3.up * h * 0.5f, new Vector3(w, h, d), 0.06f, T(0.95f), 1); var rc = _r.Pick(new[] { RedC, Palette.Hex(0xC9641A), Palette.Hex(0x2F7BF2), Palette.Hex(0x8A5A34) }); Prism(m, o + Vector3.up * h, w + 0.7f, 1.7f, d + 0.8f, rc, Color.Lerp(rc, Color.black, 0.18f)); m.Box(o + new Vector3(w * 0.24f, h + 1.5f, 0.3f), new Vector3(0.45f, 1.1f, 0.45f), 0.04f, T(0.62f), 1);
                    for (int s = -1; s <= 1; s += 2) { m.Box(o + new Vector3(s * w * 0.27f, h * 0.55f, -d * 0.5f - 0.02f), new Vector3(0.78f, 0.86f, 0.06f), 0.02f, T(1)); m.Box(o + new Vector3(s * w * 0.27f, h * 0.55f, -d * 0.5f - 0.06f), new Vector3(0.52f, 0.60f, 0.03f), 0.01f, T(0.40f)); for (int q = -1; q <= 1; q += 2) m.Box(o + new Vector3(s * w * 0.27f + q * 0.56f, h * 0.55f, -d * 0.5f - 0.05f), new Vector3(0.24f, 0.86f, 0.05f), 0.02f, rc); } m.Box(o + new Vector3(0, 0.8f, -d * 0.5f - 0.03f), new Vector3(0.8f, 1.6f, 0.07f), 0.03f, T(0.55f)); m.Bob = 0;
                    for (int k = -4; k <= 4; k++) if (k != 0) m.Box(o + new Vector3(k * 0.62f, 0.42f, -d * 0.5f - 1.5f), new Vector3(0.16f, 0.84f, 0.06f), 0.02f, T(1), 1); m.Box(o + new Vector3(0, 0.55f, -d * 0.5f - 1.47f), new Vector3(5.2f, 0.09f, 0.05f), 0.01f, T(0.92f), 1);
                }
            for (int i = 0; i < 3; i++) if (Spot(z0, 1.3f, 9, 32, out float x, out float z)) { m.Ball(new Vector3(x, GY + 0.45f, z), new Vector3(1.35f, 1.45f, 1.35f), Palette.Hex(0xF2C94C), 14); m.Cyl(new Vector3(x, GY, z), new Vector3(x, GY + 2.5f, z), 0.05f, 0.04f, 0.01f, T(0.45f), 6); } // стога
            if (Spot(z0, 1.2f, 10, 22, out float wx, out float wz)) { var o = new Vector3(wx, GY, wz); m.Lathe(o, new[] { new Vector2(0.75f, 0), new Vector2(0.75f, 0.85f), new Vector2(0.75f, 0.85f), new Vector2(0.58f, 0.85f), new Vector2(0.55f, 0.2f) }, T(0.90f), 16); for (int s = -1; s <= 1; s += 2) m.Box(o + new Vector3(s * 0.72f, 1.2f, 0), new Vector3(0.12f, 1.7f, 0.12f), 0.02f, T(0.55f)); Prism(m, o + new Vector3(0, 2.0f, 0), 2.1f, 0.6f, 1.5f, RedC, RedC); }
            if (Spot(z0, 3.0f, 9, 30, out float cx, out float cz, false)) for (int a = 0; a < 5; a++) for (int b = 0; b < 6; b++) { var p = new Vector3(cx - 2 + a, GY, cz - 2.2f + b * 0.9f); m.BobBase = GY; m.Bob = 0.08f; m.Cyl(p, p + Vector3.up * 1.7f, 0.05f, 0.03f, 0.01f, Palette.Hex(0x3E9E4B), 6); m.Ball(p + new Vector3(0.08f, 1.15f, 0), new Vector3(0.11f, 0.26f, 0.11f), Yel, 8); for (int s = -1; s <= 1; s += 2) m.At(p + new Vector3(s * 0.16f, 0.8f, 0), Quaternion.Euler(0, 0, s * -38)).Ball(Vector3.zero, new Vector3(0.05f, 0.36f, 0.02f), Palette.Hex(0x58B947), 6); m.Reset(); m.Bob = 0; } // кукуруза
            Greens(m, z0, 16, (p, k) => { if (k > 1.0f) Bush(m, p, k); else { m.BobBase = GY; m.Bob = 0.08f; m.Cyl(p, p + Vector3.up * 1.2f, 0.12f, 0.1f, 0.03f, T(0.55f), 7); m.Ball(p + Vector3.up * 2.9f * k, new Vector3(0.7f, 2.1f, 0.7f) * k, T(0.88f), 12); m.Bob = 0; } });
        }

        // ---------------------------------------------------------------- стройка
        void Site(MeshB m, float z0)
        {
            for (int i = 0; i < 4; i++) if (Spot(z0, 4.4f, 14, 38, out float x, out float z))
                {
                    float w = _r.Range(5.5f, 7.5f), d = _r.Range(5f, 6.5f); int n = _r.Int(1, 5); Box(x, z, w, d); var o = new Vector3(x, GY, z); for (int f = 0; f <= n; f++) { m.Box(o + Vector3.up * (f * 2.4f + 0.1f), new Vector3(w, 0.22f, d), 0.03f, T(0.93f - 0.02f * f), 1); if (f < n) for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b += 2) m.Box(o + new Vector3(a * (w * 0.5f - 0.3f), f * 2.4f + 1.3f, b * (d * 0.5f - 0.3f)), new Vector3(0.32f, 2.3f, 0.32f), 0.03f, T(0.80f), 1); if (f < n - 1) m.Box(o + new Vector3((f % 2 == 0 ? -1 : 1) * w * 0.25f, f * 2.4f + 1.1f, -d * 0.5f + 0.2f), new Vector3(w * 0.45f, 1.9f, 0.16f), 0.02f, f % 2 == 0 ? Org : T(0.7f), 1); }
                    for (int k = 0; k < 6; k++) m.Cyl(o + new Vector3((k - 2.5f) * w / 6, n * 2.4f + 0.2f, 0), o + new Vector3((k - 2.5f) * w / 6 + 0.1f, n * 2.4f + 1.1f, 0), 0.03f, 0.03f, 0.005f, T(0.35f), 5);
                }
            if (Spot(z0, 1.6f, 15, 26, out float cx, out float cz)) // башенный кран
            {
                var o = new Vector3(cx, GY, cz); float H = 15, dir = cx > 0 ? -1 : 1; for (int s = -1; s <= 1; s += 2) for (int q = -1; q <= 1; q += 2) m.Box(o + new Vector3(s * 0.45f, H * 0.5f, q * 0.45f), new Vector3(0.12f, H, 0.12f), 0.02f, Yel, 1); for (int i = 0; i < 12; i++) { float y = 0.6f + i * 1.2f; m.At(o + new Vector3(0, y, -0.45f), Quaternion.Euler(0, 0, i % 2 == 0 ? 52 : -52)).Box(Vector3.zero, new Vector3(1.45f, 0.08f, 0.08f), 0.01f, Yel, 1); m.At(o + new Vector3(-0.45f * dir * -1, y, 0), Quaternion.Euler(0, 90, i % 2 == 0 ? 52 : -52)).Box(Vector3.zero, new Vector3(1.45f, 0.08f, 0.08f), 0.01f, Yel, 1); } m.Reset();
                m.Box(o + new Vector3(dir * 3.2f, H + 0.2f, 0), new Vector3(13f, 0.28f, 0.5f), 0.05f, Yel, 1); m.Box(o + new Vector3(0, H + 0.9f, 0), new Vector3(1.2f, 1.2f, 1.2f), 0.1f, T(1)); m.Box(o + new Vector3(-dir * 2.8f, H - 0.4f, 0), new Vector3(1.2f, 1.1f, 0.9f), 0.06f, Navy); m.Cyl(o + new Vector3(dir * 6.5f, H - 6, 0), o + new Vector3(dir * 6.5f, H, 0), 0.03f, 0.03f, 0.005f, Navy, 5); m.Box(o + new Vector3(dir * 6.5f, H - 6.8f, 0), new Vector3(1.7f, 1.4f, 1.2f), 0.06f, RedC); m.Cyl(o + new Vector3(0, H + 0.4f, 0), o + new Vector3(0, H + 3, 0), 0.12f, 0.05f, 0.02f, Yel, 6);
            }
            for (int i = 0; i < 4; i++) if (Spot(z0, 1.5f, 9, 30, out float x, out float z)) { int k = _r.Int(0, 3); var o = new Vector3(x, GY, z); if (k == 0) m.Lathe(o, new[] { new Vector2(1.7f, 0), new Vector2(1.0f, 0.7f), new Vector2(0.3f, 1.15f), new Vector2(0, 1.2f) }, Palette.Hex(0xEBC98A), 16); else if (k == 1) { Box(x, z, 2.4f, 2.0f); m.Box(o + Vector3.up * 0.75f, new Vector3(2.8f, 1.5f, 1.6f), 0.05f, _r.Pick(new[] { RedC, Palette.Hex(0x2F7BF2), Org }), 1); for (int q = -4; q <= 4; q++) m.Box(o + new Vector3(q * 0.3f, 0.75f, -0.82f), new Vector3(0.08f, 1.3f, 0.05f), 0.01f, T(0.45f), 1); } else for (int q = 0; q < 5; q++) m.Cyl(o + new Vector3(-1.2f, 0.22f + (q > 2 ? 0.38f : 0), (q % 3 - 1) * 0.46f + (q > 2 ? 0.23f : 0)), o + new Vector3(1.2f, 0.22f + (q > 2 ? 0.38f : 0), (q % 3 - 1) * 0.46f + (q > 2 ? 0.23f : 0)), 0.21f, 0.21f, 0.02f, T(0.82f), 12); }
            Greens(m, z0, 13, (p, k) => { m.Box(p + Vector3.up * 0.03f, new Vector3(0.6f, 0.06f, 0.6f), 0.02f, Org, 1); m.Cyl(p, p + Vector3.up * 0.95f, 0.24f, 0.05f, 0.02f, Org, 10); m.Cyl(p + Vector3.up * 0.35f, p + Vector3.up * 0.58f, 0.178f, 0.130f, 0.003f, Wht, 10); });
        }

        // ---------------------------------------------------------------- парк аттракционов
        void Park(MeshB m, float z0)
        {
            if (Spot(z0, 5.2f, 18, 30, out float wx, out float wz)) // колесо обозрения крутится
            {
                Box(wx, wz, 5, 2); var o = new Vector3(wx, GY, wz); for (int s = -1; s <= 1; s += 2) for (int q = -1; q <= 1; q += 2) m.Cyl(o + new Vector3(s * 2.6f, 0, q * 0.8f), o + new Vector3(0, 6.2f, q * 0.8f), 0.18f, 0.14f, 0.03f, T(0.98f), 8); var b = new MeshB(); b.At(Vector3.zero, Quaternion.Euler(90, 0, 0)); for (int q = -1; q <= 1; q += 2) b.Torus(new Vector3(0, q * 0.5f, 0), 5.2f, 0.11f, Wht, 40, 6); b.Reset(); var cs = new[] { Yel, RedC, Palette.Hex(0x35B7F5), Palette.Hex(0x57E08A) }; for (int i = 0; i < 12; i++) { float a = i * 30 * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); b.Cyl(Vector3.zero, d * 5.2f, 0.05f, 0.05f, 0.01f, Wht, 5); b.Ball(d * 5.6f, new Vector3(0.62f, 0.62f, 0.55f), cs[i % 4], 10); } b.Ball(Vector3.zero, 0.5f, RedC, 12); _spin.Add(Kit.Obj("wheel", _root, b.ToMesh("wheel"), Kit.Clay, o + new Vector3(0, 6.2f, 0)).transform);
            }
            for (int i = 0; i < 3; i++) if (Spot(z0, 3.1f, 12, 34, out float x, out float z)) { var o = new Vector3(x, GY, z); var c = _r.Pick(new[] { RedC, Palette.Hex(0x9B5CFF), Palette.Hex(0x35B7F5), Org }); m.BobBase = GY; m.Bob = 0.05f; const int n = 16; for (int k = 0; k < n; k++) { float a = k * 2 * Mathf.PI / n, b = (k + 1) * 2 * Mathf.PI / n; Vector3 A = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), B2 = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); var cc = k % 2 == 0 ? c : Wht; m.Quad(o + B2 * 2.7f, o + B2 * 2.7f + Vector3.up * 2.1f, o + A * 2.7f + Vector3.up * 2.1f, o + A * 2.7f, cc); m.Quad(o + B2 * 3.0f + Vector3.up * 2.0f, o + Vector3.up * 4.6f, o + Vector3.up * 4.6f, o + A * 3.0f + Vector3.up * 2.0f, cc); } m.Ball(o + Vector3.up * 4.7f, 0.2f, Yel, 8); m.Bob = 0; }
            for (int i = 0; i < 4; i++) if (Spot(z0, 1.1f, 9.5f, 26, out float x, out float z)) { var o = new Vector3(x, GY, z); if (i % 2 == 0) { m.Box(o + Vector3.up * 0.65f, new Vector3(1.8f, 1.3f, 1.2f), 0.06f, T(1)); m.Box(o + Vector3.up * 2.15f, new Vector3(2.2f, 0.24f, 1.7f), 0.1f, RedC); for (int s = -1; s <= 1; s += 2) m.Cyl(o + new Vector3(s * 0.8f, 1.2f, -0.4f), o + new Vector3(s * 0.8f, 2.1f, -0.4f), 0.05f, 0.05f, 0.01f, Wht, 6); m.Ball(o + new Vector3(0, 2.75f, 0), new Vector3(0.55f, 0.5f, 0.55f), Palette.Hex(0xFFB5D8), 12); m.Cyl(o + new Vector3(0, 2.2f, 0), o + new Vector3(0, 2.6f, 0), 0.05f, 0.05f, 0.01f, Wht, 6); } else { m.Cyl(o, o + Vector3.up * 0.4f, 1.2f, 1.2f, 0.08f, T(0.98f), 20); for (int k = 0; k < 5; k++) { float a = k * 72 * Mathf.Deg2Rad; var q = o + new Vector3(Mathf.Cos(a) * 0.8f, 0.75f, Mathf.Sin(a) * 0.8f); m.Ball(q, new Vector3(0.34f, 0.3f, 0.34f), new[] { Yel, RedC, Palette.Hex(0x35B7F5), Palette.Hex(0x57E08A), Org }[k], 10); } } }
            Greens(m, z0, 18, (p, k) => { m.BobBase = GY; m.Bob = 0.10f; if (k > 1.05f) { m.Cyl(p, p + Vector3.up * 1.9f, 0.05f, 0.05f, 0.01f, Wht, 6); m.At(p + Vector3.up * 2.5f, Quaternion.Euler(90, 0, 0)).Torus(Vector3.zero, 0.42f, 0.20f, RedC, 18, 8); m.Ball(Vector3.zero, new Vector3(0.38f, 0.16f, 0.38f), Wht, 10); m.Reset(); } else Tree(m, p, k); m.Bob = 0; });
        }

        // ---------------------------------------------------------------- рынок
        void Market(MeshB m, float z0)
        {
            for (int i = 0; i < 9; i++) if (Spot(z0, 1.9f, 10.5f, 30, out float x, out float z, true, 7))
                {
                    Box(x, z, 3.2f, 1.8f); var o = new Vector3(x, GY, z); var c = _r.Pick(new[] { RedC, Palette.Hex(0x35C977), Palette.Hex(0x2F7BF2), Org, Palette.Hex(0x9B5CFF) }); m.Box(o + Vector3.up * 0.5f, new Vector3(3.2f, 1.0f, 1.3f), 0.05f, T(0.96f), 1); for (int s = -1; s <= 1; s += 2) for (int q = -1; q <= 1; q += 2) m.Cyl(o + new Vector3(s * 1.5f, 0, q * 0.7f), o + new Vector3(s * 1.5f, q < 0 ? 2.1f : 2.7f, q * 0.7f), 0.05f, 0.05f, 0.01f, T(0.5f), 6); for (int k = 0; k < 8; k++) { float a = -1.7f + k * 0.425f; var cc = k % 2 == 0 ? c : Wht; m.Quad(o + new Vector3(a, 1.95f, -1.1f), o + new Vector3(a, 2.75f, 0.8f), o + new Vector3(a + 0.425f, 2.75f, 0.8f), o + new Vector3(a + 0.425f, 1.95f, -1.1f), cc); m.Quad(o + new Vector3(a, 1.72f, -1.1f), o + new Vector3(a, 1.95f, -1.1f), o + new Vector3(a + 0.425f, 1.95f, -1.1f), o + new Vector3(a + 0.425f, 1.72f, -1.1f), cc); m.Quad(o + new Vector3(a + 0.425f, 2.75f, 0.8f), o + new Vector3(a, 2.75f, 0.8f), o + new Vector3(a, 1.95f, 0.8f), o + new Vector3(a + 0.425f, 1.95f, 0.8f), T(0.7f)); }
                    for (int b = -1; b <= 1; b++) { var f = _r.Pick(new[] { RedC, Org, Yel, Palette.Hex(0x58B947), Palette.Hex(0x8E3BC4) }); for (int k = 0; k < 5; k++) m.Ball(o + new Vector3(b * 1.0f + (k % 3 - 1) * 0.24f, 1.10f + (k > 2 ? 0.16f : 0), -0.25f + (k > 2 ? 0.05f : 0) + (k % 2) * 0.16f), 0.15f, f, 7); }
                }
            for (int i = 0; i < 2; i++) { float w = _r.Range(6, 9), d = _r.Range(5, 7); if (Spot(z0, w * 0.6f, 28, 44, out float x, out float z)) { Box(x, z, w, d); House(m, x, z, w, _r.Range(4, 8), d, x > 0 ? -1 : 1, 0.42f, 0.56f, 0); } }
            Greens(m, z0, 14, (p, k) => { if (k < 0.95f) { var c = _r.Pick(new[] { Palette.Hex(0xD9B98C), Palette.Hex(0xC39B66) }); m.Box(p + Vector3.up * 0.35f, new Vector3(0.8f, 0.7f, 0.7f), 0.04f, c, 1); if (k < 0.8f) m.At(p + Vector3.up * 0.95f, Quaternion.Euler(0, 24, 0)).Box(Vector3.zero, new Vector3(0.6f, 0.5f, 0.55f), 0.04f, c, 1); m.Reset(); } else { m.Cyl(p, p + Vector3.up * 2.2f, 0.05f, 0.05f, 0.01f, T(0.5f), 6); m.Lathe(p + Vector3.up * 1.9f, new[] { new Vector2(1.25f, 0), new Vector2(0.7f, 0.35f), new Vector2(0, 0.55f) }, k > 1.1f ? RedC : Yel, 10); } });
        }

        // ---------------------------------------------------------------- ночной город
        void Night(MeshB m, float z0)
        {
            for (int i = 0; i < 9; i++) { float w = _r.Range(4.5f, 8f), d = _r.Range(4.5f, 7f); if (Spot(z0, Mathf.Max(w, d) * 0.58f, 13, 46, out float x, out float z)) { Box(x, z, w, d); float h = _r.Range(6f, 11f) + (Mathf.Abs(x) > 24 ? _r.Range(4, 12) : 0); House(m, x, z, w, h, d, x > 0 ? -1 : 1, 0.20f, 0.30f, 0.55f); if (Mathf.Abs(x) < 30 && _r.Chance(0.5f)) { var ns = Signs; var l = new Label(_root, _r.Pick(ns), new Vector3(x, GY + h + 1.5f, z - d * 0.5f), 1.5f, _r.Pick(new[] { Palette.Hex(0xFF7AD9), Palette.Hex(0x7AF0FF), Palette.Hex(0xFFE28A) }), Palette.Hex(0x2A0C5A), 0.30f, false, 1); l.tr.localRotation = Quaternion.Euler(0, x > 0 ? 16 : -16, 0); } } }
            Greens(m, z0, 13, (p, k) => { if (k < 1.0f) Tree(m, p, k, 0.55f); else { m.Cyl(p, p + Vector3.up * 3.4f, 0.07f, 0.05f, 0.01f, T(0.55f), 6); m.Glow = 1; m.Ball(p + Vector3.up * 3.6f, 0.30f, Palette.Hex(0xFFF0B0), 10); m.Glow = 0; } });
        }
        static string[] Signs => Loc.A("ШАУРМА 24|СОН?|КАРАОКЕ|АПТЕКА|НЕ СПИ|ПВЗ|ЛОМБАРД|МАМАЛЫГА", "SHAWARMA 24|SLEEP?|KARAOKE|PHARMACY|STAY UP|PARCELS|PAWN SHOP|MAMALYGA");

        // ---------------------------------------------------------------- луна (почему-то)
        void Space(MeshB m, float z0)
        {
            for (int i = 0; i < 5; i++) if (Spot(z0, 2.8f, 10, 40, out float x, out float z, false)) { float r = _r.Range(1.3f, 2.6f); m.Lathe(new Vector3(x, GY, z), new[] { new Vector2(r * 1.35f, 0), new Vector2(r, 0.42f), new Vector2(r * 0.88f, 0.40f), new Vector2(r * 0.7f, 0.05f), new Vector2(0, 0.03f) }, T(0.52f), 20); }
            for (int i = 0; i < 3; i++) if (Spot(z0, 2.7f, 13, 34, out float x, out float z)) { var o = new Vector3(x, GY, z); m.Ball(o, new Vector3(2.6f, 2.4f, 2.6f), T(0.93f), 18); m.Box(o + new Vector3(0, 0.8f, -2.4f), new Vector3(1.3f, 1.6f, 0.9f), 0.3f, T(0.80f)); m.Glow = 1; for (int k = -1; k <= 1; k++) m.Ball(o + new Vector3(k * 1.1f, 1.45f, -1.95f + 0.25f * Mathf.Abs(k)), 0.22f, Palette.Hex(0x8FF7E6), 8); m.Glow = 0; m.Cyl(o + Vector3.up * 2.3f, o + Vector3.up * 3.6f, 0.05f, 0.03f, 0.01f, T(0.9f), 6); m.Ball(o + Vector3.up * 3.7f, 0.12f, RedC, 8); }
            if (Spot(z0, 2, 12, 24, out float rx, out float rz)) { var o = new Vector3(rx, GY, rz); m.Lathe(o, new[] { new Vector2(0.55f, 0.5f), new Vector2(0.95f, 1.6f), new Vector2(1.0f, 3.4f), new Vector2(0.72f, 4.9f), new Vector2(0.3f, 5.9f), new Vector2(0, 6.2f) }, Wht, 18, new[] { Navy, Wht, Wht, RedC, RedC, RedC }); for (int k = 0; k < 3; k++) { float a = k * 120 + 30; m.At(o, Quaternion.Euler(0, a, 0)).Box(new Vector3(0, 0.95f, 1.05f), new Vector3(0.14f, 1.9f, 0.9f), 0.06f, RedC); } m.Reset(); m.Glow = 0.6f; m.Ball(o + new Vector3(0, 3.3f, -0.93f), new Vector3(0.36f, 0.36f, 0.16f), Palette.Hex(0x7AF0FF), 12); m.Glow = 0; }
            float px = _r.Sign * _r.Range(34, 60), py = _r.Range(4, 14), pr = _r.Range(4, 8); var pc = _r.Pick(new[] { Palette.Hex(0xFFB35C), Palette.Hex(0xFF7AB8), Palette.Hex(0x6BD9C5) }); m.Ball(new Vector3(px, py, z0 + 24), pr, pc, 22); m.At(new Vector3(px, py, z0 + 24), Quaternion.Euler(18, 0, 24)).Lathe(Vector3.zero, new[] { new Vector2(pr * 1.35f, 0), new Vector2(pr * 1.8f, 0.06f), new Vector2(pr * 1.35f, 0.12f) }, Color.Lerp(pc, Color.white, 0.5f), 34); m.Reset(); // планета с кольцом
            m.Glow = 1; for (int i = 0; i < 26; i++) { float x = _r.Sign * _r.Range(14, 90); m.Ball(new Vector3(x, _r.Range(-1, 20), z0 + _r.Range(0, 40)), _r.Range(0.05f, 0.16f), Wht, 6); } m.Glow = 0;
            Greens(m, z0, 12, (p, k) => { if (k > 1) m.Ball(p + Vector3.up * 0.1f, new Vector3(0.7f, 0.5f, 0.6f) * k, T(0.60f), 7); else { m.BobBase = GY; m.Bob = 0.10f; m.Cyl(p, p + Vector3.up * 1.4f * k, 0.12f, 0.16f, 0.04f, T(0.95f), 8); m.Lathe(p + Vector3.up * 1.3f * k, new[] { new Vector2(0.85f, 0), new Vector2(0.75f, 0.25f), new Vector2(0.4f, 0.55f), new Vector2(0, 0.62f) }, Palette.Hex(0x8FF7E6), 12); m.Bob = 0; } });
        }

        // ================================================================= столкновения во дворе
        /// <summary>Сдвигает круг радиуса r из домов, деревьев и насыпи.</summary>
        public void Push(ref float x, ref float z, float r)
        {
            z = Mathf.Clamp(z, -30, _p.Length + 26); x = Mathf.Clamp(x, -Far, Far); if (Mathf.Abs(x) < W + r + 0.2f && !_p.InGap(z, -r) && z < _p.Length + 5.5f) x = (x < 0 ? -1 : 1) * (W + r + 0.2f);
            foreach (var s in Solids) { float dx = x - s.X, dz = z - s.Z, ox = s.W + r - Mathf.Abs(dx), oz = s.D + r - Mathf.Abs(dz); if (ox <= 0 || oz <= 0) continue; if (ox < oz) x += dx < 0 ? -ox : ox; else z += dz < 0 ? -oz : oz; }
        }
    }
}
