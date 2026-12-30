using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Напиток в стакане: поверхность остаётся горизонтальной, как бы стакан ни наклоняли, сверху — пена.</summary>
    public sealed class Drink
    {
        readonly Mesh _m; readonly float _r0, _r1, _h; readonly Color _c, _f; public readonly Transform tr; float _l = -1, _t = -1; const int N = 20;
        public Drink(Transform parent, float r0, float r1, float h, Color c, Color foam) { _r0 = r0; _r1 = r1; _h = h; _c = c; _f = foam; _m = new Mesh { name = "drink" }; tr = Kit.Obj("drink", parent, _m, Kit.Clay).transform; Set(1, 0); }
        /// <summary>level — сколько осталось (0..1), tilt — наклон стакана к лицу в градусах.</summary>
        public void Set(float level, float tilt)
        {
            if (Mathf.Abs(level - _l) < 0.002f && Mathf.Abs(tilt - _t) < 0.4f) return; _l = level; _t = tilt; if (tr.gameObject.activeSelf != level > 0.015f) tr.gameObject.SetActive(level > 0.015f); if (level <= 0.015f) return;
            float bot = 0.05f * _h, h = bot + level * (_h * 0.93f - bot), k = Mathf.Tan(Mathf.Clamp(tilt, 0, 78) * Mathf.Deg2Rad), foam = _h * Mathf.Lerp(0.05f, 0.14f, level); var m = new MeshB(); m.Mat(Tx.None); int b = 0; float R(float y) => Mathf.Lerp(_r0, _r1, y / _h);
            // стенки: дно → край жидкости → край пены
            for (int j = 0; j < 4; j++) for (int i = 0; i <= N; i++)
                { float a = i * 2 * Mathf.PI / N, cx = Mathf.Cos(a), cz = Mathf.Sin(a), y = Mathf.Clamp(h - k * cz * R(h), bot, _h * 0.985f), yf = Mathf.Min(y + foam, _h * (level > 0.9f ? 1.10f : 1.0f)); float q = j == 0 ? bot : j < 3 ? y : yf, r = R(Mathf.Min(q, _h)) * (j == 3 && yf > _h ? 0.94f : 1); m.Glow = j < 2 ? 0.22f : 0.05f; m.Raw(new Vector3(cx * r, q, cz * r), new Vector3(cx, 0.1f, cz).normalized, j < 2 ? Color.Lerp(_c, Color.black, j == 0 ? 0.18f : 0) : _f); }
            for (int j = 0; j < 3; j += 2) for (int i = 0; i < N; i++) { int p = b + j * (N + 1) + i; m.T.AddRange(new[] { p, p + N + 1, p + N + 2, p, p + N + 2, p + 1 }); }
            float mid = 0; for (int i = 0; i < N; i++) mid += m.V[3 * (N + 1) + i].y / N; int c = m.Raw(new Vector3(0, mid + foam * 0.35f, 0), Vector3.up, _f); for (int i = 0; i < N; i++) { int p = 3 * (N + 1) + i; m.T.AddRange(new[] { p, c, p + 1 }); } m.Fill(_m);
        }
    }

    /// <summary>Пивная кружка: толстое стекло с гранями, ручка, пиво. Держат за ручку, пьют из края — край стоит у губ, а кружка вокруг него наклоняется.</summary>
    public sealed class Cup
    {
        public const float R = 0.105f, H = 0.30f; public readonly GameObject go; public Transform tr => go.transform; readonly Drink _beer; public float Level = 1; float _tilt;
        static Mesh _glass, _body;
        public Cup(Transform parent, Vector3 at)
        {
            go = new GameObject("cup"); go.transform.SetParent(parent, false); go.transform.localPosition = at;
            if (!_glass)
            {
                var g = new MeshB(); var c = Color.white; c.a = 0.20f; g.Lathe(Vector3.zero, new[] { new Vector2(R + 0.012f, 0.0f), new Vector2(R + 0.014f, H * 0.9f), new Vector2(R + 0.010f, H) }, c, 20); c.a = 0.42f; for (int i = 0; i < 10; i++) { float a = i * 36 * Mathf.Deg2Rad, b = a + 0.16f; Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 0.016f), q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * (R + 0.016f); g.Quad(q + Vector3.up * 0.035f, q + Vector3.up * (H - 0.07f), p + Vector3.up * (H - 0.07f), p + Vector3.up * 0.035f, c); } _glass = g.ToMesh("glass");
                var m = new MeshB(); var e = Palette.Hex(0xCFE6EE); m.Cyl(new Vector3(0, -0.012f, 0), new Vector3(0, 0.018f, 0), R + 0.014f, R + 0.012f, 0.008f, e, 20); m.Torus(new Vector3(0, H, 0), R + 0.007f, 0.007f, e, 22, 6); // ручка — толстая дуга
                Vector3 P(int i) { float a = Mathf.Lerp(-82, 82, i / 8f) * Mathf.Deg2Rad; return new Vector3(R + 0.004f + 0.085f * Mathf.Cos(a), H * 0.5f + 0.098f * Mathf.Sin(a), 0); } for (int i = 0; i < 8; i++) { m.Cyl(P(i), P(i + 1), 0.019f, 0.019f, 0.002f, e, 8); m.Ball(P(i), 0.019f, e, 8); } _body = m.ToMesh("mug");
            }
            _beer = new Drink(tr, R - 0.004f, R - 0.002f, H, Palette.Hex(0xF2A31B), Palette.Hex(0xFFF6E0)); Kit.Obj("mug", tr, _body, Kit.Clay); Kit.Obj("glass", tr, _glass, Kit.Flat, Vector3.zero, false);
        }
        /// <summary>Угол, при котором напиток как раз доходит до края.</summary>
        public static float Pour(float level, float r, float h) => Mathf.Clamp(Mathf.Atan2(h * (1.02f - level * 0.93f), r) * Mathf.Rad2Deg, 14, 76);
        public static Vector3 Mouth(Body b) => b.HeadT.TransformPoint(new Vector3(0, 0.142f, 0.262f));
        public void Free(Vector3 at) { tr.position = at; tr.rotation = Quaternion.identity; _tilt = 0; _beer.Set(Level, 0); }
        /// <summary>В правой руке: at — где дно кружки, tilt — наклон к лицу.</summary>
        public void Hold(Body b, Vector3 at, float tilt = 0)
        {
            var q = b.tr.rotation * Quaternion.Euler(-tilt, 0, 0); tr.SetPositionAndRotation(at, q); _tilt = tilt; _beer.Set(Level, tilt); float s = b.Scale; Vector3 fw = q * Vector3.forward, rt = b.tr.right, grip = at + q * new Vector3(R + 0.062f, H * 0.5f, 0); b.ReachTo(1, grip - fw * (0.075f * s) + rt * (0.022f * s), -b.tr.up + rt * 0.75f, (fw - rt * 0.25f).normalized, -rt);
        }
        /// <summary>Глоток: k — насколько кружка поднесена (0 — у груди, 1 — у губ), rest — где она отдыхает.</summary>
        public void Sip(Body b, Vector3 rest, float k, float tilt) { var q = b.tr.rotation * Quaternion.Euler(-tilt, 0, 0); var at = Mouth(b) - q * new Vector3(0, H, -R - 0.004f); Hold(b, Vector3.Lerp(rest, at, k) + b.tr.forward * (0.10f * Mathf.Sin(k * Mathf.PI)), tilt * k); }
    }
}
