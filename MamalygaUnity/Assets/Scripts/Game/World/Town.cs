using Mamalyga.Core;
using UnityEngine;
using static Mamalyga.Game.Bits;

namespace Mamalyga.Game
{
    /// <summary>Дворы по районам: дома, деревья, дворовые мелочи и дальний план. Собирается кусками по 40 м в одну сетку.</summary>
    public sealed partial class Track
    {
        Color SkyC => Kit.Pal.Sky;
        void Town(float z0)
        {
            var m = new MeshB(); var fine = new[] { new MeshB(), new MeshB() }; FineInto(fine, z0 + 20); float g = GY; const float st = 8;
            switch (D) // земля
            {
                case District.Village: m.Mat(Tx.Grass); Floor(m, -95, 95, g, z0, z0 + 40, Q(0x93BB50), st); m.Mat(Tx.Dirt); Path(m, z0, Q(0xBE9868)); break;
                case District.Site: m.Mat(Tx.Dirt); Floor(m, -95, 95, g, z0, z0 + 40, Q(0xC79B62), st); m.Mat(Tx.Soil); Path(m, z0, Q(0x9E7D55)); break;
                case District.Park: m.Mat(Tx.Grass); Floor(m, -95, 95, g, z0, z0 + 40, Q(0x86B755), st); m.Mat(Tx.Pave, -1, 1.1f); Path(m, z0, Q(0xEBC6B4)); break;
                case District.Market: m.Mat(Tx.Pave, -1, 1.2f); Floor(m, -95, 95, g, z0, z0 + 40, Q(0xB59D7C), st); m.Mat(Tx.Stone); Path(m, z0, Q(0xA8937A)); break;
                case District.Night: m.Mat(Tx.Asphalt); Floor(m, -95, 95, g, z0, z0 + 40, Q(0x8C909C), st); m.Mat(Tx.Tile, -1, 0.9f); Path(m, z0, Q(0xC4C2BE)); break;
                case District.Space: m.Mat(Tx.Moon); Floor(m, -95, 95, g, z0, z0 + 40, Q(0xBDB8CC), st); m.Mat(Tx.Tile); Path(m, z0, Q(0xB9BED2)); break;
                default: m.Mat(Tx.Grass); Floor(m, -95, 95, g, z0, z0 + 40, Q(0x8AAF58), st); m.Mat(Tx.Tile, -1, 0.9f); Path(m, z0, Q(0xC6BFB2)); break;
            }
            m.Mat(Tx.None);
            switch (D) { case District.Blocks: Blocks(m, z0); break; case District.Village: Village(m, z0); break; case District.Site: Site(m, z0); break; case District.Park: Park(m, z0); break; case District.Market: Market(m, z0); break; case District.Night: Night(m, z0); break; default: Space(m, z0); break; }
            m.Mat(Tx.None); Line(m, z0); Ground(m, z0); m.Mat(Tx.None); FineInto(null, 0); Cull(Kit.Obj("town", _root, m.ToMesh("town"), Kit.ClaySee), z0, z0 + 40, 104); for (int i = 0; i < 2; i++) if (fine[i].Any) Cull(Kit.Obj("fine", _root, fine[i].ToMesh("fine"), Kit.ClaySee), z0 + i * 20, z0 + i * 20 + 20, 46);
        }
        static void Path(MeshB m, float z0, Color c) { for (int s = -1; s <= 1; s += 2) Floor(m, s > 0 ? 6 : -9, s > 0 ? 9 : -6, GY + 0.02f, z0, z0 + 40, c, 8); }
        /// <summary>Мелкая жизнь у дороги: трава, цветы, камешки.</summary>
        void Ground(MeshB m, float z0)
        {
            if (D == District.Night || D == District.Market) return; int n = D == District.Village ? 90 : D == District.Space || D == District.Site ? 26 : 62; for (int i = 0; i < n; i++)
            {
                float u = H(i, z0), x = (H(i, z0 + 3) < 0.5f ? -1 : 1) * (u < 0.35f ? 4.0f + u * 5.2f : 9.2f + (u - 0.35f) * 20), z = z0 + 40 * H(i, z0 + 7); if (z > _p.Length - 5 && Mathf.Abs(x) < 11) continue; bool ex = false; foreach (var e in Exits) if (x * e.Side > 0 && z > e.Z - 5 && z < e.Z + 46) ex = true; if (ex) continue; var p = new Vector3(x, GY, z); float h = H(i, 11); m = Fine(m, z);
                if (D == District.Space || D == District.Site) { m.Mat(D == District.Space ? Tx.Moon : Tx.Rock, -1, 0.4f); m.Lump(p, new Vector3(0.22f, 0.16f, 0.19f) * (0.6f + 1.3f * h), Q(D == District.Space ? 0xACA7C0 : 0xC7B495), 6, i, 0.16f, 0.6f); continue; }
                if (h < 0.80f) Tuft(m, p, 0.9f + 0.8f * H(i, 13), Q(D == District.Park ? 0x6FA845 : 0x7DA648)); else Flower(m, p, 1.1f, Q(new[] { 0xF4F2EA, 0xF2C230, 0xE86A8C, 0x8E7BE0 }[i % 4]));
            }
            m.Mat(Tx.None);
        }

