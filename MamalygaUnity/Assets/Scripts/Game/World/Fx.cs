using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Частицы одной динамической сеткой: конфетти, пыль, искры. Плюс всплывающие надписи.</summary>
    public static class Fx
    {
        struct P { public Vector3 p, v, ax; public Quaternion r; public float t, d, s, spin, g; public Color32 c; public bool round; }
        const int Max = 420; static readonly P[] Ps = new P[Max]; static int _n, _live; static Mesh _mesh; static readonly MeshB Mb = new MeshB(); static Camera _cam; static uint _r = 99991;
        static readonly Color[] Party = { Palette.Hex(0xFFC62E), Palette.Hex(0xFF5C7A), Palette.Hex(0x19B4FF), Palette.Hex(0x57E08A), Palette.Hex(0xB07CFF), Color.white };
        sealed class Pop { public Label l; public float t, d; public Vector3 p; public float s, lift, goal; }
        static readonly List<Pop> Pops = new List<Pop>(), Near = new List<Pop>(); static Transform _root; /// <summary>Сдвиг за кадр: на бегу надписи едут вместе с героем.</summary>
        public static Vector3 Drift; /// <summary>Где сейчас цифра силы: всплывающие надписи встают над ней.</summary>
        public static Vector3 Avoid = new Vector3(0, -99, 0);

        public static void Init(Transform parent, Camera cam) { _cam = cam; _root = parent; _mesh = new Mesh { name = "fx" }; _mesh.MarkDynamic(); var g = Kit.Obj("fx", parent, _mesh, Kit.Flat, Vector3.zero, false); g.GetComponent<MeshRenderer>().sortingOrder = 5; }
        public static float R(float a, float b) { _r ^= _r << 13; _r ^= _r >> 17; _r ^= _r << 5; return a + (b - a) * ((_r & 0xFFFF) / 65536f); }
        static void Add(P p) { p.r = Quaternion.Euler(R(0, 360), R(0, 360), 0); p.ax = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)).normalized; Ps[_n++ % Max] = p; }
        public static void Confetti(Vector3 at, int n, float power = 7, float spread = 1) { for (int i = 0; i < n; i++) Add(new P { p = at + new Vector3(R(-spread, spread), R(0, 0.5f), R(-0.3f, 0.3f)), v = new Vector3(R(-0.6f, 0.6f), R(0.5f, 1.1f), R(-0.3f, 0.7f)) * power, d = R(1.1f, 2.1f), s = R(0.09f, 0.17f), spin = R(200, 700), g = 9, c = Party[(int)R(0, Party.Length)] }); }
        public static void Dust(Vector3 at, int n, float power = 3, float size = 1) { Color c = Color.Lerp(Kit.Pal.Light, Color.white, 0.5f); c.a = 0.75f; for (int i = 0; i < n; i++) { float a = i * 6.283f / n + R(-0.3f, 0.3f); Add(new P { p = at + new Vector3(0, 0.12f, 0), v = new Vector3(Mathf.Cos(a) * power, R(0.4f, 1.4f), Mathf.Sin(a) * power), d = R(0.35f, 0.6f), s = R(0.18f, 0.34f) * size, g = -1, c = c, round = true }); } }
        public static void Spark(Vector3 at, int n, Color c, float power = 4, float size = 0.12f) { for (int i = 0; i < n; i++) Add(new P { p = at, v = new Vector3(R(-1, 1), R(-0.3f, 1.2f), R(-1, 1)).normalized * R(power * 0.5f, power), d = R(0.3f, 0.55f), s = size * R(0.6f, 1.2f), g = 6, c = c, round = true }); }
        public static void Shards(Vector3 at, float w, float h, Color c, int n) { for (int i = 0; i < n; i++) Add(new P { p = at + new Vector3(R(-w, w) * 0.5f, R(-h, h) * 0.5f, 0), v = new Vector3(R(-3, 3), R(1, 5), R(3, 10)), d = R(0.5f, 0.9f), s = R(0.12f, 0.34f), spin = R(200, 800), g = 14, c = c }); }

        public static void Text(Vector3 at, string t, Color c, float size = 0.9f, float dur = 0.9f, Color? outline = null)
        {
            if (Avoid.y > -50 && Mathf.Abs(at.z - Avoid.z) < 1.5f && Mathf.Abs(at.x - Avoid.x) < 2.2f && at.y < Avoid.y + 1.0f) at.y = Avoid.y + 1.0f;
            Near.Clear(); foreach (var q in Pops) if (q.l.Active && q.t < q.d * 0.9f && Mathf.Abs(q.p.z - at.z) < 2.5f && Mathf.Abs(q.p.x - at.x) < 2.6f) Near.Add(q); Near.Sort((a, b) => a.t.CompareTo(b.t)); // новая встаёт на своё место, прежние поднимаются над ней стопкой
            float top = at.y + size * 0.5f; foreach (var q in Near) { q.goal = Mathf.Max(q.goal, top + q.s * 0.5f - q.p.y); top = q.p.y + q.goal + q.s * 0.5f; }
            Pop p = null; foreach (var q in Pops) if (!q.l.Active) { p = q; break; }
            if (p == null) { if (Pops.Count > 14) return; p = new Pop { l = new Label(_root, "", Vector3.zero, 1, Color.white, Palette.Hex(0x1548A8), 0.34f) }; Pops.Add(p); }
            p.l.Active = true; p.l.Fill = c; p.l.Set(t); p.p = at; p.t = 0; p.d = dur; p.s = size; p.lift = p.goal = 0; p.l.tr.position = at;
        }
        public static void Clear() { for (int i = 0; i < Max; i++) Ps[i].d = 0; foreach (var p in Pops) p.l.Active = false; }

        public static void Tick()
        {
            float dt = Clock.Dt; var right = _cam.transform.right; var up = _cam.transform.up; var fwd = _cam.transform.forward; var eye = _cam.transform.position; float th = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tw = th * Screen.width / Mathf.Max(1, Screen.height); Mb.V.Clear(); Mb.N.Clear(); Mb.C.Clear(); Mb.U.Clear(); Mb.T.Clear(); int live = 0;
            for (int i = 0; i < Max; i++)
            {
                ref var p = ref Ps[i]; if (p.d <= 0) continue; p.t += dt; if (p.t >= p.d) { p.d = 0; continue; } live++;
                p.v.y -= p.g * dt; p.v *= 1 - (p.round ? 3.5f : 1.6f) * dt; p.p += p.v * dt; float k = p.t / p.d, s = p.round ? p.s * (0.6f + 0.6f * k) : p.s * Mathf.Min(1, (1 - k) * 4); var c = p.c; if (p.round) c.a = (byte)(c.a * (1 - k));
                if (Vector3.Dot(p.p - eye, fwd) < 2.6f) continue; Vector3 a = right * s, b = up * s; if (!p.round) { var q = Quaternion.AngleAxis(p.spin * p.t, p.ax) * p.r; a = q * new Vector3(s, 0, 0); b = q * new Vector3(0, s * 0.62f, 0); }
                int o = Mb.V.Count; Mb.V.Add(p.p - a - b); Mb.V.Add(p.p - a + b); Mb.V.Add(p.p + a + b); Mb.V.Add(p.p + a - b); float u = p.round ? 1 : 0; Mb.U.Add(new Vector2(-u, -u)); Mb.U.Add(new Vector2(-u, u)); Mb.U.Add(new Vector2(u, u)); Mb.U.Add(new Vector2(u, -u));
                for (int j = 0; j < 4; j++) { Mb.N.Add(Vector3.up); Mb.C.Add(c); } Mb.T.Add(o); Mb.T.Add(o + 1); Mb.T.Add(o + 2); Mb.T.Add(o); Mb.T.Add(o + 2); Mb.T.Add(o + 3);
            }
            if (live > 0 || _live > 0) { Mb.Fill(_mesh); _mesh.bounds = new Bounds(_cam.transform.position, new Vector3(400, 400, 400)); } _live = live;
            foreach (var p in Pops) if (p.l.Active)
                {
                    p.t += Clock.Udt; float k = p.t / p.d; if (k >= 1) { p.l.Active = false; continue; } p.p += Drift; p.lift = Mathf.MoveTowards(p.lift, p.goal, Clock.Udt * 14); var at = p.p + Vector3.up * p.lift; float d = Mathf.Max(1, Vector3.Dot(at - eye, fwd)), sc = p.s * Mathf.Clamp(d / 11, 0.45f, 2.2f), hw = d * tw * 0.92f, hh = d * th; // по ширине экрана — и по размеру, и по месту, вместе с «подпрыгиванием» размера
                    sc = Mathf.Min(sc * Ease.Back(Mathf.Min(1, k * 5)), 2 * hw / Mathf.Max(0.1f, p.l.Width)); at += up * (Ease.Out(k) * 0.1f * d); float x = Vector3.Dot(at - eye, right), y = Vector3.Dot(at - eye, up); if (p.lift > 0.3f && y > hh * 0.74f) { p.l.Active = false; continue; } /* выше некуда: уступает место новой */ float lx = hw - p.l.Width * sc * 0.5f; at += right * (Mathf.Clamp(x, -lx, lx) - x) + up * (Mathf.Min(y, hh * 0.74f) - y);
                    p.l.tr.position = at; p.l.tr.rotation = _cam.transform.rotation; p.l.tr.localScale = new Vector3(sc, sc, sc); p.l.Alpha = Mathf.Min(1, (1 - k) * 3.5f);
                } Drift = Vector3.zero;
        }
    }
}
