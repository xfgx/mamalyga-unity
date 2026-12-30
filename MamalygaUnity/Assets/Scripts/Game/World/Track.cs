using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Дорога-насыпь и двор внизу. Рисунок дороги, дома и мелочи зависят от района; всё собрано в крупные сетки: 1 материал, мало вызовов отрисовки.
    /// Дома и крупные предметы двора попадают в Solids — внизу можно гулять и в них упираться.</summary>
    public sealed partial class Track
    {
        public struct Solid { public float X, Z, W, D; } // центр и полуразмеры
        public const float W = 3.7f, GY = -5f, Far = 36; readonly Transform _root; readonly LevelPlan _p; readonly Rng _r; public readonly List<LevelItem> Exits = new List<LevelItem>(); public readonly List<Solid> Solids = new List<Solid>(); readonly List<Vector3> _spots = new List<Vector3>(); readonly List<Transform> _spin = new List<Transform>(); District D => _p.District;
        static readonly Color Yel = Palette.Hex(0xFFC62E), RedC = Palette.Hex(0xE93B4E), Wht = Palette.Hex(0xFFFFFF), Navy = Palette.Hex(0x22315F), Org = Palette.Hex(0xFF7A1F);

        public Track(Transform root, LevelPlan plan)
        {
            _root = root; _p = plan; Slots.Tint = Q(0xFFFFFF); _r = new Rng(plan.Seed * 7 + plan.Number); foreach (var i in plan.Items) if (i.Kind == ItemKind.Exit) Exits.Add(i);
            Road(); for (float z = -70; z < plan.Length + 90; z += 40) Town(z);
        }
        static Color T(float t) => Kit.Tone(t);
        public LevelItem ExitAt(float z, float before = 0) { foreach (var e in Exits) if (!e.Used && z > e.Z - before && z < e.Z + e.Len) return e; return null; }
        readonly List<(GameObject go, float a, float b, float far)> _cull = new List<(GameObject, float, float, float)>();
        /// <summary>Показывать только когда герой рядом: far — сколько метров вперёд видно этот кусок.</summary>
        public void Cull(GameObject go, float a, float b, float far) => _cull.Add((go, a, b, far));
        public void Tick(float z) { foreach (var c in _cull) { bool on = c.a < z + c.far && c.b > z - 15; if (c.go.activeSelf != on) c.go.SetActive(on); } foreach (var s in _spin) if (s) s.localRotation = Quaternion.Euler(0, 0, Clock.Now * 14); }

        // ================================================================= дорога
        void Road()
        {
            float z = -46; var gaps = new List<LevelItem>(); foreach (var i in _p.Items) if (LevelPlan.IsGap(i)) gaps.Add(i); gaps.Add(new LevelItem { Z = _p.Length + 5.5f, Len = 0 });
            foreach (var g in gaps) { for (float a = z; a < g.Z; a += 52.8f) Piece(a, Mathf.Min(a + 52.8f, g.Z), a == z, a + 52.8f >= g.Z); z = g.Z + g.Len; if (g.Kind == ItemKind.Bridge) Bridge(g); }
        }
        /// <summary>Цвет материала с поправкой на район: ночью всё темнее и синее, на луне холоднее.</summary>
        public Color Q(int rgb, float k = 1) { var c = Palette.Hex(rgb); return D == District.Night ? new Color(c.r * 0.46f * k, c.g * 0.50f * k, c.b * 0.74f * k, 1) : D == District.Space ? new Color(Mathf.Min(1, c.r * 0.86f * k), Mathf.Min(1, c.g * 0.84f * k), Mathf.Min(1, c.b * k), 1) : Bits.K(c, k); }
        /// <summary>Дорожка к зданию: из того, чем мостят в этом районе.</summary>
        public void Lane(MeshB m, float x0, float x1, float y, float z0, float z1)
        {
            switch (D) { case District.Village: m.Mat(Tx.Dirt); Bits.Floor(m, x0, x1, y, z0, z1, Q(0xCDA878)); break; case District.Site: m.Mat(Tx.Concrete); Bits.Floor(m, x0, x1, y, z0, z1, Q(0xD2CABB)); break; case District.Park: m.Mat(Tx.Pave, -1, 1.1f); Bits.Floor(m, x0, x1, y, z0, z1, Q(0xF0D2BC)); break; case District.Market: m.Mat(Tx.Stone, -1, 0.7f); Bits.Floor(m, x0, x1, y, z0, z1, Q(0xBCA88A)); break; default: m.Mat(Tx.Tile, -1, 0.9f); Bits.Floor(m, x0, x1, y, z0, z1, Q(D == District.Space ? 0xC9CCDC : 0xCFC9BD)); break; } m.Mat(Tx.None);
        }

        void Bridge(LevelItem g)
        {
            for (int k = 0; k < g.N; k++)
            {
                float x = k == 0 ? g.X : -g.X; var m = new MeshB(); int n = Mathf.CeilToInt(g.Len / 0.42f); m.Mat(Tx.Wood, -1, 0.9f); for (int i = 0; i < n; i++) { float z = g.Z + (i + 0.5f) * g.Len / n; m.At(new Vector3(x + 0.05f * Mathf.Sin(i * 2.7f), -0.07f + 0.012f * Mathf.Sin(i * 5.3f), z), Quaternion.Euler(0, 2.8f * Mathf.Sin(i * 1.9f), 0)).Box(Vector3.zero, new Vector3(1.94f, 0.11f, g.Len / n * 0.90f), 0.02f, Q(0xB07C4A, 0.84f + 0.26f * Bits.H(i, g.Z)), 1); m.Mat(Tx.None); for (int s = -1; s <= 1; s += 2) m.Ball(new Vector3(s * 0.80f, 0.06f, 0), new Vector3(0.03f, 0.015f, 0.03f), Q(0x4A4E57), 5); m.Mat(Tx.Wood, -1, 0.9f); }
                m.Reset(); for (int s = -1; s <= 1; s += 2) { m.Mat(Tx.Wood, -1, 1, true); m.Box(new Vector3(x + s * 0.78f, -0.22f, g.Z + g.Len * 0.5f), new Vector3(0.14f, 0.18f, g.Len + 0.6f), 0.02f, Q(0x7E5630), 1); int p = Mathf.Max(2, Mathf.RoundToInt(g.Len / 1.6f)); Vector3 last = Vector3.zero; for (int i = 0; i <= p; i++) { float z = g.Z + i * g.Len / p; m.Mat(Tx.Wood, -1, 1, true); m.Cyl(new Vector3(x + s * 1.02f, -0.25f, z), new Vector3(x + s * 1.02f, 0.62f, z), 0.05f, 0.045f, 0.01f, Q(0x8A6238), 6); var q = new Vector3(x + s * 1.02f, 0.55f, z); m.Mat(Tx.Straw); if (i > 0) { var mid = (last + q) * 0.5f - Vector3.up * 0.12f; m.Cyl(last, mid, 0.022f, 0.022f, 0.004f, Q(0xCDB07A), 5); m.Cyl(mid, q, 0.022f, 0.022f, 0.004f, Q(0xCDB07A), 5); } last = q; } }
                m.Mat(Tx.None); Kit.Obj("bridge", _root, m.ToMesh("bridge"), Kit.Clay);
            }
        }
        public static bool OnPlank(LevelItem g, float x) => Mathf.Abs(x - g.X) < 1.12f || (g.N > 1 && Mathf.Abs(x + g.X) < 1.12f);

        /// <summary>Чем облицована насыпь: бетонные плиты, бут, шпунт, кирпич…</summary>
        void Bank(MeshB m, float x, float y0, float y1, float z0, float z1, int face)
        {
            switch (D)
            {
                case District.Village: m.Mat(Tx.Stone); Bits.Side(m, x, y0, y1, z0, z1, face, Q(0xB3A894), Q(0x6F7550)); break; case District.Site: m.Mat(Tx.Rib); Bits.Side(m, x, y0, y1, z0, z1, face, Q(0xC46A3A), Q(0x7E4A32)); break;
                case District.Park: m.Mat(Tx.Brick, -1, 1.3f); Bits.Side(m, x, y0, y1, z0, z1, face, Q(0xD58C76), Q(0x9A6256)); break; case District.Market: m.Mat(Tx.Stone, -1, 1.2f); Bits.Side(m, x, y0, y1, z0, z1, face, Q(0xCDB791), Q(0x8E7C62)); break;
                case District.Space: m.Mat(Tx.Moon, -1, 0.6f); Bits.Side(m, x, y0, y1, z0, z1, face, Q(0xA7A2BC), Q(0x6A6585)); break; case District.Night: m.Mat(Tx.Concrete); Bits.Side(m, x, y0, y1, z0, z1, face, Q(0xA3A3A8), Q(0x62646E)); break;
                default: m.Mat(Tx.Concrete); Bits.Side(m, x, y0, y1, z0, z1, face, Q(0xC2BDB2), Q(0x8D8E80)); break;
            }
            // пилястры и карниз
            var c = D == District.Village || D == District.Market ? Q(0xC9BB9E) : D == District.Site ? Q(0x8D9299) : D == District.Park ? Q(0xF0E4D6) : D == District.Space ? Q(0xC5C7D6) : Q(0xD2CDC2); m.Mat(D == District.Site ? Tx.Rust : D == District.Space ? Tx.Tile : Tx.Concrete);
for (float z = Mathf.Ceil(z0 / 6.6f) * 6.6f; z < z1 - 0.3f; z += 6.6f) { Bits.Bar(m, new Vector3(x + face * 0.06f, (y0 + y1) * 0.5f - 0.12f, z), new Vector3(0.24f, y1 - y0 - 0.2f, 0.66f), Bits.K(c, 0.92f)); Bits.Bar(m, new Vector3(x + face * 0.10f, y0 + 0.22f, z), new Vector3(0.36f, 0.44f, 0.86f), Bits.K(c, 0.72f)); }
            m.Mat(Tx.None);
        }
        /// <summary>Дорога художника: куски по 12 м, слегка растянутые под длину; бордюр у съездов опущен.</summary>
        bool Art(MeshB m, float z0, float z1)
        {
            string id = "road_" + D.ToString().ToLowerInvariant(); if (!Slots.Has(id)) return false; int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 12)); float l = (z1 - z0) / n; for (int i = 0; i < n; i++) Slots.Put(m, id, new Vector3(0, 0, z0 + i * l), 0, new Vector3(1, 1, l / 12), 0, true);
            void Low(MeshB b) { for (int i = 0; i < b.V.Count; i++) { var v = b.V[i]; if (v.y > -0.02f && Mathf.Abs(v.x) > W - 0.4f) foreach (var e in Exits) if (v.x * e.Side > 0 && v.z > e.Z - 0.05f && v.z < e.Z + e.Len + 0.05f) { v.y = -0.02f; b.V[i] = v; } } } Low(m); if (m.Own != null) foreach (var b in m.Own.Values) Low(b); return true;
        }
        void Piece(float z0, float z1, bool capA, bool capB)
        {
            var m = new MeshB(); bool art = Art(m, z0, z1); if (!art) Surface(m, z0, z1); m.Mat(Tx.None); m.Glow = 0; for (int s = -1; s <= 1 && !art; s += 2)
            {
                Bank(m, s * W, GY, 0, z0, z1, s); float e0 = z0; foreach (var e in Exits) if (e.Side == s && e.Z < z1 && e.Z + e.Len > e0) { Curb(m, s, e0, Mathf.Min(z1, e.Z)); e0 = e.Z + e.Len; } Curb(m, s, e0, z1);
            }
            for (int q = 0; q < 2; q++) if (q == 0 ? capA : capB) // торец у провала: срез дороги, арматура, полосатый брус
            {
                float z = q == 0 ? z0 : z1; int f = q == 0 ? -1 : 1; var r = new Vector3(-f, 0, 0); m.Mat(D == District.Village ? Tx.Soil : D == District.Space ? Tx.Moon : D == District.Market ? Tx.Stone : Tx.Concrete); m.Quad(new Vector3(0, 0, z) - r * W, new Vector3(0, 0, z) + r * W, new Vector3(0, GY, z) + r * W, new Vector3(0, GY, z) - r * W, Q(0xA79C8C), Q(0x5C5750)); m.Mat(Tx.Paint); int n = 12; for (int i = 0; i < n; i++) m.Box(new Vector3(-W + (i + 0.5f) * W * 2 / n, -0.10f, z - f * 0.09f), new Vector3(W * 2 / n, 0.24f, 0.28f), 0.02f, i % 2 == 0 ? Q(0xF2C230) : Q(0x2B2F38), 1); m.Mat(Tx.None);
            }
            Cull(Kit.Obj("road", _root, m.ToMesh("road"), Kit.Clay), z0, z1, 110);
        }
        /// <summary>Полосы вдоль или поперёк дороги.</summary>
        static void Mark(MeshB m, float x, float w, float a, float b, float y, Color c) => Bits.Floor(m, x - w * 0.5f, x + w * 0.5f, y, a, b, c, 4);
        void Dashes(MeshB m, float z0, float z1, float x, float w, float len, float step, Color c) { for (int i = Mathf.FloorToInt(z0 / step); i * step < z1; i++) { float a = Mathf.Max(z0, i * step + 0.4f), b = Mathf.Min(z1, i * step + 0.4f + len); if (b - a > 0.2f) Mark(m, x, w, a, b, 0.012f, c); } }
        void Zebra(MeshB m, float z0, float z1, float every, float off, Color c) { for (int i = Mathf.FloorToInt(z0 / every); i * every < z1; i++) { float z = i * every + off; if (z < z0 + 0.3f || z + 2.6f > z1 - 0.3f) continue; for (int k = 0; k < 7; k++) Mark(m, (k - 3) * 1.0f, 0.52f, z, z + 2.6f, 0.013f, c); } }
        void Hatch(MeshB m, float z0, float z1, float every) { for (int i = Mathf.FloorToInt(z0 / every); i * every < z1; i++) { float z = i * every + 7.3f, x = 2.3f * Mathf.Sin(i * 3.7f + _p.Number); if (z < z0 + 1 || z > z1 - 1) continue; m.Mat(Tx.Rust, -1, 0.7f); m.Cyl(new Vector3(x, -0.02f, z), new Vector3(x, 0.014f, z), 0.46f, 0.45f, 0.006f, Q(0x6A6360), 16); m.Mat(Tx.Tile, -1, 0.35f); m.Cyl(new Vector3(x, -0.02f, z), new Vector3(x, 0.022f, z), 0.37f, 0.37f, 0.006f, Q(0x7C7774), 16); } m.Mat(Tx.None); }
        void Surface(MeshB m, float z0, float z1)
        {
            switch (D)
            {
                case District.Village:
                {
                    m.Mat(Tx.Dirt); Bits.Floor(m, -W, W, 0, z0, z1, Q(0xC29A6B), 4); m.Mat(Tx.Soil); for (int s = -1; s <= 1; s += 2) Mark(m, s * 1.45f, 0.85f, z0, z1, 0.008f, Q(0x9C7750)); m.Mat(Tx.Grass); for (int s = -1; s <= 1; s += 2) Mark(m, s * 3.35f, 0.72f, z0, z1, 0.010f, Q(0x8DB24C)); for (float z = Mathf.Ceil(z0 / 2.3f) * 2.3f; z < z1 - 1.4f; z += 2.3f) Mark(m, 0.10f * Mathf.Sin(z), 0.34f + 0.16f * Bits.H(z), z, z + 1.2f + Bits.H(z, 2), 0.011f, Q(0x93B552)); m.Mat(Tx.None);
                    for (float z = Mathf.Ceil(z0) + 0.5f; z < z1 - 0.5f; z += 0.8f) { float h = Bits.H(z, 7); int s = h < 0.5f ? -1 : 1; if (h > 0.25f && h < 0.8f) Bits.Tuft(m, new Vector3(s * (3.12f + 0.4f * Bits.H(z, 3)), 0, z), 0.75f, Q(0x86B048)); else { m.Mat(Tx.Rock); m.Ball(new Vector3(s * (2.4f + 0.9f * Bits.H(z, 5)), 0.0f, z), new Vector3(0.10f, 0.05f, 0.08f) * (0.7f + Bits.H(z, 9)), Q(0xB5AC9C), 6); m.Mat(Tx.None); } } break;
                }
                case District.Site:
                {
                    const float c = 5.2f; m.Mat(Tx.Concrete, -1, 1.1f); for (int i = Mathf.FloorToInt(z0 / c); i * c < z1; i++) for (int k = -1; k <= 1; k += 2) { float a = Mathf.Max(z0, i * c), b = Mathf.Min(z1, i * c + c); if (b - a < 0.01f) continue; Bits.Floor(m, k < 0 ? -W : 0.02f, k < 0 ? -0.02f : W, 0, a, b - (b < z1 ? 0.05f : 0), Q(0xCBC2B2, 0.90f + 0.14f * Bits.H(i, k)), 6); } m.Mat(Tx.Dirt); Bits.Floor(m, -W, W, -0.012f, z0, z1, Q(0x7E6A50), 6); m.Mat(Tx.Soil); for (int s = -1; s <= 1; s += 2) { Mark(m, s * 1.05f, 0.30f, z0, z1, 0.008f, Q(0xA58F6E)); Mark(m, s * 1.75f, 0.30f, z0, z1, 0.008f, Q(0xA58F6E)); }
                    m.Mat(Tx.Paint); for (int i = Mathf.FloorToInt(z0 / 1.2f); i * 1.2f < z1 - 1.2f; i++) { float a = Mathf.Max(z0, i * 1.2f); for (int s = -1; s <= 1; s += 2) m.Quad(new Vector3(s * 3.28f - 0.17f, 0.011f, a), new Vector3(s * 3.28f - 0.17f, 0.011f, a + 0.6f), new Vector3(s * 3.28f + 0.17f, 0.011f, a + 0.95f), new Vector3(s * 3.28f + 0.17f, 0.011f, a + 0.35f), Q(0xF2C230)); } break;
                }
                case District.Park:
                {
                    m.Mat(Tx.Pave, -1, 1.1f); Bits.Floor(m, -2.55f, 2.55f, 0, z0, z1, Q(0xE9CDB2), 4); m.Mat(Tx.Brick, -1, 0.8f); for (int s = -1; s <= 1; s += 2) Mark(m, s * (W + 2.55f) * 0.5f, W - 2.55f, z0, z1, 0, Q(0xD9786A)); m.Mat(Tx.Concrete); for (int s = -1; s <= 1; s += 2) Mark(m, s * 2.55f, 0.14f, z0, z1, 0.010f, Q(0xF7F1E6)); m.Mat(Tx.Paint); for (int i = Mathf.FloorToInt(z0 / 7); i * 7 < z1; i++) { float z = i * 7 + 3; if (z < z0 + 1.2f || z > z1 - 1.2f) continue; var c = new[] { 0x4FB3E8, 0xF2C230, 0x6CC46A, 0xF2849E }[((i % 4) + 4) % 4]; for (int k = 0; k < 5; k++) { float a = k * 1.2566f, b = a + 0.6283f, d = a - 0.6283f; var o = new Vector3(1.3f * Mathf.Sin(i * 2.2f), 0.012f, z); Vector3 P(float an, float r) => o + new Vector3(Mathf.Sin(an) * r, 0, Mathf.Cos(an) * r); m.Quad(o, P(d, 0.36f), P(a, 0.86f), P(b, 0.36f), Q(c)); } } break; // звёзды на плитке
                }
                case District.Market:
                    m.Mat(Tx.Stone, -1, 0.72f); Bits.Floor(m, -W, W, 0, z0, z1, Q(0xB29C80), 4); m.Mat(Tx.Concrete, -1, 0.6f); for (int s = -1; s <= 1; s += 2) Mark(m, s * 1.55f, 0.50f, z0, z1, 0.010f, Q(0xD9CCB4)); m.Mat(Tx.Tile, -1, 0.5f); Mark(m, 0, 0.30f, z0, z1, 0.010f, Q(0x8E8070)); break;
                case District.Night:
                    m.Mat(Tx.Asphalt); Bits.Floor(m, -W, W, 0, z0, z1, Q(0x9094A6), 4); m.Mat(Tx.Paint); m.Glow = 0.55f; for (int k = -1; k <= 1; k += 2) { Dashes(m, z0, z1, k * 1.25f, 0.14f, 2.4f, 4.8f, C_(0xFFE07A)); Mark(m, k * 3.28f, 0.10f, z0, z1, 0.012f, C_(0xE9F0FF)); } Zebra(m, z0, z1, 41, 12, C_(0xDDE6FF)); m.Glow = 0; Hatch(m, z0, z1, 23); break;
                case District.Space:
                    m.Mat(Tx.Tile, -1, 1.5f); Bits.Floor(m, -W, W, 0, z0, z1, Q(0xC3C6D8), 4); m.Mat(Tx.Rib, -1, 0.8f); Mark(m, 0, 1.5f, z0, z1, 0.008f, Q(0xA3A8C2)); m.Mat(Tx.None); m.Glow = 1; for (int s = -1; s <= 1; s += 2) { Mark(m, s * 3.1f, 0.10f, z0, z1, 0.012f, C_(0x8FF7E6)); Dashes(m, z0, z1, s * 0.75f, 0.06f, 1.0f, 2.0f, C_(0xB6A6FF)); } m.Glow = 0; Hatch(m, z0, z1, 19); break;
                default:
                    m.Mat(Tx.Asphalt); Bits.Floor(m, -W, W, 0, z0, z1, Q(0x868B92), 4); for (int i = Mathf.FloorToInt(z0 / 17); i * 17 < z1; i++) { float z = i * 17 + 9 * Bits.H(i, 4), x = -1.8f + 3.6f * Bits.H(i, 8); if (z > z0 + 0.5f && z < z1 - 3) Mark(m, x, 1.1f + Bits.H(i, 2), z, z + 1.4f + 1.2f * Bits.H(i, 3), 0.006f, Q(0x62676E)); } // заплатки
                    m.Mat(Tx.Paint); for (int k = -1; k <= 1; k += 2) { Dashes(m, z0, z1, k * 1.25f, 0.13f, 2.4f, 4.8f, Q(0xF3F4F2)); Mark(m, k * 3.28f, 0.11f, z0, z1, 0.012f, Q(0xF0F1EE)); } Zebra(m, z0, z1, 37, 15, Q(0xF4F5F3)); Hatch(m, z0, z1, 29); break;
            }
        }
        static Color C_(int rgb) => Palette.Hex(rgb);
        void Curb(MeshB m, int s, float a, float b)
        {
            if (b - a < 0.6f) return; float len = D == District.Site || D == District.Park ? 1.6f : D == District.Village ? 2.6f : 3.2f; int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / len)); float l = (b - a) / n; float x = s * (W - 0.02f);
            if (D == District.Village) { m.Mat(Tx.Wood, -1, 1, true); for (int i = 0; i <= n; i++) { m.Cyl(new Vector3(x, -0.1f, a + i * l), new Vector3(x, 0.52f, a + i * l), 0.085f, 0.075f, 0.02f, Q(0x8C6640), 6); if (i < n) m.Cyl(new Vector3(x, 0.36f, a + i * l), new Vector3(x, 0.36f + 0.03f * Mathf.Sin(i * 3), a + (i + 1) * l), 0.055f, 0.05f, 0, Q(0xA57C4E), 6); } m.Mat(Tx.None); return; } // жерди
            m.Mat(D == District.Site ? Tx.Paint : Tx.Concrete, -1, 0.7f); for (int i = 0; i < n; i++) { var c = D == District.Site ? (i % 2 == 0 ? Q(0xF2C230) : Q(0x2E323B)) : D == District.Park ? (i % 2 == 0 ? Q(0xFBF6EC) : Q(0xF07FA8)) : D == District.Market ? Q(0xD8C6A2, 0.95f + 0.1f * Bits.H(i, a)) : D == District.Space ? Q(0xD6D9E6) : Q(0xD9D5CB, 0.93f + 0.1f * Bits.H(i, a)); m.Box(new Vector3(x, 0.06f, a + (i + 0.5f) * l), new Vector3(0.34f, 0.42f, l - 0.03f), 0.05f, c, 1); }
            m.Mat(Tx.None); if (D == District.Night || D == District.Space) { m.Glow = 1; var c = D == District.Night ? C_(0x5CF2FF) : C_(0xB6A6FF); m.Box(new Vector3(x - s * 0.175f, 0.12f, (a + b) * 0.5f), new Vector3(0.02f, 0.05f, b - a - 0.2f), 0, c); m.Glow = 0; }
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

        // ================================================================= столкновения во дворе
        /// <summary>Сдвигает круг радиуса r из домов, деревьев и насыпи.</summary>
        public void Push(ref float x, ref float z, float r)
        {
            z = Mathf.Clamp(z, -30, _p.Length + 26); x = Mathf.Clamp(x, -Far, Far); if (Mathf.Abs(x) < W + r + 0.2f && !_p.InGap(z, -r) && z < _p.Length + 5.5f) x = (x < 0 ? -1 : 1) * (W + r + 0.2f);
            foreach (var s in Solids) { float dx = x - s.X, dz = z - s.Z, ox = s.W + r - Mathf.Abs(dx), oz = s.D + r - Mathf.Abs(dz); if (ox <= 0 || oz <= 0) continue; if (ox < oz) x += dx < 0 ? -ox : ox; else z += dz < 0 ? -oz : oz; }
        }
    }
}
