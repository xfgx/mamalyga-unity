using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public enum Mood { Ok, Happy, Shock, Angry, Sad, Dizzy, Focus, Sleepy }

    /// <summary>Лицо и одежда героя: глаза с морганием и бегающим взглядом, брови, рот по настроению, чуб, часы, носки, кроссовки, футболка и шорты.
    /// Координаты лица — от кости головы: центр шара (0, 0.285, 0), радиус 0.285.</summary>
    public sealed class Face
    {
        readonly Body _b; readonly Transform _eyes, _pup, _browL, _browR; readonly MeshFilter _mouth; readonly GameObject _hair; readonly GameObject[] _shoe = new GameObject[2], _sock = new GameObject[2]; float _blink = 2, _blinkT = 1, _sac, _moodT; Vector2 _look, _lookTo; Mood _mood, _shown = (Mood)(-1); public Mood Base = Mood.Ok; /// <summary>Куда смотреть (−1..1); если задано, глаза не бегают.</summary>
        public Vector2? Gaze;
        static readonly Color Ink = Palette.Hex(0x14203F), White = Palette.Hex(0xFFFFFF); static Mesh _mEyes, _mPup, _mBrow; static readonly Mesh[] Mouths = new Mesh[8];
        static Vector3 On(float x, float y, float r = 0.285f) => new Vector3(x, y, Mathf.Sqrt(Mathf.Max(0.001f, r * r - x * x - (y - 0.285f) * (y - 0.285f))));

        public Face(Body b)
        {
            _b = b; var h = b.HeadT; if (!_mEyes)
            {
                var m = new MeshB(); for (int s = -1; s <= 1; s += 2) m.Ball(new Vector3(s * 0.098f, 0, 0), new Vector3(0.066f, 0.082f, 0.034f), White, 14); m.Glow = 0; _mEyes = m.ToMesh("eyes"); m = new MeshB(); for (int s = -1; s <= 1; s += 2) { m.Ball(new Vector3(s * 0.094f, 0, 0.026f), new Vector3(0.034f, 0.042f, 0.014f), Ink, 12); m.Glow = 1; m.Ball(new Vector3(s * 0.094f + 0.012f, 0.016f, 0.038f), new Vector3(0.010f, 0.012f, 0.005f), White, 6); m.Glow = 0; } _mPup = m.ToMesh("pupils");
                m = new MeshB(); m.Box(Vector3.zero, new Vector3(0.105f, 0.026f, 0.030f), 0.012f, Ink); _mBrow = m.ToMesh("brow"); for (int i = 0; i < 8; i++) Mouths[i] = Mouth((Mood)i);
            }
            _eyes = Kit.Obj("eyes", h, _mEyes, Kit.Clay, new Vector3(0, 0.345f, 0.252f), false).transform; _pup = Kit.Obj("pupils", _eyes, _mPup, Kit.Clay, Vector3.zero, false).transform; _browL = Kit.Obj("brow", h, _mBrow, Kit.Clay, On(-0.10f, 0.462f), false).transform; _browR = Kit.Obj("brow", h, _mBrow, Kit.Clay, On(0.10f, 0.462f), false).transform;
            var mo = Kit.Obj("mouth", h, Mouths[0], Kit.Clay, new Vector3(0, 0.155f, 0.252f), false); mo.transform.localRotation = Quaternion.Euler(22, 0, 0); _mouth = mo.GetComponent<MeshFilter>();
            var hr = new MeshB(); for (int i = 0; i < 5; i++) { float a = (i - 2) * 24; hr.At(new Vector3((i - 2) * 0.030f, 0.545f, 0.03f - 0.012f * Mathf.Abs(i - 2)), Quaternion.Euler(-30 + 10 * (i % 2), 0, -a)); hr.Lathe(Vector3.zero, new[] { new Vector2(0.036f, -0.02f), new Vector2(0.034f, 0.04f), new Vector2(0.018f, 0.11f + 0.02f * (i % 2)), new Vector2(0, 0.145f + 0.025f * (i % 2)) }, Color.white, 8); } _hair = Kit.Obj("hair", h, hr.ToMesh("hair"), Kit.NewClay(Color.white), Vector3.zero);
            for (int s = 0; s < 2; s++) { float k = s == 0 ? -1 : 1; _shoe[s] = Kit.Obj("shoe", b.Bones[B.Foot + s * B.Side], Shoe(), Kit.NewClay(Color.white), Vector3.zero); _sock[s] = Kit.Obj("sock", b.Bones[B.Shin + s * B.Side], Sock(), Kit.Clay, new Vector3(k * 0.006f, -0.245f, -0.006f)); }
            var w = new MeshB(); var d = new Vector3(-1, -1, 0).normalized; var c = d * 0.155f; w.Cyl(c - d * 0.022f, c + d * 0.022f, 0.052f, 0.050f, 0.012f, Palette.Hex(0x22315F), 14); w.At(c + new Vector3(0, 0, -0.052f), Quaternion.Euler(0, 0, 45)); w.Box(Vector3.zero, new Vector3(0.052f, 0.052f, 0.018f), 0.008f, Palette.Hex(0xFFC62E)); w.Glow = 1; w.Box(new Vector3(0, 0, -0.010f), new Vector3(0.036f, 0.036f, 0.003f), 0, Palette.Hex(0x57E08A)); _watch = Kit.Obj("watch", b.Bones[B.Fore], w.ToMesh("watch"), Kit.Clay, Vector3.zero, false);
        }
        static Mesh _shoeM, _sockM;
        /// <summary>Кроссовок: верх красится материалом, белая подошва, носок, шнурки и полоски — нет.</summary>
        static Mesh Shoe()
        {
            if (_shoeM) return _shoeM; var m = new MeshB(); m.Box(new Vector3(0, -0.028f, 0.040f), new Vector3(0.156f, 0.112f, 0.262f), 0.052f, Color.white, 4); m.Box(new Vector3(0, 0.018f, -0.012f), new Vector3(0.142f, 0.085f, 0.140f), 0.040f, Color.white, 3); m.Fix = true; var sole = Palette.Hex(0xFFFFFF); m.Box(new Vector3(0, -0.076f, 0.046f), new Vector3(0.172f, 0.034f, 0.292f), 0.016f, sole, 3); m.Ball(new Vector3(0, -0.032f, 0.138f), new Vector3(0.084f, 0.060f, 0.064f), Palette.Hex(0xDCE9FA), 14); /* мысок закрывает пальцы целиком */
            m.Box(new Vector3(0, -0.090f, 0.046f), new Vector3(0.150f, 0.012f, 0.270f), 0.005f, Palette.Hex(0xFF9A2E)); for (int i = 0; i < 4; i++) m.Box(new Vector3(0, -0.097f, -0.050f + i * 0.062f), new Vector3(0.118f, 0.006f, 0.022f), 0.002f, Palette.Hex(0xFFD23C)); for (int i = 0; i < 3; i++) m.At(new Vector3(0, 0.030f - i * 0.002f, 0.050f + i * 0.028f), Quaternion.Euler(12, i % 2 == 0 ? 14 : -14, 0)).Box(Vector3.zero, new Vector3(0.082f, 0.013f, 0.013f), 0.006f, Palette.Hex(0xFFE14A)); m.Reset(); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 2; i++) m.At(new Vector3(s * 0.0775f, -0.028f, 0.012f + i * 0.034f), Quaternion.Euler(24, 0, 0)).Box(Vector3.zero, new Vector3(0.006f, 0.066f, 0.015f), 0.002f, Palette.Hex(0x22315F)); return _shoeM = m.ToMesh("shoe");
        }
        static Mesh Sock() { if (_sockM) return _sockM; var m = new MeshB(); var r = Palette.Hex(0xE93B4E); m.Lathe(Vector3.zero, new[] { new Vector2(0.062f, -0.03f), new Vector2(0.063f, 0.07f), new Vector2(0.063f, 0.07f), new Vector2(0.066f, 0.075f), new Vector2(0.066f, 0.098f), new Vector2(0.056f, 0.102f) }, Color.white, 14); m.Lathe(Vector3.zero, new[] { new Vector2(0.0645f, 0.030f), new Vector2(0.0645f, 0.043f) }, r, 14); m.Lathe(Vector3.zero, new[] { new Vector2(0.0645f, 0.052f), new Vector2(0.0645f, 0.065f) }, r, 14); return _sockM = m.ToMesh("sock"); }

        /// <summary>Линия рта: цельная, к уголкам мягко сужается. at — точка при u от −1 до 1.</summary>
        static void Line(MeshB m, Func<float, Vector3> at, float r, Color c, int n = 16)
        {
            const int S = 8; int v0 = m.V.Count; for (int i = 0; i <= n; i++)
            {
                float u = i * 2f / n - 1, e = Mathf.Abs(u), k = r * Mathf.Sqrt(Mathf.Max(0.0001f, 1 - Mathf.Pow(e, 5))) * (1 - 0.35f * e * e); var p = at(u); var d = (at(u + 0.02f) - at(u - 0.02f)).normalized; var up = Vector3.Cross(Vector3.forward, d).normalized; var f = Vector3.Cross(d, up);
                for (int s = 0; s < S; s++) { float a = s * Mathf.PI * 2 / S; var q = up * Mathf.Cos(a) + f * Mathf.Sin(a); m.V.Add(p + q * k); m.N.Add(q); m.C.Add(c); m.U.Add(Vector4.zero); }
            }
            for (int i = 0; i < n; i++) for (int s = 0; s < S; s++) { int a = v0 + i * S + s, b = v0 + i * S + (s + 1) % S; m.T.Add(a); m.T.Add(b); m.T.Add(a + S); m.T.Add(b); m.T.Add(b + S); m.T.Add(a + S); }
        }
        static Mesh Mouth(Mood k)
        {
            var m = new MeshB(); var ink = Ink; var red = Palette.Hex(0xE8556A); void Arc(float w, float bend, float r) => Line(m, u => new Vector3(u * w, bend * (u * u - 0.5f), -0.9f * u * u * w * w), r, ink);
            void Open(float w, float h) { m.Ball(new Vector3(0, 0, -0.004f), new Vector3(w, h, 0.020f), Palette.Hex(0x5A1230), 14); m.Ball(new Vector3(0, -h * 0.42f, 0.008f), new Vector3(w * 0.62f, h * 0.42f, 0.014f), red, 10); m.Box(new Vector3(0, h * 0.62f, 0.008f), new Vector3(w * 1.15f, h * 0.36f, 0.016f), 0.007f, Color.white); }
            switch (k) { case Mood.Ok: Arc(0.058f, 0.030f, 0.0105f); break; case Mood.Happy: Open(0.082f, 0.058f); break; case Mood.Shock: m.Ball(Vector3.zero, new Vector3(0.042f, 0.056f, 0.020f), Palette.Hex(0x5A1230), 14); break; case Mood.Angry: Arc(0.060f, -0.026f, 0.0125f); break; case Mood.Sad: Arc(0.050f, -0.040f, 0.0105f); break;
                case Mood.Dizzy: Line(m, u => new Vector3(u * 0.068f, Mathf.Sin(u * 9) * 0.014f, -0.9f * u * u * 0.0046f), 0.0105f, ink, 28); break; case Mood.Focus: Arc(0.040f, 0.006f, 0.0105f); m.Ball(new Vector3(0.030f, -0.014f, 0.012f), new Vector3(0.018f, 0.022f, 0.010f), red, 8); break; default: m.Ball(Vector3.zero, new Vector3(0.022f, 0.026f, 0.014f), Palette.Hex(0x5A1230), 10); break; }
            return m.ToMesh("mouth" + k);
        }
        static readonly Mesh[] Simple = new Mesh[3];
        /// <summary>Лицо клиента одной сеткой: 0 — злой, 1 — «мне только спросить», 2 — весёлый.</summary>
        public static Mesh Plain(int k)
        {
            if (Simple[k]) return Simple[k]; var m = new MeshB(); for (int s = -1; s <= 1; s += 2) { m.Ball(new Vector3(s * 0.098f, 0.345f, 0.252f), new Vector3(0.062f, k == 1 ? 0.085f : 0.068f, 0.032f), White, 10); m.Ball(new Vector3(s * 0.090f, 0.340f, 0.280f), new Vector3(0.028f, 0.034f, 0.012f), Ink, 8); m.At(On(s * 0.10f, k == 1 ? 0.485f : 0.445f), Quaternion.Euler(0, 0, s * (k == 0 ? 24 : k == 1 ? -14 : -6))).Box(Vector3.zero, new Vector3(0.11f, 0.032f, 0.034f), 0.012f, Palette.Hex(0x5A1020)); m.Reset(); }
            if (k == 0) Line(m, u => new Vector3(u * 0.062f, 0.158f - 0.026f * (u * u - 0.5f), 0.250f), 0.013f, Palette.Hex(0x5A1020), 10); else { m.Ball(new Vector3(0, 0.155f, 0.246f), k == 1 ? new Vector3(0.036f, 0.044f, 0.02f) : new Vector3(0.075f, 0.050f, 0.02f), Palette.Hex(0x4A0818), 10); if (k == 2) m.Box(new Vector3(0, 0.185f, 0.258f), new Vector3(0.09f, 0.020f, 0.016f), 0.006f, White); } return Simple[k] = m.ToMesh("plain" + k);
        }

        public void Colors(Color body, Color shoe, bool hair) { _hair.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_Color", Color.Lerp(body, Palette.Hex(0x0C2A66), 0.45f)); _hair.SetActive(hair); foreach (var s in _shoe) s.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_Color", shoe); }
        GameObject _watch; public void Bare(bool on, bool beak = false) { if (on) _hair.SetActive(false); _mouth.gameObject.SetActive(!beak); _watch.SetActive(!on); for (int s = 0; s < 2; s++) { _shoe[s].SetActive(!on); _sock[s].SetActive(!on); } }
        public void Feel(Mood m, float sec) { _mood = m; _moodT = sec; }
        public void Tick(float dt)
        {
            _moodT -= dt; var m = _moodT > 0 ? _mood : Base; if (m != _shown) { _shown = m; _mouth.sharedMesh = Mouths[(int)m]; } _blink -= dt; if (_blink < 0) { _blink = Fx.R(0.9f, 3.6f); _blinkT = 0; } _blinkT += dt; float lid = _blinkT < 0.13f ? Mathf.Abs(_blinkT / 0.065f - 1) : 1;
            if ((_sac -= dt) < 0) { _sac = Fx.R(0.25f, 1.3f); _lookTo = Fx.R(0, 1) < 0.45f ? Vector2.zero : new Vector2(Fx.R(-1, 1), Fx.R(-0.8f, 0.8f)); } var g = Gaze ?? _lookTo; if (m == Mood.Dizzy) g = new Vector2(Mathf.Cos(Clock.Now * 11), Mathf.Sin(Clock.Now * 11)); _look = Vector2.Lerp(_look, g, Ease.K(22, dt));
            float open = m == Mood.Shock ? 1.28f : m == Mood.Sleepy ? 0.34f : m == Mood.Focus || m == Mood.Angry ? 0.74f : m == Mood.Happy ? 0.92f : 1; _eyes.localScale = new Vector3(m == Mood.Shock ? 1.10f : 1, Mathf.Max(0.07f, open * lid), 1); _pup.localPosition = new Vector3(_look.x * 0.024f, _look.y * 0.030f, 0); _pup.localScale = m == Mood.Shock ? new Vector3(1, 0.62f, 1) : Vector3.one;
            float up = m == Mood.Shock ? 0.050f : m == Mood.Happy ? 0.022f : m == Mood.Angry || m == Mood.Focus ? -0.030f : 0, tilt = m == Mood.Angry ? -26 : m == Mood.Sad ? 22 : m == Mood.Focus ? -12 : m == Mood.Shock ? 8 : 0; float w = 0.006f * Mathf.Sin(Clock.Now * 3); _browL.localPosition = On(-0.10f, 0.462f + up + w); _browR.localPosition = On(0.10f, 0.462f + up - w); _browL.localRotation = Quaternion.Euler(0, -18, tilt); _browR.localRotation = Quaternion.Euler(0, 18, -tilt);
        }
    }
}
