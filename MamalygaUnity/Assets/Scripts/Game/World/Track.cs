using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Дорога-насыпь с шевронами и город внизу по обе стороны. Всё собрано в крупные сетки: 1 материал, мало вызовов отрисовки.</summary>
    public sealed class Track
    {
        public const float W = 3.7f, GY = -5f; readonly Transform _root; readonly LevelPlan _p; readonly Rng _r; public readonly LevelItem Exit;
        const float Band = 4.4f, Apex = 2.4f;

        public Track(Transform root, LevelPlan plan)
        {
            _root = root; _p = plan; _r = new Rng(plan.Seed * 7 + plan.Number); foreach (var i in plan.Items) if (i.Kind == ItemKind.Exit) Exit = i;
            Road(); for (float z = -30; z < plan.Length + 90; z += 40) Town(z);
        }
        static Color T(float t) => Kit.Tone(t);

        void Road()
        {
            float z = -22; var gaps = new List<LevelItem>(); foreach (var i in _p.Items) if (i.Kind == ItemKind.Hang) gaps.Add(i); gaps.Add(new LevelItem { Z = _p.Length + 5.5f, Len = 0 });
            foreach (var g in gaps) { for (float a = z; a < g.Z; a += 52.8f) Piece(a, Mathf.Min(a + 52.8f, g.Z), a == z, a + 52.8f >= g.Z); z = g.Z + g.Len; }
        }
        void Piece(float z0, float z1, bool capA, bool capB)
        {
            var m = new MeshB(); float cz = (z0 + z1) * 0.5f;
            for (int i = Mathf.FloorToInt(z0 / Band) - 1; i * Band < z1 + Apex; i++) // шеврон «^» смотрит вперёд
            {
                float a = i * Band, b = a + Band; var c = T((i & 1) == 0 ? 0.86f : 0.755f);
                for (int s = -1; s <= 1; s += 2) Half(m, s, a, b, z0, z1, c);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 A = new Vector3(s * W, 0, z0), Bb = new Vector3(s * W, 0, z1), dn = new Vector3(0, GY, 0); if (s > 0) m.Quad(A + dn, A, Bb, Bb + dn, T(0.60f)); else m.Quad(Bb + dn, Bb, A, A + dn, T(0.60f));
                float e0 = z0, e1 = z1; bool cut = Exit != null && Exit.Side == s && Exit.Z < z1 && Exit.Z + Exit.Len > z0; if (cut) { Curb(m, s, e0, Exit.Z); Curb(m, s, Exit.Z + Exit.Len, e1); } else Curb(m, s, e0, e1);
            }
            if (capB) { m.Quad(new Vector3(W, GY, z1), new Vector3(W, 0, z1), new Vector3(-W, 0, z1), new Vector3(-W, GY, z1), T(0.5f)); m.Box(new Vector3(0, -0.12f, z1 - 0.1f), new Vector3(W * 2 + 0.2f, 0.26f, 0.3f), 0.08f, T(0.98f)); }
            if (capA) { m.Quad(new Vector3(-W, GY, z0), new Vector3(-W, 0, z0), new Vector3(W, 0, z0), new Vector3(W, GY, z0), T(0.62f)); m.Box(new Vector3(0, -0.12f, z0 + 0.1f), new Vector3(W * 2 + 0.2f, 0.26f, 0.3f), 0.08f, T(0.98f)); }
            Kit.Obj("road", _root, m.ToMesh("road"), Kit.Clay);
        }
        /// <summary>Половина полосы-шеврона, обрезанная концами плиты.</summary>
        static void Half(MeshB m, int s, float a, float b, float z0, float z1, Color c)
        {
            const int N = 4; for (int k = 0; k < N; k++) { float u0 = k / (float)N, u1 = (k + 1) / (float)N; float f0 = Apex * (1 - u0), f1 = Apex * (1 - u1); float x0 = s * W * u0, x1 = s * W * u1; float a0 = Mathf.Clamp(a + f0, z0, z1), b0 = Mathf.Clamp(b + f0, z0, z1), a1 = Mathf.Clamp(a + f1, z0, z1), b1 = Mathf.Clamp(b + f1, z0, z1); if (b0 - a0 < 0.001f && b1 - a1 < 0.001f) continue;
                var p0 = new Vector3(x0, 0, a0); var p1 = new Vector3(x0, 0, b0); var p2 = new Vector3(x1, 0, b1); var p3 = new Vector3(x1, 0, a1); int i = m.V.Count; foreach (var p in new[] { p0, p1, p2, p3 }) { m.V.Add(p); m.N.Add(Vector3.up); m.C.Add(c); m.U.Add(Vector2.zero); }
                if (s > 0) { m.T.Add(i); m.T.Add(i + 1); m.T.Add(i + 2); m.T.Add(i); m.T.Add(i + 2); m.T.Add(i + 3); } else { m.T.Add(i); m.T.Add(i + 2); m.T.Add(i + 1); m.T.Add(i); m.T.Add(i + 3); m.T.Add(i + 2); } }
        }
        static void Curb(MeshB m, int s, float a, float b) { if (b - a > 0.6f) m.Box(new Vector3(s * (W - 0.02f), 0.06f, (a + b) * 0.5f), new Vector3(0.34f, 0.42f, b - a), 0.1f, T(0.99f)); }

        bool Blocked(float x, float z, float r)
        {
            if (Mathf.Abs(x) < W + 2.5f + r) return true; if (Exit != null && x * Exit.Side > 0 && Mathf.Abs(x) < 21 + r && z > Exit.Z - 6 - r && z < Exit.Z + 62 + r) return true; return z > _p.Length - 4 - r && Mathf.Abs(x) < 9 + r;
        }
        void Town(float z0)
        {
            var m = new MeshB(); m.Quad(new Vector3(-90, GY, z0), new Vector3(-90, GY, z0 + 40), new Vector3(90, GY, z0 + 40), new Vector3(90, GY, z0), T(0.70f));
            for (int s = -1; s <= 1; s += 2) // дорожка вдоль насыпи
                m.Quad(new Vector3(s > 0 ? 6 : -9, GY + 0.02f, z0), new Vector3(s > 0 ? 6 : -9, GY + 0.02f, z0 + 40), new Vector3(s > 0 ? 9 : -6, GY + 0.02f, z0 + 40), new Vector3(s > 0 ? 9 : -6, GY + 0.02f, z0), T(0.80f));
            var spots = new List<Vector3>();
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++)
                {
                    float w = _r.Range(4.5f, 7.5f), d = _r.Range(4.5f, 7f), h = _r.Range(3.6f, 8.5f), x = s * _r.Range(12.5f, 40f), z = z0 + _r.Range(3, 37); float rad = Mathf.Max(w, d) * 0.6f; if (Blocked(x, z, rad)) continue; bool bad = false; foreach (var q in spots) if ((new Vector2(q.x - x, q.z - z)).magnitude < q.y + rad + 0.6f) bad = true; if (bad) continue; spots.Add(new Vector3(x, rad, z)); House(m, x, z, w, h, d, -s);
                }
            for (int i = 0; i < 26; i++) { float x = _r.Sign * _r.Range(6, 34), z = z0 + _r.Range(0, 40), k = _r.Range(0.7f, 1.25f); if (Blocked(x, z, 0.8f)) continue; bool bad = false; foreach (var q in spots) if ((new Vector2(q.x - x, q.z - z)).magnitude < q.y + 1) bad = true; if (!bad) { if (i % 5 == 4) Bush(m, x, z, k); else Tree(m, new Vector3(x, GY, z), k); } }
            Kit.Obj("town", _root, m.ToMesh("town"), Kit.Clay);
        }
        public static void Tree(MeshB m, Vector3 p, float k, float tone = 0.93f)
        {
            m.BobBase = p.y; m.Bob = 0.10f; m.Cyl(p, p + Vector3.up * 1.5f * k, 0.13f * k, 0.09f * k, 0.03f, T(0.80f), 8); m.Ball(p + Vector3.up * 2.35f * k, 1.02f * k, T(tone), 14); m.Bob = 0;
        }
        static void Bush(MeshB m, float x, float z, float k) { m.BobBase = GY; m.Bob = 0.10f; m.Ball(new Vector3(x, GY + 0.3f * k, z), new Vector3(0.9f, 0.62f, 0.8f) * k, T(0.88f), 10); m.Bob = 0; }
        void House(MeshB m, float x, float z, float w, float h, float d, int face)
        {
            m.BobBase = GY; m.Bob = 0.035f; float tone = _r.Range(0.84f, 0.97f); m.Box(new Vector3(x, GY + h * 0.5f, z), new Vector3(w, h, d), 0.10f, T(tone), 1); m.Box(new Vector3(x, GY + h + 0.10f, z), new Vector3(w + 0.35f, 0.32f, d + 0.35f), 0.08f, T(tone + 0.03f), 1);
            if (_r.Chance(0.5f)) m.Box(new Vector3(x + w * 0.2f, GY + h + 0.6f, z), new Vector3(1.1f, 0.9f, 1.1f), 0.06f, T(tone - 0.05f), 1); int nx = Mathf.Max(1, (int)(w / 1.9f)), nz = Mathf.Max(1, (int)(d / 1.9f)), ny = Mathf.Max(1, (int)(h / 2.0f)); var c = T(0.50f);
            for (int j = 0; j < ny; j++)
            {
                float y = GY + 1.25f + j * 1.95f; if (y + 0.6f > GY + h) break; for (int i = 0; i < nx; i++) { float wx = x + (i - (nx - 1) * 0.5f) * 1.8f; Win(m, new Vector3(wx, y, z - d * 0.5f - 0.012f), new Vector3(0.42f, 0, 0), c); }
                for (int i = 0; i < nz; i++) { float wz = z + (i - (nz - 1) * 0.5f) * 1.8f; Win(m, new Vector3(x + face * (w * 0.5f + 0.012f), y, wz), new Vector3(0, 0, -face * 0.42f), c); }
            }
            m.Bob = 0;
        }
        static void Win(MeshB m, Vector3 c, Vector3 r, Color col) { var u = new Vector3(0, 0.55f, 0); m.Quad(c - r - u, c - r + u, c + r + u, c + r - u, T(0.42f), T(0.56f)); }
    }
}