        /// <summary>Верёвка на столбах вдоль дороги: бельё, флажки, фонарики — у каждого района своё.</summary>
        void Line(MeshB m, float z0)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                if (_r.Chance(0.25f)) continue; float x = s * (W + 1.7f), a = z0 + _r.Range(2, 10), b = a + 22; bool bad = b > _p.Length - 6 || a < -4; foreach (var e in Exits) if (e.Side == s && b > e.Z - 7 && a < e.Z + 36) bad = true; if (bad) continue; float h = 1.9f; bool wood = D == District.Village || D == District.Blocks || D == District.Market;
                for (int i = 0; i <= 2; i++) { m.Mat(wood ? Tx.Wood : Tx.Paint, -1, 1, wood); m.Cyl(new Vector3(x, GY, a + i * 11), new Vector3(x, h + 0.25f, a + i * 11), 0.11f, 0.08f, 0.03f, wood ? Q(0x94704A) : D == District.Site ? C(0xE8762C) : D == District.Park ? Q(0xF7F1E8) : Q(0x8F96A6), 8); m.Mat(Tx.None); if (D == District.Night) { m.Glow = 1; m.Ball(new Vector3(x, h + 0.45f, a + i * 11), 0.26f, C(0xFFF0B0), 10); m.Glow = 0; } else m.Ball(new Vector3(x, h + 0.27f, a + i * 11), 0.10f, Q(0xD9B24A), 7); }
                var big = m; const int n = 22; for (int i = 0; i < n; i++)
                {
                    float u = i / (float)n, u1 = (i + 1) / (float)n; float Y(float t) { float q = t * 2 % 1; return h - 0.55f * 4 * q * (1 - q) * 0.6f; } var p = new Vector3(x, Y(u), a + 22 * u); m = Fine(m, p.z); m.Mat(Tx.None); m.Cyl(p, new Vector3(x, Y(Mathf.Min(u1, 0.9999f)), a + 22 * u1), 0.018f, 0.018f, 0.004f, Q(0x4B4E57), 5); if (i % 2 == 0 || i == 0) continue; float y = p.y; m.BobBase = y - 1; int k = _r.Int(0, 5);
                    Hang(m, new Vector3(x, y, p.z), k);
                }
                m = big;
            }
        }
        void Greens(MeshB m, float z0, int n, System.Action<Vector3, float> make) { for (int i = 0; i < n; i++) { float x = _r.Sign * _r.Range(6.8f, 36), z = z0 + _r.Range(0, 40), k = _r.Range(0.7f, 1.25f); if (!Free(x, z, 0.8f)) continue; Take(x, z, 0.7f); Solids.Add(new Solid { X = x, Z = z, W = 0.28f, D = 0.28f }); make(new Vector3(x, GY, z), k); } }
        /// <summary>Дальний план: ряд силуэтов за дворами, чтобы горизонт не был пустым.</summary>
        void Back(float z0, int n, float x0, float x1, System.Action<float, float, int> make) { for (int s = -1; s <= 1; s += 2) for (int i = 0; i < n; i++) make(s * Mathf.Lerp(x0, x1, H(i * 3 + s, z0)), z0 + (i + 0.2f + 0.6f * H(i, z0 + s)) * 40 / n, i); }

        // ================================================================= дома
        /// <summary>Панелька: швы плит, балконы, козырёк подъезда, антенны.</summary>
        float Panel(MeshB m, float x, float z, float w, float hh, float d, int face, float lit)
        {
            if (Slots.Has("panel_house_a")) { var k = hh < 7.6f || !Slots.Has("panel_house_b") ? ("panel_house_a", 7f, 5.4f, 6f) : hh < 10.8f || !Slots.Has("panel_house_c") ? ("panel_house_b", 8.4f, 10.3f, 6.4f) : ("panel_house_c", 5.8f, 12.75f, 5f); float sy = Mathf.Clamp((Mathf.RoundToInt(hh / 2.45f) * 2.45f + 0.5f) / k.Item3, 0.8f, 1.25f); Slots.Put(m, k.Item1, new Vector3(x, GY, z), 0, new Vector3(face * w / k.Item2, sy, d / k.Item4)); return k.Item3 * sy; }
            int fl = Mathf.Max(2, Mathf.RoundToInt(hh / 2.45f)), nx = Mathf.Max(2, (int)(w / 1.9f)), nz = Mathf.Max(2, (int)(d / 1.9f)); const float F = 2.45f; float h = fl * F + 0.5f, sd = x * 3.1f + z; var o = new Vector3(x, GY, z); var wall = Q(_r.Pick(new[] { 0xE3D8C4, 0xCFD6D8, 0xE2CBAE, 0xC9D3C6, 0xEADFCF })); var acc = Q(_r.Pick(new[] { 0x4A93C9, 0xDB7B45, 0x5DA873, 0xCF5B55, 0xD9A53C })); var fr = Q(0xF4F3EE);
            m.Mat(Tx.Concrete); Walls(m, o, w, h, d, wall); m.Mat(Tx.None); var seam = K(wall, 0.62f); for (int i = 1; i <= fl; i++) { Plate(m, o + new Vector3(0, i * F + 0.25f, -d * 0.5f), Rt * (w * 0.5f), Vu * 0.022f, 0.012f, seam); Plate(m, o + new Vector3(face * w * 0.5f, i * F + 0.25f, 0), Fw * (face * d * 0.5f), Vu * 0.022f, 0.012f, seam); } for (int i = 1; i < nx; i++) Plate(m, o + new Vector3((i - nx * 0.5f) * w / nx, h * 0.5f, -d * 0.5f), Rt * 0.02f, Vu * (h * 0.5f), 0.011f, seam); for (int i = 1; i < nz; i++) Plate(m, o + new Vector3(face * w * 0.5f, h * 0.5f, (i - nz * 0.5f) * d / nz), Fw * (face * 0.02f), Vu * (h * 0.5f), 0.011f, seam);
            m.Mat(Tx.Plaster); Plate(m, o + new Vector3(-face * w * 0.38f, h * 0.5f, -d * 0.5f), Rt * (w * 0.06f), Vu * (h * 0.5f), 0.016f, acc, K(acc, 0.8f)); int bc = _r.Int(0, nx), dc = (bc + 1) % nx;
            for (int j = 0; j < fl; j++)
            {
                float y = j * F + 1.55f; for (int i = 0; i < nx; i++) { float wx = (i - (nx - 1) * 0.5f) * w / nx; if (j == 0 && i == dc) continue; Window(m, o + new Vector3(wx, y, -d * 0.5f), Rt, i % 2 == 0 ? 0.52f : 0.40f, 0.56f, fr, SkyC, _r.Chance(lit), sd + i * 3 + j * 7); if (j > 0 && (i == bc || i == bc + 2)) Balcony(m, o + new Vector3(wx, y - 0.80f, -d * 0.5f), Rt, i % 2 == 0 ? acc : K(wall, 0.92f), sd + j + i); else if (H(sd + i, j) < 0.10f) Cond(m, o + new Vector3(wx + 0.72f, y - 0.5f, -d * 0.5f - 0.18f)); }
                for (int i = 0; i < nz; i++) { float wz = (i - (nz - 1) * 0.5f) * d / nz; Window(m, o + new Vector3(face * w * 0.5f, y, wz), Fw * face, 0.44f, 0.56f, fr, SkyC, _r.Chance(lit), sd + i * 5 + j * 11); if (j > 0 && i == 0) Balcony(m, o + new Vector3(face * w * 0.5f, y - 0.80f, wz), Fw * face, acc, sd + j * 3); }
            }
            float dx = (dc - (nx - 1) * 0.5f) * w / nx; Door(m, o + new Vector3(dx, 0.16f, -d * 0.5f), Rt, 0.95f, 1.95f, Q(0x6E4B33), Q(0xB9B4A8)); m.Mat(Tx.Concrete); m.Box(o + new Vector3(dx, 0.08f, -d * 0.5f - 0.55f), new Vector3(1.9f, 0.16f, 1.1f), 0.02f, Q(0xBDB8AC), 1); m.Box(o + new Vector3(dx, 2.42f, -d * 0.5f - 0.55f), new Vector3(1.8f, 0.12f, 1.15f), 0.02f, Q(0xCFCABD), 1);
            m.Mat(Tx.Concrete); m.Box(o + Vu * (h + 0.12f), new Vector3(w + 0.28f, 0.34f, d + 0.28f), 0.04f, K(wall, 0.88f), 1); m.Mat(Tx.None); if (H(sd, 1) < 0.6f) { m.Mat(Tx.Brick, -1, 0.7f); Bar(m, o + new Vector3(w * 0.2f, h + 0.75f, 0), new Vector3(1.3f, 1.0f, 1.2f), Q(0xB4604A)); } m.Mat(Tx.Paint); for (int i = 0; i < 2; i++) { var a = o + new Vector3((-0.32f + 0.22f * i) * w, h + 0.2f, 0.2f); m.Cyl(a, a + Vu * 1.7f, 0.03f, 0.02f, 0.005f, Q(0x555B66), 5); for (int q = 0; q < 3; q++) Bar(m, a + Vu * (1.25f + q * 0.18f), new Vector3(0.75f - q * 0.16f, 0.025f, 0.025f), Q(0x555B66)); } m.Mat(Tx.None);
            return h;
        }
        void Balcony(MeshB m, Vector3 c, Vector3 r, Color front, float seed)
        {
            var n = Vector3.Cross(Vu, r); Vector3 S(float a, float y, float b) => new Vector3(Mathf.Abs(r.x) * a + Mathf.Abs(n.x) * b, y, Mathf.Abs(r.z) * a + Mathf.Abs(n.z) * b); m.Mat(Tx.Concrete); Bar(m, c + n * 0.40f, S(1.62f, 0.12f, 0.82f), Q(0xC9C4B8)); m.Mat(Tx.Rib, -1, 0.4f); Bar(m, c + n * 0.78f + Vu * 0.42f, S(1.60f, 0.74f, 0.05f), front); for (int s = -1; s <= 1; s += 2) Bar(m, c + r * (s * 0.78f) + n * 0.40f + Vu * 0.42f, S(0.05f, 0.74f, 0.76f), K(front, 0.86f)); m.Mat(Tx.None); Bar(m, c + n * 0.79f + Vu * 0.82f, S(1.66f, 0.06f, 0.09f), Q(0xEDEBE4));
            if (Remote(c.x)) return; m = Fine(m, c.z); float k = H(seed, 21); if (k < 0.30f) for (int i = -1; i <= 1; i++) { m.Mat(Tx.Leaf); m.Lump(c + r * (i * 0.45f) + n * 0.80f + Vu * 0.95f, new Vector3(0.20f, 0.15f, 0.16f), Q(0x5C9A3E), 6, seed + i); m.Mat(Tx.None); m.Ball(c + r * (i * 0.45f) + n * 0.92f + Vu * 1.02f, 0.06f, Q(i == 0 ? 0xE8475A : 0xF4C542), 5); } else if (k < 0.55f) { m.Mat(Tx.Cloth); Bar(m, c + n * 0.83f + Vu * 0.52f + r * 0.2f, S(0.85f, 0.62f, 0.02f), Q(k < 0.42f ? 0xC8463F : 0xE7E3D8)); m.Mat(Tx.None); if (k < 0.42f) for (int i = -1; i <= 1; i++) Plate(m, c + n * 0.83f + Vu * 0.52f + r * (0.2f + i * 0.22f), r * 0.06f, Vu * 0.24f, 0.014f, Q(0xE9C46A)); }
        }
        void Cond(MeshB m, Vector3 c) { m.Mat(Tx.Paint); m.Box(c, new Vector3(0.62f, 0.42f, 0.30f), 0.03f, Q(0xE4E6E6), 1); m.Mat(Tx.None); Plate(m, c + new Vector3(-0.08f, 0, -0.15f), Rt * 0.17f, Vu * 0.17f, 0.01f, Q(0x6E757D)); }

        /// <summary>Кирпичный или оштукатуренный дом под скатной крышей.</summary>
        void Cottage(MeshB m, float x, float z, float w, float hh, float d, int face, float lit, bool brick)
        { { string id = brick && Slots.Has("cottage_brick") ? "cottage_brick" : "cottage_plaster"; bool br = id == "cottage_brick"; float n = Mathf.Max(1, Mathf.RoundToInt(hh / 2.6f)) * 2.6f + 0.35f; if (Slots.Put(m, id, new Vector3(x, GY, z), 0, new Vector3(face * w / (br ? 7f : 6.6f), Mathf.Clamp(n / 5.55f, 0.8f, 1.3f), d / (br ? 5.8f : 5.6f)))) return; }
            int fl = Mathf.Max(1, Mathf.RoundToInt(hh / 2.6f)), nx = Mathf.Max(2, (int)(w / 1.9f)), nz = Mathf.Max(2, (int)(d / 1.9f)); const float F = 2.6f; float h = fl * F + 0.35f, sd = x * 2.3f + z; var o = new Vector3(x, GY, z); var t = brick ? Tx.Brick : Tx.Plaster; var wall = brick ? Q(_r.Pick(new[] { 0xBE6E54, 0xA8604E, 0xCB8A5E })) : Q(_r.Pick(new[] { 0xF0D9A8, 0xE9B9A0, 0xBFD6D2, 0xF1E6D2, 0xD8C3E0 })); var fr = Q(0xF6F3EA); var rc = Q(_r.Pick(new[] { 0xB4553C, 0x8E4A3A, 0x5E6B73, 0x9C6A40 }));
            m.Mat(t); Walls(m, o, w, h, d, wall); m.Mat(Tx.Rock, -1, 0.5f); Walls(m, o, w + 0.12f, 0.55f, d + 0.12f, Q(0x9A948A), 0.8f); m.Mat(Tx.Plaster); for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) Bar(m, o + new Vector3(a * (w * 0.5f - 0.10f), h * 0.5f, b * (d * 0.5f - 0.10f)), new Vector3(0.30f, h, 0.30f), fr); for (int i = 1; i <= fl; i++) Bar(m, o + Vu * (i * F + 0.2f), new Vector3(w + 0.16f, 0.14f, d + 0.16f), fr);
            int dc = _r.Int(0, nx); for (int j = 0; j < fl; j++)
            {
                float y = j * F + 1.55f; for (int i = 0; i < nx; i++) { float wx = (i - (nx - 1) * 0.5f) * (w - 0.5f) / nx; if (j == 0 && i == dc) { Door(m, o + new Vector3(wx, 0.28f, -d * 0.5f), Rt, 0.92f, 1.9f, Q(_r.Pick(new[] { 0x7A4A2E, 0x3F6E5A, 0x34607E })), fr); m.Mat(Tx.Concrete); for (int q = 0; q < 2; q++) Bar(m, o + new Vector3(wx, 0.07f + q * 0.13f, -d * 0.5f - 0.60f + q * 0.22f), new Vector3(1.5f, 0.14f, 1.1f - q * 0.42f), Q(0xB8B2A6)); m.Mat(Tx.None); continue; } Window(m, o + new Vector3(wx, y, -d * 0.5f), Rt, 0.42f, 0.58f, fr, SkyC, _r.Chance(lit), sd + i * 3 + j * 7); if (!brick) Shutters(m, o + new Vector3(wx, y, -d * 0.5f), Rt, 0.42f, 0.58f, K(rc, 0.95f)); }
                for (int i = 0; i < nz; i++) { float wz = (i - (nz - 1) * 0.5f) * (d - 0.5f) / nz; Window(m, o + new Vector3(face * w * 0.5f, y, wz), Fw * face, 0.42f, 0.58f, fr, SkyC, _r.Chance(lit), sd + i * 5 + j * 11); if (!brick) Shutters(m, o + new Vector3(face * w * 0.5f, y, wz), Fw * face, 0.42f, 0.58f, K(rc, 0.95f)); }
            }
            Gable(m, o + Vu * h, w, Mathf.Min(2.4f, d * 0.42f), d, 0.42f, Tx.Roof, rc, t, wall); Chimney(m, o + new Vector3(w * 0.24f, h + 0.5f, d * 0.16f), 1.9f); m.Mat(Tx.Paint); m.Cyl(o + new Vector3(-face * (w * 0.5f - 0.05f), 0, -d * 0.5f - 0.09f), o + new Vector3(-face * (w * 0.5f - 0.05f), h, -d * 0.5f - 0.09f), 0.05f, 0.05f, 0.01f, Q(0x7E868E), 6); m.Mat(Tx.None);
        }
        static void Shutters(MeshB m, Vector3 c, Vector3 r, float hw, float hh, Color col) { m.Mat(Tx.Wood, -1, 0.6f); for (int s = -1; s <= 1; s += 2) { Plate(m, c + r * (s * (hw + 0.27f)), r * 0.16f, Vu * (hh + 0.04f), 0.05f, col, K(col, 0.84f)); if (Remote(c.x)) continue; var g = Fine(m, c.z); g.Mat(Tx.None); for (int i = 0; i < 4; i++) Plate(g, c + r * (s * (hw + 0.27f)) + Vu * (hh * (-0.66f + i * 0.44f)), r * 0.12f, Vu * 0.03f, 0.056f, K(col, 0.72f)); } m.Mat(Tx.None); }
        /// <summary>Высотка вдали: ленты окон без деталей.</summary>
        void Tower(MeshB m, float x, float z, float w, float h, float d, Color c, float lit)
        { if (Slots.Put(m, "tower_far", new Vector3(x, GY, z), 0, new Vector3(w / 12, h / 22, d / 9))) return;
            var o = new Vector3(x, GY, z); int f = x > 0 ? -1 : 1; m.Mat(Tx.Concrete, -1, 2); Wall(m, o - Fw * (d * 0.5f), Rt, w, h, c); Wall(m, o + Rt * (f * w * 0.5f), Fw * f, d, h, K(c, 0.94f)); m.Quad(o + new Vector3(-w * 0.5f, h, -d * 0.5f), o + new Vector3(-w * 0.5f, h, d * 0.5f), o + new Vector3(w * 0.5f, h, d * 0.5f), o + new Vector3(w * 0.5f, h, -d * 0.5f), K(c, 0.8f)); m.Mat(Tx.None); Color a = Color.Lerp(SkyC, Color.white, 0.25f), b = Color.Lerp(SkyC, C(0x24364A), 0.6f); int fl = (int)(h / 2.8f), n = Mathf.Max(3, (int)(w / 1.7f)), n2 = Mathf.Max(3, (int)(d / 1.7f));
            for (int j = 0; j < fl; j++) { float y = 1.6f + j * 2.8f; if (lit <= 0) { for (int i = 0; i < n; i++) Plate(m, o + new Vector3((i - (n - 1) * 0.5f) * w / n, y, -d * 0.5f), Rt * (w / n * 0.30f), Vu * 0.62f, 0.03f, a, b); for (int i = 0; i < n2; i++) Plate(m, o + new Vector3(f * w * 0.5f, y, (i - (n2 - 1) * 0.5f) * d / n2), Fw * (f * d / n2 * 0.30f), Vu * 0.62f, 0.03f, a, b); } else { for (int i = 0; i < n; i++) { bool l = H(x + i, z + j) < lit; m.Glow = l ? 0.9f : 0; var q = l ? H(i, j + x) < 0.8f ? C(0xFFDC96) : C(0x9CE8FF) : b; Plate(m, o + new Vector3((i - (n - 1) * 0.5f) * w / n, y, -d * 0.5f), Rt * (w / n * 0.30f), Vu * 0.62f, 0.03f, q, l ? K(q, 0.8f) : q); } for (int i = 0; i < n2; i++) { bool l = H(x - i, z - j) < lit; m.Glow = l ? 0.9f : 0; var q = l ? C(0xFFDC96) : b; Plate(m, o + new Vector3(f * w * 0.5f, y, (i - (n2 - 1) * 0.5f) * d / n2), Fw * (f * d / n2 * 0.30f), Vu * 0.62f, 0.03f, q, l ? K(q, 0.8f) : q); } m.Glow = 0; } }
        }

        // ================================================================= спальный район
        void Blocks(MeshB m, float z0)
        {
            for (int i = 0; i < 6; i++) { float w = _r.Range(5f, 9f), d = _r.Range(4.8f, 7f); if (Spot(z0, Mathf.Max(w, d) * 0.6f, 13, 42, out float x, out float z)) { Box(x, z, w, d); int f = x > 0 ? -1 : 1; m.Mat(Tx.Concrete); Floor(m, x - w * 0.5f - 0.8f, x + w * 0.5f + 0.8f, GY + 0.025f, z - d * 0.5f - 0.9f, z + d * 0.5f + 0.6f, Q(0xB5AEA2)); if (i % 3 == 2) Cottage(m, x, z, w, _r.Range(3f, 6f), d, f, 0, _r.Chance(0.6f)); else Panel(m, x, z, w, _r.Range(5f, 12f), d, f, 0); } }
            if (Spot(z0, 2.4f, 10, 22, out float px, out float pz)) Playground(m, new Vector3(px, GY, pz));
            if (Spot(z0, 1.5f, 9.6f, 14, out float bx, out float bz)) { Bench(m, new Vector3(bx, GY, bz), bx > 0 ? 90 : -90); Bin(m, new Vector3(bx, GY, bz + 1.2f), Q(0x3E7D5A)); }
            if (Spot(z0, 1.6f, 11, 24, out float kx, out float kz)) { Box(kx, kz, 2.6f, 2.0f); var o = new Vector3(kx, GY, kz); Booth(m, o); } // будка
            Greens(m, z0, 24, (p, k) => { if (k > 1.12f) Bush(m, p, k); else if (k > 1.06f) Lamp(m, p, 4.4f, p.x > 0 ? -1 : 1, false, Q(0x5F6872)); else Tree(m, p, k * 1.12f, k < 0.86f ? 1 : k < 0.92f ? 2 : 0, 1, Mathf.Abs(p.x) > 24); });
            Back(z0, 3, 50, 86, (x, z, i) => Tower(m, x, z, 10 + 5 * H(x), 15 + 14 * H(z), 9, Q(i % 3 == 0 ? 0xD5CBB9 : i % 3 == 1 ? 0xBFC9CF : 0xD9C0A8), 0));
        }
        void Playground(MeshB m, Vector3 o)
        { if (Slots.Put(m, "playground", o)) return;
            m.Mat(Tx.Dirt, -1, 0.7f); m.Cyl(o - Vu * 0.03f, o + Vu * 0.035f, 2.7f, 2.7f, 0.02f, Q(0xE6CB96), 20); m.Mat(Tx.Paint); for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) m.Box(o + new Vector3(a * 0.5f, 1.25f, 0.9f + b * 0.5f), new Vector3(0.10f, 2.5f, 0.10f), 0.02f, Q(0xD94F45), 1); m.Mat(Tx.Wood); m.Box(o + new Vector3(0, 1.5f, 0.9f), new Vector3(1.15f, 0.08f, 1.15f), 0.01f, Q(0xC08A52), 1); for (int i = 0; i < 5; i++) Bar(m, o + new Vector3(0, 0.25f + i * 0.26f, 1.52f), new Vector3(0.8f, 0.05f, 0.05f), Q(0xC08A52)); m.Mat(Tx.Paint); m.At(o + new Vector3(0, 0.80f, -0.62f), Quaternion.Euler(-37, 0, 0)).Box(Vector3.zero, new Vector3(0.80f, 0.05f, 2.5f), 0.02f, Q(0xE3E7EA), 1); for (int s = -1; s <= 1; s += 2) m.Box(new Vector3(s * 0.42f, 0.10f, 0), new Vector3(0.05f, 0.22f, 2.5f), 0.02f, Q(0xF2B632), 1); m.Reset(); Gable(m, o + new Vector3(0, 2.5f, 0.9f), 1.1f, 0.5f, 1.1f, 0.18f, Tx.Planks, Q(0x3F8FC9), Tx.Wood, Q(0xF2C230));
            m.Mat(Tx.Paint); for (int s = -1; s <= 1; s += 2) { m.Cyl(o + new Vector3(1.75f, 0, 0.2f + s * 0.9f), o + new Vector3(1.75f, 1.9f, 0.2f + s * 0.62f), 0.05f, 0.05f, 0.01f, Q(0x3F8FC9), 6); m.Cyl(o + new Vector3(1.75f, 1.8f, 0.2f + s * 0.22f), o + new Vector3(1.75f + 0.18f * s, 0.6f, 0.2f + s * 0.22f), 0.014f, 0.014f, 0.003f, Q(0x5F6872), 4); } m.Cyl(o + new Vector3(1.75f, 1.88f, -0.45f), o + new Vector3(1.75f, 1.88f, 0.85f), 0.05f, 0.05f, 0.01f, Q(0x3F8FC9), 6); m.Mat(Tx.Wood); m.Box(o + new Vector3(1.75f, 0.58f, 0.2f), new Vector3(0.28f, 0.05f, 0.62f), 0.01f, Q(0xD94F45), 1); m.Mat(Tx.None);
        }

        // ================================================================= деревня
        void Village(MeshB m, float z0)
        {
            for (int i = 0; i < 5; i++) if (Spot(z0, 3.6f, 12.8f, 36, out float x, out float z)) { float w = _r.Range(4.0f, 5.4f), d = _r.Range(3.6f, 4.4f); Box(x, z, w, d); Izba(m, new Vector3(x, GY, z), w, _r.Range(2.0f, 2.5f), d, x > 0 ? -1 : 1, i); }
            for (int i = 0; i < 3; i++) if (Spot(z0, 1.4f, 9.6f, 32, out float x, out float z)) { var o = new Vector3(x, GY, z); Haystack(m, o); } // стога
            if (Spot(z0, 1.3f, 10, 20, out float wx, out float wz)) // колодец
            {
                var o = new Vector3(wx, GY, wz); Well(m, o);
            }
            if (Spot(z0, 3.0f, 9.4f, 30, out float cx, out float cz, false)) { bool sun = H(cz) < 0.45f; m.Mat(Tx.Soil); Floor(m, cx - 2.7f, cx + 2.7f, GY + 0.02f, cz - 2.9f, cz + 2.9f, Q(0x8A6644)); for (int a = 0; a < 5; a++) for (int b = 0; b < 6; b++) { var p = new Vector3(cx - 2 + a, GY, cz - 2.2f + b * 0.9f); m.BobBase = GY; m.Bob = 0.03f; if (sun) Sunflower(m, p, 1 + 0.2f * H(a, b)); else Maize(m, p, 1 + 0.2f * H(a, b)); m.Bob = 0; } }
            if (Spot(z0, 1.6f, 9.6f, 26, out float lx, out float lz)) { Woodpile(m, new Vector3(lx, GY, lz)); } // поленница
            Greens(m, z0, 20, (p, k) => { if (k > 1.14f) Bush(m, p, k); else if (k > 1.04f) { Pole(m, p); } else Tree(m, p, k * 1.15f, k < 0.82f ? 1 : k < 0.92f ? 3 : k < 0.97f ? 2 : 0, 1, Mathf.Abs(p.x) > 24); });
            Back(z0, 3, 52, 88, (x, z, i) => { m.Mat(Tx.Grass, -1, 3); m.Lump(new Vector3(x, GY - 2, z), new Vector3(17, 7 + 5 * H(x), 15), Q(i % 2 == 0 ? 0x86AE4E : 0x9CB95A), 12, x, 0.05f, 0.7f); m.Mat(Tx.None); for (int q = 0; q < 4; q++) Tree(m, new Vector3(x + (q - 1.5f) * 4.5f, GY + 3.6f + 1.2f * H(q, x), z - 5 + 3 * H(q, z)), 1.7f, q % 2 == 0 ? 2 : 3, 0.95f, true); });
        }
        void Maize(MeshB m, Vector3 p, float k) { if (Slots.Put(m, "maize", p, 0, k / 1.1f, 0.03f)) return; m.Mat(Tx.None); m.Cyl(p, p + Vu * 1.8f * k, 0.045f, 0.028f, 0.01f, Q(0x7FA548), 5); for (int i = 0; i < 6; i++) { float a = i * 2.4f + p.x, y = (0.35f + i * 0.24f) * k; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), q = new Vector3(-d.z, 0, d.x) * 0.05f, b = p + Vu * y, c = b + d * 0.36f + Vu * 0.26f, t = b + d * 0.68f - Vu * 0.02f; var g = Q(i % 2 == 0 ? 0x6F9E3E : 0x86B24C); m.Quad(b - q, c - q, c + q, b + q, K(g, 0.8f), g); m.Quad(c - q, t, t, c + q, g); m.Quad(b + q, c + q, c - q, b - q, K(g, 0.8f), g); m.Quad(c + q, t, t, c - q, g); } m.Mat(Tx.Corn, -1, 0.6f); m.Ball(p + new Vector3(0.09f, 1.12f * k, -0.04f), new Vector3(0.075f, 0.21f, 0.075f), Q(0xF2C230), 8); m.Mat(Tx.None); m.Lathe(p + new Vector3(0.09f, 0.90f * k, -0.04f), new[] { new Vector2(0.03f, 0), new Vector2(0.092f, 0.14f), new Vector2(0.075f, 0.25f) }, Q(0x9CBF55), 7); m.Cyl(p + Vu * 1.75f * k, p + Vu * 2.05f * k, 0.03f, 0.008f, 0.002f, Q(0xD9B46A), 5); }
        /// <summary>Плоский лист или лепесток: ромб с двух сторон.</summary>
        static void Leaf(MeshB m, Vector3 o, Vector3 d, Vector3 up, float w, Color c) { var s = Vector3.Cross(up, d).normalized * w; var h = o + d * 0.45f; var t = o + d; m.Quad(o, h - s, t, h + s, K(c, 0.82f), K(c, 1.08f)); m.Quad(o, h + s, t, h - s, K(c, 0.7f), K(c, 0.85f)); }
        void Sunflower(MeshB m, Vector3 p, float k) { if (Slots.Put(m, "sunflower", p, 0, k / 1.1f, 0.03f)) return; m.Cyl(p, p + Vu * 1.55f * k, 0.035f, 0.028f, 0, Q(0x6F9E3E), 5); for (int i = 0; i < 4; i++) { float a = i * 1.7f; Leaf(m, p + Vu * (0.40f + i * 0.22f) * k, new Vector3(Mathf.Cos(a) * 0.40f, 0.12f, Mathf.Sin(a) * 0.40f), Vu, 0.12f, Q(0x7FAE46)); } m.At(p + new Vector3(0, 1.62f * k, -0.06f), Quaternion.Euler(-72, 0, 0)); for (int i = 0; i < 13; i++) { float a = i * 0.483f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Leaf(m, d * 0.10f + Vu * (0.004f * (i % 2)), d * (i % 2 == 0 ? 0.24f : 0.21f) + Vu * 0.03f, Vu, 0.055f, Q(i % 2 == 0 ? 0xF6C02E : 0xF2AE22)); } m.Mat(Tx.Corn, -1, 0.4f); m.Ball(Vector3.up * 0.015f, new Vector3(0.155f, 0.05f, 0.155f), Q(0x6A4326), 9); m.Mat(Tx.None); m.Reset(); }
        /// <summary>Сельский дом: сруб или доска, наличники, завалинка, палисадник.</summary>
        void Izba(MeshB m, Vector3 o, float w, float h, float d, int face, int i)
        { { bool l = H(o.x, o.z) < 0.4f && Slots.Has("izba_log") || !Slots.Has("izba_plank"); if (Slots.Put(m, l ? "izba_log" : "izba_plank", o, 0, l ? new Vector3(face * w / 5, h / 2.3f, d / 4) : new Vector3(face * w / 4.6f, h / 2.2f, d / 4))) return; }
            bool log = H(o.x, o.z) < 0.4f; var wall = log ? Q(0xB98A58) : Q(_r.Pick(new[] { 0x7FB4C9, 0xF1E3C2, 0x9CC08A, 0xE3B48C, 0xEFEAE0 })); var rc = Q(_r.Pick(new[] { 0xB4553C, 0x9A4B38, 0x6E7F86, 0x4F7D63 })); var tr = Q(log ? 0xF2EEE2 : _r.Pick(new[] { 0xFFFFFF, 0x3F78A8, 0xC24B3F })); var t = log ? Tx.Wood : Tx.Siding; float sd = o.x + o.z;
            m.Mat(Tx.Stone, -1, 0.6f); Walls(m, o, w + 0.14f, 0.42f, d + 0.14f, Q(0xA59C8C), 0.8f); m.Mat(t); var b = o + Vu * 0.4f; Walls(m, b, w, h, d, wall); if (log) for (int s = -1; s <= 1; s += 2) for (int j = 0; j < (int)(h / 0.27f); j++) { m.Mat(Tx.Wood, -1, 0.7f); m.Cyl(b + new Vector3(-w * 0.5f - 0.16f, 0.13f + j * 0.27f, -d * 0.5f), b + new Vector3(w * 0.5f + 0.16f, 0.13f + j * 0.27f, -d * 0.5f), 0.15f, 0.15f, 0, K(wall, 0.90f + 0.16f * H(j, sd)), 8); m.Cyl(b + new Vector3(face * w * 0.5f, 0.0f + j * 0.27f + 0.13f, -d * 0.5f - 0.16f), b + new Vector3(face * w * 0.5f, 0.13f + j * 0.27f, d * 0.5f + 0.16f), 0.15f, 0.15f, 0, K(wall, 0.86f + 0.16f * H(j, sd + 1)), 8); if (s > 0) break; }
            float off = log ? 0.17f : 0; Nal(m, b + new Vector3(-w * 0.29f, h * 0.54f, -d * 0.5f - off), Rt, tr, sd); Nal(m, b + new Vector3(w * 0.29f, h * 0.54f, -d * 0.5f - off), Rt, tr, sd + 5); for (int s = -1; s <= 1; s += 2) Nal(m, b + new Vector3(face * (w * 0.5f + off), h * 0.54f, s * d * 0.24f), Fw * face, tr, sd + 9 + s); Door(m, b + new Vector3(0, 0, -d * 0.5f - off), Rt, 0.80f, 1.62f, Q(0x8A5A34), tr); m.Mat(Tx.Planks); for (int q = 0; q < 2; q++) Bar(m, o + new Vector3(0, 0.10f + q * 0.18f, -d * 0.5f - 0.62f + q * 0.24f), new Vector3(1.3f, 0.18f, 0.95f - q * 0.44f), Q(0xB88A56));
            Gable(m, b + Vu * h, w, 1.65f, d, 0.42f, i % 2 == 0 ? Tx.Roof : Tx.Rib, rc, t, K(wall, 1.03f)); Chimney(m, b + new Vector3(w * 0.24f, h + 0.7f, 0.3f), 1.5f); m.Mat(Tx.None); m.At(b + new Vector3(face * (w * 0.5f + 0.02f), h + 0.62f, 0), Quaternion.Euler(0, 0, 90)).Cyl(new Vector3(0, -0.02f, 0), new Vector3(0, 0.02f, 0), 0.24f, 0.24f, 0.01f, K(SkyC, 0.7f), 12); m.Reset();
            if (Remote(o.x)) return; m = Fine(m, o.z); Picket(m, o + new Vector3(-w * 0.32f - 0.35f, 0, -d * 0.5f - 1.7f), Rt, w * 0.5f, 0.78f, Q(0xF1ECE0)); Picket(m, o + new Vector3(w * 0.32f + 0.35f, 0, -d * 0.5f - 1.7f), Rt, w * 0.5f, 0.78f, Q(0xF1ECE0)); for (int q = 0; q < 8; q++) { float x = (q - 3.5f) * w / 7; if (Mathf.Abs(x) > 0.7f) Flower(m, o + new Vector3(x, 0, -d * 0.5f - 1.1f - 0.3f * H(q, sd)), 1.5f, Q(new[] { 0xE8475A, 0xF4C542, 0xF7F2F0, 0xC977D6 }[q % 4])); }
        }
        /// <summary>Окно с резным наличником.</summary>
        void Nal(MeshB m, Vector3 c, Vector3 r, Color tr, float sd) { m.Mat(Tx.Wood, -1, 0.7f); Plate(m, c + Vu * 0.02f, r * 0.52f, Vu * 0.62f, 0.02f, tr, K(tr, 0.86f)); var n = Vector3.Cross(Vu, r); var t = c + Vu * 0.64f + n * 0.022f; m.Quad(t - r * 0.60f, t + Vu * 0.30f, t + Vu * 0.30f, t + r * 0.60f, tr); if (!Remote(c.x)) for (int i = -2; i <= 2; i++) Fine(m, c.z).Ball(c - Vu * 0.64f + r * (i * 0.20f) + n * 0.03f, new Vector3(0.07f, 0.07f, 0.07f) * 0.8f, tr, 5); Window(m, c + n * 0.01f, r, 0.32f, 0.42f, K(tr, 0.94f), SkyC, false, sd); }

        // ================================================================= стройка
        void Site(MeshB m, float z0)
        {
            for (int i = 0; i < 4; i++) if (Spot(z0, 4.4f, 14, 38, out float x, out float z)) { float w = _r.Range(5.5f, 7.5f), d = _r.Range(5f, 6.5f); Box(x, z, w, d); Frame(m, new Vector3(x, GY, z), w, d, _r.Int(1, 5), x > 0 ? -1 : 1); }
            if (Spot(z0, 1.6f, 15, 26, out float cx, out float cz)) Crane(m, new Vector3(cx, GY, cz), cx > 0 ? -1 : 1);
            for (int i = 0; i < 6; i++) if (Spot(z0, 1.5f, 9.4f, 30, out float x, out float z))
                {
                    int k = i < 5 ? i : _r.Int(0, 5); var o = new Vector3(x, GY, z); if (k == 0) { Sand(m, o); } // песок с лопатой
                    else if (k == 1) { Box(x, z, 2.8f, 1.8f); var c = Q(_r.Pick(new[] { 0xC24B3F, 0x3F78A8, 0xD9792E })); Container(m, o, c); } // контейнер
                    else if (k == 2) { Pipes(m, o); } // трубы
                    else if (k == 3) { Bricks(m, o); } // кирпич на поддоне
                    else { Box(x, z, 1.6f, 1.6f); Mixer(m, o); } // бетономешалка
                }
            for (int s = -1; s <= 1; s += 2) if (_r.Chance(0.7f)) { float a = z0 + _r.Range(1, 8); for (int i = 0; i < 9; i++) { float z = a + i * 2.4f; if (!Free(s * 10.2f, z, 1.0f)) continue; Hoarding(m, new Vector3(s * 10.2f, GY, z), i % 4 == 1); Take(s * 10.2f, z, 0.9f); Solids.Add(new Solid { X = s * 10.2f, Z = z, W = 0.2f, D = 1.2f }); } } // забор из профлиста
            Greens(m, z0, 12, (p, k) => { if (k > 1.05f) Barrel(m, p, 0.32f, 0.9f, Q(k > 1.15f ? 0x3F78A8 : 0xC24B3F), false); else Cone(m, p, 1.1f); });
            Back(z0, 2, 52, 84, (x, z, i) => { if (i == 0) Frame(m, new Vector3(x, GY, z), 11, 9, 5 + (int)(4 * H(x)), x > 0 ? -1 : 1); else Tower(m, x, z, 11, 14 + 10 * H(z), 10, Q(0xD9C6AC), 0); });
        }
        /// <summary>Недостроенный дом: плиты, колонны, кирпичная кладка, леса, арматура.</summary>
        void Frame(MeshB m, Vector3 o, float w, float d, int n, int face)
        { if (n < 6) { bool hi = n > 2 && Slots.Has("unfinished_house_high"); if (Slots.Put(m, hi ? "unfinished_house_high" : "unfinished_house_low", o, 0, new Vector3(face * w / 6.6f, hi ? n / 4f : 1, d / 5.8f))) return; }
            for (int f = 0; f <= n; f++)
            {
                float y = f * 2.4f; m.Mat(Tx.Concrete); Bar(m, o + Vu * (y + 0.1f), new Vector3(w, 0.24f, d), Q(0xC9C2B4, 1 - 0.03f * f)); if (f == n) break; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b += 2) Bar(m, o + new Vector3(a * (w * 0.5f - 0.3f), y + 1.3f, b * (d * 0.5f - 0.3f)), new Vector3(0.34f, 2.2f, 0.34f), Q(0xB9B2A4)); if (f >= n - 1 && n > 1) continue; m.Mat(Tx.Brick, -1, 0.8f); float s = f % 2 == 0 ? -1 : 1; Bar(m, o + new Vector3(s * w * 0.25f, y + 1.3f, -d * 0.5f + 0.24f), new Vector3(w * 0.46f, 2.16f, 0.2f), Q(0xC4694C)); Bar(m, o + new Vector3(face * (w * 0.5f - 0.24f), y + 0.85f, d * 0.12f), new Vector3(0.2f, 1.3f, d * 0.5f), Q(0xC4694C)); m.Mat(Tx.None); Plate(m, o + new Vector3(s * w * 0.25f, y + 1.45f, -d * 0.5f + 0.14f), Rt * 0.5f, Vu * 0.55f, 0.02f, Q(0x3A4350), Q(0x2A3038));
            }
            m.Mat(Tx.Rust); for (int k = 0; k < 9; k++) { var a = o + new Vector3((k % 3 - 1) * (w * 0.5f - 0.3f) + (k / 3 - 1) * 0.08f, n * 2.4f + 0.2f, (k % 2 == 0 ? -1 : 1) * (d * 0.5f - 0.3f)); m.Cyl(a, a + new Vector3(0.05f * (k % 3 - 1), 0.95f, 0.04f), 0.028f, 0.028f, 0.004f, Q(0xB0643C), 5); } // арматура
            m.Mat(Tx.Paint); int fl = Mathf.Min(n, 3); for (int i = 0; i <= 3; i++) for (int q = 0; q < 2; q++) m.Cyl(o + new Vector3((i / 3f - 0.5f) * w, 0, -d * 0.5f - 0.35f - q * 0.75f), o + new Vector3((i / 3f - 0.5f) * w, fl * 2.4f + 0.9f, -d * 0.5f - 0.35f - q * 0.75f), 0.035f, 0.035f, 0.005f, Q(0xE3A32C), 5); for (int f = 1; f <= fl; f++) { m.Mat(Tx.Planks); Bar(m, o + new Vector3(0, f * 2.4f - 0.1f, -d * 0.5f - 0.72f), new Vector3(w, 0.07f, 0.72f), Q(0xC99A62)); m.Mat(Tx.Paint); Bar(m, o + new Vector3(0, f * 2.4f + 0.75f, -d * 0.5f - 1.1f), new Vector3(w, 0.04f, 0.04f), Q(0xE3A32C)); } // леса
            if (n > 2) { m.Mat(Tx.Cloth, -1, 2); Plate(m, o + new Vector3(-face * w * 0.22f, n * 1.2f, -d * 0.5f - 1.12f), Rt * (w * 0.24f), Vu * (n * 0.85f), 0.02f, Q(0x5DA873), Q(0x4A8A5E)); } m.Mat(Tx.None);
        }
        void Crane(MeshB m, Vector3 o, float dir)
        { if (Slots.Put(m, "crane", o, 0, new Vector3(dir, 1, 1))) return;
            m.Mat(Tx.Paint); float h = 15; var y = Q(0xEDB52E); for (int s = -1; s <= 1; s += 2) for (int q = -1; q <= 1; q += 2) Bar(m, o + new Vector3(s * 0.45f, h * 0.5f, q * 0.45f), new Vector3(0.12f, h, 0.12f), y); for (int i = 0; i < 12; i++) { float yy = 0.6f + i * 1.2f; m.At(o + new Vector3(0, yy, -0.45f), Quaternion.Euler(0, 0, i % 2 == 0 ? 52 : -52)); Bar(m, Vector3.zero, new Vector3(1.45f, 0.07f, 0.07f), y); m.At(o + new Vector3(0.45f * dir, yy, 0), Quaternion.Euler(0, 90, i % 2 == 0 ? 52 : -52)); Bar(m, Vector3.zero, new Vector3(1.45f, 0.07f, 0.07f), y); } m.Reset();
            for (int s = -1; s <= 1; s += 2) Bar(m, o + new Vector3(dir * 3.2f, h + 0.1f, s * 0.28f), new Vector3(13f, 0.10f, 0.10f), y); Bar(m, o + new Vector3(dir * 3.2f, h + 0.75f, 0), new Vector3(13f, 0.10f, 0.10f), y); for (int i = 0; i < 15; i++) { m.At(o + new Vector3(dir * (-2.9f + i * 0.85f), h + 0.42f, 0), Quaternion.Euler(0, 0, i % 2 == 0 ? 40 : -40)); Bar(m, Vector3.zero, new Vector3(0.95f, 0.05f, 0.05f), y); } m.Reset();
            m.Box(o + new Vector3(dir * 0.75f, h - 0.55f, -0.2f), new Vector3(1.1f, 1.15f, 1.1f), 0.06f, Q(0xF4F2EC), 1); m.Mat(Tx.None); Plate(m, o + new Vector3(dir * 0.75f, h - 0.42f, -0.75f), Rt * 0.42f, Vu * 0.34f, 0.01f, Color.Lerp(SkyC, Color.white, 0.4f), K(SkyC, 0.5f)); m.Mat(Tx.Concrete); m.Box(o + new Vector3(-dir * 2.8f, h - 0.4f, 0), new Vector3(1.2f, 1.1f, 0.9f), 0.04f, Q(0x9C968A), 1); m.Box(o + Vu * 0.3f, new Vector3(2.4f, 0.6f, 2.4f), 0.05f, Q(0xB5AEA2), 1); m.Mat(Tx.Paint); m.Cyl(o + new Vector3(dir * 6.5f, h - 6, 0), o + new Vector3(dir * 6.5f, h, 0), 0.03f, 0.03f, 0.005f, Q(0x3A4350), 5); m.Cyl(o + Vu * (h + 0.4f), o + Vu * (h + 3), 0.12f, 0.05f, 0.02f, y, 6); m.Mat(Tx.Brick, -1, 0.7f); Bar(m, o + new Vector3(dir * 6.5f, h - 6.8f, 0), new Vector3(1.7f, 1.1f, 1.2f), Q(0xC4694C)); m.Mat(Tx.None); m.Glow = 1; m.Ball(o + Vu * (h + 3.05f), 0.14f, C(0xFF4A3D), 7); m.Glow = 0;
        }

        // ================================================================= парк аттракционов
        void Park(MeshB m, float z0)
        {
            Color yel = C(0xF5BF3C), red = C(0xE2504E), blu = C(0x4FA9DE), grn = C(0x62BD72), wht = C(0xFBF8F1);
            if (Spot(z0, 5.2f, 18, 30, out float wx, out float wz)) // колесо обозрения крутится
            {
                Box(wx, wz, 5, 2); var o = new Vector3(wx, GY, wz); WheelStand(m, o);
                _spin.Add(Kit.Obj("wheel", _root, Wheel(), Kit.Clay, o + Vu * 6.2f).transform);
            }
            for (int i = 0; i < 3; i++) if (Spot(z0, 3.1f, 12, 34, out float x, out float z)) // шатры
                {
                    var o = new Vector3(x, GY, z); var c = _r.Pick(new[] { red, C(0x8D6BD6), blu, C(0xEE7F3B) }); Tent(m, o, c);
                }
            for (int i = 0; i < 4; i++) if (Spot(z0, 1.1f, 9.5f, 26, out float x, out float z))
                {
                    var o = new Vector3(x, GY, z); if (i % 2 == 0) // тележка с попкорном
                    Popcorn(m, o);
                    else // чашки
                    Teacups(m, o);
                }
            if (Spot(z0, 1.5f, 9.6f, 13, out float bx, out float bz)) { Bench(m, new Vector3(bx, GY, bz), bx > 0 ? 90 : -90); Bin(m, new Vector3(bx, GY, bz + 1.2f), blu); }
            Greens(m, z0, 20, (p, k) => { if (k > 1.12f) { Lollipop(m, p, C(new[] { 0xE2504E, 0xF2849E, 0x4FA9DE }[(int)(k * 100) % 3])); } else if (k > 1.04f) Lamp(m, p, 3.6f, p.x > 0 ? -1 : 1, false, C(0x4E8A6E)); else if (k > 0.98f) Bush(m, p, k); else Tree(m, p, k * 1.15f, k < 0.90f ? 4 : 0, 1, Mathf.Abs(p.x) > 24); });
            Back(z0, 2, 52, 80, (x, z, i) => { for (int q = 0; q < 4; q++) Tree(m, new Vector3(x + (q - 1.5f) * 4.6f, GY, z + 5 * H(q, z)), 2.6f, q % 2 == 0 ? 0 : 4, 0.95f, true); if (i == 0) { m.Mat(Tx.Paint); Vector3 L = Vector3.zero; for (int q = 0; q <= 22; q++) { float u = q / 22f; var p = new Vector3(x + 6, GY + 6 + 5.5f * Mathf.Sin(u * 11 + x) * (1 - 0.3f * u), z0 + 40 * u); if (q > 0) { m.Cyl(L, p, 0.22f, 0.22f, 0.02f, q % 2 == 0 ? red : wht, 6); m.Cyl(new Vector3(p.x, GY, p.z), p, 0.10f, 0.10f, 0.02f, C(0xE8E4DC), 5); } L = p; } m.Mat(Tx.None); } }); // горки
        }

        // ================================================================= рынок
        void Market(MeshB m, float z0)
        {
            for (int i = 0; i < 9; i++) if (Spot(z0, 1.95f, 10.5f, 30, out float x, out float z, true, 7)) { Box(x, z, 3.2f, 1.8f); Stall(m, new Vector3(x, GY, z), Q(_r.Pick(new[] { 0xD84C45, 0x3F9C6A, 0x3F78B8, 0xE8842F, 0x8D5FC0 })), i); }
            for (int i = 0; i < 3; i++) { float w = _r.Range(6, 9), d = _r.Range(5, 7); if (Spot(z0, w * 0.6f, 26, 44, out float x, out float z)) { Box(x, z, w, d); Cottage(m, x, z, w, _r.Range(4, 8), d, x > 0 ? -1 : 1, 0, i == 1); } }
            if (Spot(z0, 1.6f, 10, 20, out float fx, out float fz)) { var o = new Vector3(fx, GY, fz); Fountain(m, o); } // фонтан
            Greens(m, z0, 16, (p, k) => { if (k < 0.80f) { Parcel(m, p + Vu * 0.35f, new Vector3(0.8f, 0.7f, 0.7f), k * 200, k * 90); if (k < 0.75f) Parcel(m, p + Vu * 0.95f, new Vector3(0.6f, 0.5f, 0.55f), 24, k * 40); } else if (k < 0.95f) { Crate(m, p + Vu * 0.28f, new Vector3(0.85f, 0.56f, 0.62f), k * 300, Q(0xC99A62)); Fruit(m, p + Vu * 0.56f, 0.34f, 0.24f, (int)(k * 100)); } else if (k < 1.02f) Barrel(m, p, 0.36f, 0.95f, Q(0xB07C4A), true); else if (k < 1.10f) Lamp(m, p, 3.8f, p.x > 0 ? -1 : 1, false, Q(0x3F4E4A)); else { Umbrella(m, p, k > 1.18f ? Q(0xD84C45) : Q(0xF0C04A)); } });
            Back(z0, 3, 52, 84, (x, z, i) => { if (i == 1) { var o = new Vector3(x, GY, z); ClockTower(m, o); } else Cottage(m, x, z, 11, 7 + 4 * H(x), 9, x > 0 ? -1 : 1, 0, i == 2); });
        }
        /// <summary>Горка фруктов.</summary>
        void Fruit(MeshB m, Vector3 o, float rx, float rz, int kind)
        {
            m.Lump(o + Vu * 0.01f, new Vector3(rx * 1.05f, 0.15f, rz * 1.05f), K(Q(new[] { 0xD63B36, 0xF08A24, 0xF2C230, 0x74A83E, 0x7A3E8E }[((kind % 5) + 5) % 5]), 0.8f), 6, kind, 0.16f, 0.7f); if (Remote(o.x)) return; m = Fine(m, o.z); m.Mat(Tx.None); // издали горка, вблизи — плоды
            int k = ((kind % 5) + 5) % 5; var c = Q(new[] { 0xD63B36, 0xF08A24, 0xF2C230, 0x74A83E, 0x7A3E8E }[k]); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = Mathf.Sqrt(i / 9f); float s = 0.125f; var p = o + new Vector3(Mathf.Cos(a) * r * rx, (1 - r) * 0.16f + 0.04f, Mathf.Sin(a) * r * rz); if (k == 2) m.At(p, Quaternion.Euler(0, i * 40, 24)).Ball(Vector3.zero, new Vector3(s * 1.7f, s * 0.6f, s * 0.6f), c, 6); else m.At(p).Ball(Vector3.zero, new Vector3(s, s * 0.94f, s), K(c, 0.9f + 0.2f * H(i, o.x)), 7); m.Reset(); if (k == 0) m.Cyl(p + Vu * 0.10f, p + new Vector3(0.02f, 0.17f, 0), 0.012f, 0.01f, 0.002f, Q(0x6E4A2A), 4); }
        }
        void Stall(MeshB m, Vector3 o, Color c, int i)
        { if (Slots.Put(m, i % 4 == 3 && Slots.Has("stall_parcels") ? "stall_parcels" : "stall_fruit", o)) return;
            var wood = Q(0xB98752); m.Mat(Tx.Planks); m.Box(o + Vu * 0.48f, new Vector3(3.1f, 0.92f, 1.2f), 0.02f, wood, 1); m.Mat(Tx.Wood); m.Box(o + Vu * 0.98f, new Vector3(3.35f, 0.08f, 1.45f), 0.02f, K(wood, 1.12f), 1); m.Mat(Tx.Wood, -1, 1, true); for (int s = -1; s <= 1; s += 2) for (int q = -1; q <= 1; q += 2) m.Box(o + new Vector3(s * 1.5f, q < 0 ? 1.05f : 1.38f, q * 0.72f), new Vector3(0.09f, q < 0 ? 2.1f : 2.76f, 0.09f), 0.01f, K(wood, 0.8f), 1); Awning(m, o + new Vector3(0, 2.78f, 0.85f), 3.5f, 2.05f, 0.75f, c, Q(0xF6F1E4), 10); int kd = _r.Int(0, 5);
            for (int b = -1; b <= 1; b++) { if (i % 4 == 3) { Parcel(m, o + new Vector3(b * 0.95f, 1.22f, 0.05f), new Vector3(0.7f, 0.42f, 0.5f), b * 14, i * 3 + b); continue; } m.Mat(Tx.Wood); for (int q = -1; q <= 1; q += 2) { Bar(m, o + new Vector3(b * 1.0f, 1.10f, -0.15f + q * 0.36f), new Vector3(0.88f, 0.16f, 0.03f), K(wood, 1.1f)); Bar(m, o + new Vector3(b * 1.0f + q * 0.44f, 1.10f, -0.15f), new Vector3(0.03f, 0.16f, 0.72f), K(wood, 1.05f)); } m.Mat(Tx.None); Fruit(m, o + new Vector3(b * 1.0f, 1.10f, -0.15f), 0.32f, 0.26f, kd + b + 1); m.Quad(o + new Vector3(b * 1.0f - 0.13f, 1.16f, -0.56f), o + new Vector3(b * 1.0f - 0.13f, 1.36f, -0.52f), o + new Vector3(b * 1.0f + 0.13f, 1.36f, -0.52f), o + new Vector3(b * 1.0f + 0.13f, 1.16f, -0.56f), C(0x2E4A3C)); for (int q = 0; q < 2; q++) Plate(m, o + new Vector3(b * 1.0f, 1.23f + q * 0.07f, -0.555f), Rt * (0.08f - q * 0.02f), Vu * 0.012f, 0.01f, C(0xF4F1E6)); } m.Mat(Tx.None); // ценники мелом
        }

        // ================================================================= ночной город
        void Night(MeshB m, float z0)
        {
            for (int i = 0; i < 9; i++)
            {
                float w = _r.Range(5f, 8f), d = _r.Range(4.8f, 7f); if (!Spot(z0, Mathf.Max(w, d) * 0.58f, 13, 46, out float x, out float z)) continue; Box(x, z, w, d); float h = _r.Range(6f, 11f) + (Mathf.Abs(x) > 24 ? _r.Range(4, 10) : 0); int f = x > 0 ? -1 : 1; if (Mathf.Abs(x) > 30) Tower(m, x, z, w, h + 3, d, Q(0xB9B4AE), 0.5f); else if (i % 3 == 2) Cottage(m, x, z, w, Mathf.Min(h, 7.5f), d, f, 0.6f, true); else { float top = Panel(m, x, z, w, h, d, f, 0.55f); if (Slots.Has("panel_house_a")) h = top; }
                if (Mathf.Abs(x) < 30 && _r.Chance(0.6f)) { float y = GY + Mathf.Max(2, Mathf.RoundToInt(h / 2.45f)) * 2.45f + 2.1f; var c = _r.Pick(new[] { C(0xFF7AD9), C(0x7AF0FF), C(0xFFE28A), C(0x9BFF9E) }); var l = new Label(_root, _r.Pick(Signs), new Vector3(x, y, z - d * 0.5f), 1.4f, c, C(0x1A0C3A), 0.30f, false, 1, w + 1); l.tr.localRotation = Quaternion.Euler(0, x > 0 ? 16 : -16, 0); m.Mat(Tx.Paint); for (int s = -1; s <= 1; s += 2) m.Cyl(new Vector3(x + s * w * 0.3f, y - 1.9f, z - d * 0.5f + 0.25f), new Vector3(x + s * w * 0.3f, y - 0.2f, z - d * 0.5f + 0.25f), 0.05f, 0.05f, 0.01f, Q(0x6A717C), 5); m.Mat(Tx.None); } // вывеска на стойках
                if (Mathf.Abs(x) < 24) { m.Glow = 0.8f; var o = new Vector3(x, GY + 0.03f, z - d * 0.5f - 1.4f); var c = i % 2 == 0 ? C(0xFFD98A) : C(0xFF9AD8); m.Glow = 0.55f; m.Mat(Tx.Asphalt); Floor(m, x - w * 0.28f, x + w * 0.28f, GY + 0.03f, z - d * 0.5f - 1.7f, z - d * 0.5f - 0.05f, K(c, 0.42f)); m.Mat(Tx.None); m.Glow = 0; } // свет из окон на асфальте
            }
            if (Spot(z0, 1.5f, 9.6f, 13, out float bx, out float bz)) { Bench(m, new Vector3(bx, GY, bz), bx > 0 ? 90 : -90); Bin(m, new Vector3(bx, GY, bz + 1.2f), Q(0x7E868E)); }
            Greens(m, z0, 15, (p, k) => { if (k < 0.92f) Tree(m, p, k * 1.2f, 0, 0.42f, Mathf.Abs(p.x) > 24); else if (k < 1.02f) Bush(m, p, k, 0.45f); else Lamp(m, p, 4.2f, p.x > 0 ? -1 : 1, true, Q(0x7A828E)); });
            Back(z0, 4, 54, 92, (x, z, i) => Tower(m, x, z, 9 + 6 * H(x), 18 + 22 * H(z, x), 9, Q(i % 2 == 0 ? 0xA9A6B4 : 0x8E93A8), 0.45f));
        }
        static string[] Signs => Loc.A("ШАУРМА 24|СОН?|КАРАОКЕ|АПТЕКА|НЕ СПИ|ПВЗ|ЛОМБАРД|МАМАЛЫГА", "SHAWARMA 24|SLEEP?|KARAOKE|PHARMACY|STAY UP|PARCELS|PAWN SHOP|MAMALYGA");

        // ================================================================= луна (почему-то)
        void Space(MeshB m, float z0)
        {
            var dust = Q(0xB4AFC6); m.Mat(Tx.Moon, -1, 0.7f); for (int i = 0; i < 6; i++) if (Spot(z0, 2.8f, 10, 40, out float x, out float z, false)) { float r = _r.Range(1.2f, 2.8f); Crater(m, new Vector3(x, GY, z), r); }
            for (int i = 0; i < 3; i++) if (Spot(z0, 2.8f, 13, 34, out float x, out float z)) // купола
                {
                    var o = new Vector3(x, GY, z); Dome(m, o);
                }
            if (Spot(z0, 2, 12, 24, out float rx, out float rz)) // ракета
            { var o = new Vector3(rx, GY, rz); Rocket(m, o); }
            if (Spot(z0, 1.8f, 10, 24, out float sx, out float sz)) { var o = new Vector3(sx, GY, sz); Solar(m, o); } // солнечная батарея
            float px = _r.Sign * _r.Range(34, 60), py = _r.Range(4, 14), pr = _r.Range(4, 8); var pc = _r.Pick(new[] { C(0xE8A862), C(0xD98AB0), C(0x6BB9C5) }); Planet(m, new Vector3(px, py, z0 + 24), pr, pc); // планета с кольцом
            Greens(m, z0, 14, (p, k) => { if (k > 1) { Moonrock(m, p, k); } else { Mushroom(m, p, k); } });
            Back(z0, 3, 56, 92, (x, z, i) => { m.Mat(Tx.Moon, -1, 2); m.Lump(new Vector3(x, GY - 3, z), new Vector3(15, 9 + 9 * H(x), 13), Q(0xA7A2BC), 10, x, 0.13f, 0.6f); m.Mat(Tx.None); });
        }
    }
}
