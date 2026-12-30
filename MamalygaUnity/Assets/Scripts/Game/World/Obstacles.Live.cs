using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Встречка: машины едут навстречу, хотя бы одна полоса всегда свободна. С крыши можно оттолкнуться.</summary>
    public sealed class Traffic : Obst
    {
        sealed class Auto { public Transform tr; public float X, Z, From, V, Half, Top, Squash, Vy, Y; public int Turn; public bool Go, Rode, Beep; } readonly List<Auto> _a = new List<Auto>(); static readonly (string id, float k, float yaw, float half, float top)[] Cars = { ("car", 1.0f, 180, 1.8f, 1.0f), ("van", 0.95f, 180, 1.85f, 1.35f), ("cop", 1.0f, 180, 1.85f, 1.2f), ("bus", 0.86f, 90, 2.5f, 2.2f) }; bool _said; protected override float Behind => 26;
        public Traffic(Round g, LevelItem i) : base(g, i, "traffic")
        {
            var r = g.R; int free = r.Int(0, 3); for (int w = 0; w < 4; w++) { int was = free; do free = r.Int(0, 3); while (free == was && w > 0); int n = w == 0 ? 1 : r.Chance(0.6f) ? 2 : 1, first = r.Int(0, 2); for (int k = 0, c = 0; k < 3 && c < n; k++) { int lane = (free + 1 + (k + first) % 2) % 3; if (k == 2 || c == 1 && lane == (free + 1 + first % 2) % 3) continue; c++; var d = Cars[r.Int(0, w == 0 ? 2 : 4)]; if (d.id == "bus" && n == 2) d = Cars[2]; float z = i.Z + 17 + w * 11.2f + r.Range(-0.8f, 0.8f); var t = new GameObject("auto").transform; t.SetParent(T, false); Transform m = Models.Put(d.id, t, Vector3.zero, d.yaw, d.k).transform; Kit.Blob(t, 1.7f); var lamp = new MeshB(); lamp.Glow = 1; for (int s = -1; s <= 1; s += 2) lamp.Ball(new Vector3(s * 0.52f, 0.45f, -d.half - 0.02f), new Vector3(0.13f, 0.10f, 0.05f), Palette.Hex(0xFFF6C8), 8); Kit.Obj("lamps", t, lamp.ToMesh("lamps"), Kit.Clay, Vector3.zero, false); _a.Add(new Auto { tr = t, X = (lane - 1) * 2.35f, Z = z, From = i.Z + w * 11.2f - 14, V = 6 + r.Range(0f, 1.2f), Half = d.half, Top = d.top, Turn = r.Sign }); } }
            foreach (var a in _a) Set(a);
        }
        void Set(Auto a) { a.tr.position = new Vector3(a.X, a.Y + (a.Go ? 0.03f * Mathf.Abs(Mathf.Sin(Clock.Now * 13 + a.From)) : 0), a.Z); float q = 0.35f * a.Squash * Mathf.Sin(a.Squash * 12); a.tr.localScale = new Vector3(1 + q * 0.4f, 1 - q, 1); }
        protected override void Run(float dt)
        {
            if (!_said && I.Z - G.Z < 13 && G.OnRoad) { _said = true; Sfx.Play("horn", 0.7f); G.Hud.Say("traffic", 2); }
            foreach (var a in _a)
            {
                if (!a.tr.gameObject.activeSelf) continue; if (!a.Go) { if (G.Z > a.From && G.OnRoad) a.Go = true; Set(a); if (!a.Go) continue; } a.Squash = Mathf.MoveTowards(a.Squash, 0, dt * 2.5f); a.Z -= a.V * dt; if (!a.Beep && a.Z - G.Z < 12 && a.Z > G.Z && Mathf.Abs(a.X - G.X) < 1.4f) { a.Beep = true; Sfx.Play("horn", 0.55f, a.Top > 2 ? 0.7f : 1.15f); }
                if (a.Z < I.Z + 1.5f) { a.X += a.Turn * 7.5f * dt * Mathf.Clamp01((I.Z + 1.5f - a.Z) / 1.6f + 0.25f); if (Mathf.Abs(a.X) > Track.W - 0.2f) { a.Vy -= 20 * dt; a.Y += (a.Vy + 5) * dt; } if (a.Y < -7 || a.Z < I.Z - 22) { a.tr.gameObject.SetActive(false); continue; } a.tr.rotation = Quaternion.Slerp(a.tr.rotation, Quaternion.Euler(a.Vy * 1.6f, -52 * a.Turn, 0), Ease.K(6, dt)); } // дальше не поедет: съезжает с дороги прыжком
                Set(a); if (!G.OnRoad || a.Y < -0.3f || Mathf.Abs(a.Z - G.Z) > a.Half + 0.45f || Mathf.Abs(a.X - G.X) > 1.12f) continue;
                if (G.Vy < 0 && G.Y > a.Top * 0.55f && G.Y < a.Top + 0.7f && !a.Rode) { a.Rode = true; a.Squash = 1; G.Launch(8.4f, true); G.AddCoins(3); Fx.Text(new Vector3(a.X, a.Top + 1.6f, a.Z), Loc.T("ПО КРЫШЕ! +3", "ROOF BOUNCE! +3"), Ui.Gold, 0.9f, 0.9f); Sfx.Play("alarm", 0.4f); G.App.Give(Feat.Roof); continue; }
                if (G.Y < a.Top * 0.8f && Cool <= 0 && !G.Safe) { Cool = 1.4f; a.Squash = 1; Sfx.Play("horn", 0.9f); G.Bump("traffic_hit", G.X >= a.X ? 1 : -1); }
            }
        }
        /// <summary>Где сейчас проехать: для автоигрока.</summary>
        public float Free { get { float best = 0, bd = -1; for (int k = -1; k <= 1; k++) { float x = k * 2.35f, d = 99; foreach (var a in _a) if (a.tr.gameObject.activeSelf && Mathf.Abs(a.X - x) < 1.2f && a.Z + a.Half > G.Z - 0.5f) d = Mathf.Min(d, a.Z - G.Z); if (d > bd + 0.5f || Mathf.Abs(d - bd) <= 0.5f && Mathf.Abs(x - G.X) < Mathf.Abs(best - G.X)) { bd = d; best = x; } } return best; } }
    }

    /// <summary>«Замри»: с арки смотрят. Пока смотрят — стоишь, отвернулись — бежишь.</summary>
    public sealed class Watch : Obst
    {
        readonly Transform _who, _eyes; readonly Body _b; readonly Label _s; readonly GameObject _red, _green; int _st; float _t = 1.2f, _yaw = 0; bool _said, _caught, _paid, _clean = true; float End => I.Z + I.Len; public bool Looking => _st == 2; public bool Soon => _st == 1;
        public Watch(Round g, LevelItem i) : base(g, i, "watch")
        {
            const float H = 5.6f; Kit.Obj("gantry", T, Toys.Gantry(Track.W + 0.45f, H), Kit.Clay, new Vector3(0, 0, i.Len + 1.5f)); _who = new GameObject("who").transform; _who.SetParent(T, false); _who.localPosition = new Vector3(0, H + 0.12f, i.Len + 1.5f); if (i.N == 0) { var p = Kit.Obj("pigeon", _who, Toys.Pigeon(), Kit.Clay).transform; p.localScale = Vector3.one * 7.5f; } else { _b = i.N == 1 ? PenaltyGig.Baba(_who) : new Body(_who, RedView.Red, 1); if (i.N == 2) { _b.Costume("client"); Kit.Obj("face", _b.HeadT, Face.Plain(0), Kit.Clay, Vector3.zero, false); } _b.Scale = 1.9f; _b.Play(Clip.Stand, 0); }
            var m = new MeshB(); m.Mat(Tx.Paint); m.Box(new Vector3(0, 4.35f, i.Len + 1.30f), new Vector3(3.6f, 1.15f, 0.12f), 0.05f, Palette.Hex(0x1B2440)); m.Mat(Tx.None); Kit.Obj("board", T, m.ToMesh("board"), Kit.Clay); _s = new Label(T, "", new Vector3(0, 4.35f, i.Len + 1.22f), 0.95f, Color.white, Palette.Hex(0x0B1020), 0.12f, false, 2);
            _red = Zone(Palette.Hex(0xFF2B3D, 0.34f)); _green = Zone(Palette.Hex(0x35E07A, 0.16f)); var e = new MeshB(); e.Glow = 1; for (int s = -1; s <= 1; s += 2) e.Ball(new Vector3(s * 0.32f, 0, 0), 0.15f, Palette.Hex(0xFF2B3D), 10); _eyes = Kit.Obj("eyes", _who, e.ToMesh("eyes"), Kit.Clay, new Vector3(0, i.N == 0 ? 2.05f : 2.75f, 0.95f), false).transform; State(0);
        }
        GameObject Zone(Color c) { var m = new MeshB(); float w = Track.W - 0.06f; m.Quad(new Vector3(-w, 0.03f, 0), new Vector3(-w, 0.03f, I.Len), new Vector3(w, 0.03f, I.Len), new Vector3(w, 0.03f, 0), c); return Kit.Obj("zone", T, m.ToMesh("zone"), Kit.Flat, Vector3.zero, false); }
        void State(int s)
        {
            _st = s; _caught = false; _red.SetActive(s == 2); _green.SetActive(s == 0); _eyes.gameObject.SetActive(s == 2); _t = s == 0 ? G.R.Range(1.25f, 2.1f) : s == 1 ? 0.55f : G.R.Range(1.15f, 1.7f); _s.Fill = s == 0 ? Palette.Hex(0x5CFF8A) : s == 1 ? Palette.Hex(0xFFE14A) : Palette.Hex(0xFF5566); _s.Set(s == 0 ? Loc.T("БЕГИ", "GO") : s == 1 ? "• • •" : Loc.T("ЗАМРИ", "FREEZE")); if (!In) return; if (s == 1) Sfx.Play("beep", 0.6f, 1.2f); else if (s == 2) { Sfx.Play(I.N == 0 ? "coo" : "voice2", 0.9f, 0.6f); Haptics.Medium(); }
        }
        bool In => G.OnRoad && G.Z > I.Z - 0.5f && G.Z < End;
        protected override void Run(float dt)
        {
            if (!_said && I.Z - G.Z < 9 && G.OnRoad) { _said = true; State(0); _t = 1.5f; G.Hud.Say("watch", 3); } bool on = G.Z > I.Z - 9 && G.Z < End; if (on && !G.Phoning) { _t -= dt; if (_t <= 0) State((_st + 1) % 3); } else if (!on && _st != 0) State(0);
            float goal = _st == 0 ? 0 : 180; _yaw = Mathf.MoveTowards(_yaw, goal, dt * (goal > 90 ? 420 : 300)); _who.localRotation = Quaternion.Euler(0, _yaw, _st == 1 ? 3 * Mathf.Sin(Clock.Now * 40) : 0); if (_b != null) { _b.Play(_st == 2 ? Clip.Push : Clip.Stand, 0.12f); _b.LookTilt = _st == 2 ? 24 : 0; _b.Tick(dt); }
            if (_st == 2 && In && !_caught && !G.Safe && _t < 1.0f && (Mathf.Abs(G.Speed) > 1.4f || !G.Grounded)) { _caught = true; _clean = false; Sfx.Play("alarm", 0.6f); Fx.Spark(new Vector3(G.X, 1, G.Z), 16, Palette.Hex(0xFF2B3D), 7, 0.15f); G.Bump("watch_bad", G.X > 0 ? -1 : 1); }
            if (!_paid && G.Z > End && G.OnRoad) { _paid = true; State(0); if (_clean) { G.AddCoins(10); Fx.Text(G.Hero.HeadPos + Vector3.up * 1.2f, Loc.T("НЕ ЗАМЕТИЛИ! +10", "UNSEEN! +10"), Ui.Gold, 1, 1.2f); Sfx.Play("win", 0.6f); G.Hud.Say("watch_ok", 3); G.App.Give(Feat.Ghost); } }
        }
    }

    /// <summary>Связка шаров: палец держишь — вверх, отпустил — вниз.</summary>
    public sealed class Fly : Obst
    {
        bool _done; readonly Transform _s; readonly List<(Transform tr, float x, float y, float ph)> _birds = new List<(Transform, float, float, float)>(); readonly List<CoinView> _coins = new List<CoinView>();
        public static Mesh Bunch { get { if (_m) return _m; var m = new MeshB(); var c = new[] { 0xE0313C, 0xFFC62E, 0x2FA7C9, 0x35C977, 0xB07CFF }; for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad; var p = new Vector3(Mathf.Cos(a) * 0.52f, 1.75f + (i % 2) * 0.35f, Mathf.Sin(a) * 0.52f); m.Mat(Tx.None); m.Ball(p, new Vector3(0.42f, 0.52f, 0.42f), Palette.Hex(c[i]), 14); m.Ball(p + new Vector3(-0.14f, 0.2f, -0.28f), new Vector3(0.09f, 0.13f, 0.04f), Color.white, 6); m.Cyl(Vector3.zero, p - Vector3.up * 0.5f, 0.012f, 0.012f, 0.002f, Color.white, 4); } return _m = m.ToMesh("bunch"); } } static Mesh _m;
        public Fly(Round g, LevelItem i) : base(g, i, "fly")
        {
            _s = Kit.Obj("bunch", T, Bunch, Kit.Clay, new Vector3(0, 0.7f, 0)).transform; var m = new MeshB(); m.Glow = 0.5f; m.Torus(new Vector3(0, 0.02f, 0), 1.7f, 0.04f, Palette.Hex(0xFFE14A), 34, 6); Kit.Obj("ring", T, m.ToMesh("ring"), Kit.Clay); float y = 2.2f, x = 0; for (float z = 6; z < i.Len - 3; z += 1.5f) { y = 3.3f + 1.7f * Mathf.Sin(z * 0.23f + i.Phase); x = 1.5f * Mathf.Sin(z * 0.16f); _coins.Add(g.AddCoin(new Vector3(x, y, i.Z + z))); }
            for (int k = 0; k < 3; k++) { float bz = 15 + k * 11, by = 3.3f + 1.7f * Mathf.Sin(bz * 0.23f + i.Phase); var b = Kit.Obj("bird", T, Toys.PigeonLite(), Kit.Clay, new Vector3(0, by, bz)).transform; b.localScale = Vector3.one * 3.4f; b.localRotation = Quaternion.Euler(0, 180, 0); _birds.Add((b, 0, by > 3.3f ? by - 2.6f : by + 2.6f, k * 2.1f)); }
        }
        protected override void Run(float dt)
        {
            foreach (var b in _birds) { if (!b.tr.gameObject.activeSelf) continue; float x = 1.9f * Mathf.Sin(Clock.Now * 1.5f + b.ph); b.tr.localPosition = new Vector3(x, b.y + 0.15f * Mathf.Sin(Clock.Now * 6), b.tr.localPosition.z); b.tr.localRotation = Quaternion.Euler(0, 180 + 25 * Mathf.Cos(Clock.Now * 1.5f + b.ph), 14 * Mathf.Sin(Clock.Now * 12)); if (G.Aloft && (b.tr.position - new Vector3(G.X, G.Y + 1, G.Z)).magnitude < 1.25f) { b.tr.gameObject.SetActive(false); G.Pop(); Fx.Spark(b.tr.position, 14, Color.white, 6); Sfx.Play("coo", 0.9f, 1.3f); } }
            if (_done) return; _s.localPosition = new Vector3(0, 0.7f + 0.14f * Mathf.Sin(Clock.Now * 3), 0); _s.localRotation = Quaternion.Euler(0, Clock.Now * 60, 4 * Mathf.Sin(Clock.Now * 2)); if (G.OnRoad && G.Z > I.Z - 0.7f && G.Z < I.Z + 4 && G.Y < 3) { _done = true; _s.gameObject.SetActive(false); G.Float(I.Z + I.Len); }
        }
        /// <summary>Высота ближайшей мамалыги — для автоигрока.</summary>
        public CoinView Next { get { foreach (var c in _coins) if (!c.Taken && c.Pos.z > G.Z + 0.6f) return c; return null; } }
    }

    /// <summary>НЛО: встал в луч — прокатили по воздуху и вернули.</summary>
    public sealed class Beam : Obst
    {
        readonly Transform _u; readonly GameObject _ray; int _st; float _t; Vector3 _p; protected override float Behind => 40;
        public Beam(Round g, LevelItem i) : base(g, i, "beam")
        {
            _u = new GameObject("ufo").transform; _u.SetParent(T, false); Kit.Obj("hull", _u, Slots.Has("ufo") ? Slots.Solo("ufo") : Toys.Ufo(), Kit.Clay).transform.localScale = Vector3.one * 0.72f; if (!Slots.Has("ufo")) Kit.Obj("dome", _u, Toys.UfoDome(), Kit.Flat, Vector3.zero, false).transform.localScale = Vector3.one * 0.72f; var m = new MeshB(); m.Lathe(new Vector3(0, -7.4f, 0), new[] { new Vector2(1.5f, 0), new Vector2(0.7f, 7.4f) }, new Color(0.62f, 1, 0.80f, 0.5f), 22, new[] { new Color(0.62f, 1, 0.80f, 0.14f), new Color(0.62f, 1, 0.80f, 0.5f) }); _ray = Kit.Obj("ray", _u, m.ToMesh("ray"), Kit.Flat, Vector3.zero, false); var r = new MeshB(); r.Glow = 0.8f; r.Torus(new Vector3(i.X, 0.03f, 0), 1.45f, 0.05f, Palette.Hex(0x7BE0A0), 32, 6); Kit.Obj("ring", T, r.ToMesh("ring"), Kit.Clay, Vector3.zero, false); _p = new Vector3(i.X, 7.4f, i.Z); _u.position = _p;
        }
        protected override void Run(float dt)
        {
            _u.Rotate(0, 130 * dt, 0); if (_st == 0) { _p = new Vector3(I.X, 7.4f + 0.15f * Mathf.Sin(Clock.Now * 2.4f), I.Z); _u.position = _p; if (G.OnRoad && Mathf.Abs(G.Z - I.Z) < 1.1f && Mathf.Abs(G.X - I.X) < 1.45f && G.Lift(I.Z + I.Len)) { _st = 1; Sfx.Play("ufo", 0.8f); G.Hud.Say("beam", 3); } return; }
            if (_st == 1) { _p = Vector3.Lerp(_p, new Vector3(G.X, 7.6f, G.Z), Ease.K(14, dt)); _u.position = _p; if (!G.Beamed) { _st = 2; _ray.SetActive(false); G.AddCoins(4); G.St.AddPower(0.06f, 1); } return; } _t += dt; _p += new Vector3(I.X >= 0 ? 9 : -9, 7 * _t, 12) * dt; _u.position = _p; if (_t > 3) _u.gameObject.SetActive(false);
        }
    }

    /// <summary>Конвейер: три ленты, каждая едет по-своему.</summary>
    public sealed class Belt : Obst
    {
        static readonly int[,] Lay = { { 1, 0, -1 }, { -1, 1, 0 }, { 0, -1, 1 }, { 1, -1, 0 }, { -1, 0, 1 }, { 0, 1, -1 } }; readonly Transform[] _m = new Transform[3]; readonly float[] _o = new float[3]; bool _said; const float LW = Track.W * 2 / 3, Gap = 2.0f; int Kind(int k) => Lay[I.N % 6, k];
        public Belt(Round g, LevelItem i) : base(g, i, "belt")
        {
            var b = new MeshB(); b.Mat(Tx.Paint); for (int k = 0; k <= 3; k++) b.Box(new Vector3(-Track.W + k * LW, 0.06f, i.Len * 0.5f), new Vector3(0.12f, 0.14f, i.Len + 0.3f), 0.02f, Palette.Hex(0x8C96A4)); for (int e = 0; e < 2; e++) b.Cyl(new Vector3(-Track.W, 0.03f, e * i.Len), new Vector3(Track.W, 0.03f, e * i.Len), 0.12f, 0.12f, 0.01f, Palette.Hex(0xFFC62E), 10); b.Mat(Tx.Rib); for (int k = 0; k < 3; k++) { int d = Kind(k); b.Box(new Vector3(-Track.W + (k + 0.5f) * LW, 0.02f, i.Len * 0.5f), new Vector3(LW - 0.14f, 0.05f, i.Len), 0, Palette.Hex(d > 0 ? 0x2E6B4A : d < 0 ? 0x7A2E38 : 0x3E464F), 1); } Kit.Obj("frame", T, b.ToMesh("frame"), Kit.Clay, Vector3.zero, false);
            for (int k = 0; k < 3; k++) { int d = Kind(k); var m = new MeshB(); m.Glow = 0.55f; var c = Palette.Hex(d > 0 ? 0x5CFF8A : d < 0 ? 0xFF6F7F : 0xAEB8C4); int n = Mathf.RoundToInt(i.Len / Gap) - 1; for (int q = 0; q < n; q++) { float z = q * Gap + 0.6f, f = d < 0 ? -1 : 1; if (d == 0) { m.Quad(new Vector3(-0.7f, 0.055f, z), new Vector3(-0.7f, 0.055f, z + 0.12f), new Vector3(0.7f, 0.055f, z + 0.12f), new Vector3(0.7f, 0.055f, z), c); continue; } for (int s = -1; s <= 1; s += 2) { var a = new Vector3(0, 0.055f, z + 0.4f * f + 0.35f); var e = new Vector3(s * 0.72f, 0.055f, z - 0.25f * f + 0.35f); var w = new Vector3(0, 0, -0.26f * f); if (s * f > 0) m.Quad(a, e, e + w, a + w, c); else m.Quad(e, a, a + w, e + w, c); } } _m[k] = Kit.Obj("marks", T, m.ToMesh("marks"), Kit.Clay, Vector3.zero, false).transform; }
        }
        protected override void Run(float dt)
        {
            for (int k = 0; k < 3; k++) { int d = Kind(k); _o[k] = Mathf.Repeat(_o[k] + d * 5.5f * dt, Gap); _m[k].localPosition = new Vector3(-Track.W + (k + 0.5f) * LW, 0, _o[k]); } if (!_said && I.Z - G.Z < 11 && G.OnRoad) { _said = true; G.Hud.Say("belt", 2); }
            if (!G.OnRoad || !G.Grounded || G.Z < I.Z || G.Z > I.Z + I.Len) return; int l = Mathf.Clamp((int)((G.X + Track.W) / LW), 0, 2), v = Kind(l); if (v == 0) return; G.Carry(v > 0 ? 6.5f : -5.6f); if (v > 0 && Fx.R(0, 1) < dt * 14) Fx.Spark(new Vector3(G.X, 0.2f, G.Z - 0.4f), 1, Palette.Hex(0x5CFF8A), 3);
        }
        public float Fast { get { for (int k = 0; k < 3; k++) if (Kind(k) > 0) return -Track.W + (k + 0.5f) * LW; return 0; } }
    }

    /// <summary>Сверху роняют: сначала тень, потом посылка.</summary>
    public sealed class Drop : Obst
    {
        sealed class Thing { public Transform tr, mark; public Vector3 At; public float T; public int Kind; public bool Down; } readonly List<Thing> _t = new List<Thing>(); float _next; int _n; bool _said; const float Fall = 0.95f; protected override float Behind => 16; static readonly string[] Ids = { "", "crate", "cow", "mamalyga_big", "barrel_wood" }; static readonly float[] Ks = { 1.25f, 1.3f, 0.8f, 0.55f, 1.2f }; static Mesh _ring;
        public Drop(Round g, LevelItem i) : base(g, i, "drop") { }
        public static Transform Mark(Transform root, Vector3 at, float r) { if (!_ring) { var m = new MeshB(); var c = Palette.Hex(0xFF2B3D, 0.55f); for (int i = 0; i < 32; i++) { float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16; Vector3 P(float q, float s) => new Vector3(Mathf.Cos(q) * s, 0, Mathf.Sin(q) * s); m.Quad(P(b, 0.84f), P(a, 0.84f), P(a, 1), P(b, 1), Palette.Hex(0xFF2B3D, 0.95f)); m.Quad(P(b, 0), P(a, 0), P(a, 0.84f), P(b, 0.84f), new Color(c.r * 0.35f, 0, 0.05f, 0.42f)); } _ring = m.ToMesh("target"); } var t = Kit.Obj("target", root, _ring, Kit.Flat, at + Vector3.up * 0.04f, false).transform; t.localScale = new Vector3(r, 1, r); return t; }
        public static Transform Make(Transform root, int kind, Vector3 at) { var t = new GameObject("thing").transform; t.SetParent(root, false); t.position = at; bool art = Ids[kind] != "" && Slots.Has(Ids[kind]); var o = Kit.Obj("m", t, art ? Slots.Solo(Ids[kind]) : Wall.One, Kit.Clay).transform; float k = art ? Ks[kind] : Ks[0]; o.localScale = Vector3.one * k; if (!art) o.localPosition = new Vector3(0, 0.36f * k, 0); return t; }
        protected override void Run(float dt)
        {
            if (!_said && I.Z - G.Z < 8 && G.OnRoad) { _said = true; G.Hud.Say("drop", 2); } bool on = G.OnRoad && G.Z > I.Z - 5 && G.Z < I.Z + I.Len - 6 && !G.Phoning; _next -= dt; if (on && _next <= 0) { _n++; _next = 0.62f; float z = Mathf.Clamp(G.Z + Mathf.Max(0, G.Speed) * (Fall + 0.08f) + 0.2f, I.Z, I.Z + I.Len), x = _n % 3 == 0 ? G.R.Range(-2.7f, 2.7f) : Mathf.Clamp(G.X + G.R.Range(-0.5f, 0.5f), -2.8f, 2.8f); var at = new Vector3(x, 0, z); _t.Add(new Thing { At = at, Kind = (I.N + _n / 2) % 5, mark = Mark(G.Root, at, 1.05f) }); }
            for (int i = _t.Count - 1; i >= 0; i--)
            {
                var q = _t[i]; q.T += dt; float k = q.T / Fall; if (!q.Down) { float b = 1.05f * (0.55f + 0.45f * k) * (1 + 0.05f * Mathf.Sin(q.T * 26)); q.mark.localScale = new Vector3(b, 1, b); if (k > 0.35f) { if (!q.tr) q.tr = Make(G.Root, q.Kind, q.At + Vector3.up * 14); float u = (k - 0.35f) / 0.65f; q.tr.position = q.At + Vector3.up * (14 * (1 - u * u)); q.tr.rotation = Quaternion.Euler(0, u * 200, 20 * (1 - u)); } if (k < 1) continue; q.Down = true; q.T = 0; Object.Destroy(q.mark.gameObject); q.tr.position = q.At; q.tr.rotation = Quaternion.Euler(0, 200, 0); Fx.Dust(q.At, 9, 4); Sfx.Play(q.Kind == 2 ? "moo" : "thud", 0.7f, q.Kind == 2 ? 1.2f : 0.9f); G.App.Cam.Shake(0.22f); if (G.OnRoad && Mathf.Abs(G.X - q.At.x) < 0.95f && Mathf.Abs(G.Z - q.At.z) < 0.95f && G.Y < 1.3f) G.Bump("drop_hit", G.X >= q.At.x ? 1 : -1); else if (Mathf.Abs(G.X - q.At.x) < 2.0f && Mathf.Abs(G.Z - q.At.z) < 2.2f) { Fx.Text(G.Hero.HeadPos + Vector3.up * 0.8f, Loc.T("УВЕРНУЛСЯ +1", "DODGED +1"), Color.white, 0.46f, 0.6f); G.AddCoins(1); } continue; }
                float sq = q.T < 0.3f ? 0.35f * (1 - q.T / 0.3f) * Mathf.Cos(q.T * 28) : 0; q.tr.localScale = new Vector3(1 + sq, 1 - sq, 1 + sq); if (q.T > 0.35f) { if (q.Kind != 2) { Fx.Shards(q.At + Vector3.up * 0.5f, 1, 0.8f, q.Kind == 3 ? Ui.Gold : Palette.Hex(0xD9A86A), 9); Sfx.Play("crack", 0.35f, 1.2f); if (q.At.z > G.Z - 1) G.AddCoin(q.At); } else q.tr.position += new Vector3(0, 0, 0); if (q.Kind != 2 || q.T > 1.6f) { Object.Destroy(q.tr.gameObject); _t.RemoveAt(i); } }
            }
        }
        public float Safe { get { float x = G.X; foreach (var q in _t) if (!q.Down && Mathf.Abs(q.At.x - x) < 1.3f) x = q.At.x > 0 ? q.At.x - 1.9f : q.At.x + 1.9f; return x; } }
    }

    /// <summary>Главный этажа: каждый пятый уровень кончается погоней. Он бежит впереди и кидается, ты подбираешь тапки и отвечаешь.</summary>
    public sealed class Chief : Obst
    {
        sealed class Bomb { public Transform tr, mark; public Vector3 A, B; public float T; } sealed class Ammo { public Transform tr; public Vector3 P; public bool Off; } sealed class Back { public Transform tr; public Vector3 A; public float T; }
        readonly List<Bomb> _b = new List<Bomb>(); readonly List<Ammo> _a = new List<Ammo>(); readonly List<Back> _f = new List<Back>(); readonly Transform _m; readonly Body _body; readonly Label _hp, _name; int _st, _hits; float _t, _throw = 1.6f, _z, _x, _hurt, _fallV, _y; const int Hp = 5; const float Ahead = 14.5f; protected override float Behind => 14; public int State => _st; readonly Transform _wl, _wr;
        public static string Name(int n) => n == 0 ? Loc.T("ГЛАВНЫЙ ГОЛУБЬ", "PIGEON-IN-CHIEF") : n == 1 ? Loc.T("БАБА ЗИНА", "GRANNY ZINA") : n == 2 ? Loc.T("НЕДОВОЛЬНЫЙ КЛИЕНТ", "ANGRY CUSTOMER") : Loc.T("КОРОВА-ДИРЕКТОР", "COW DIRECTOR");
        public Chief(Round g, LevelItem i) : base(g, i, "chief")
        {
            _m = new GameObject("boss").transform; _m.SetParent(g.Root, false); if (i.N == 0) { var p = Kit.Obj("p", _m, Hats.PigeonMesh(), Kit.Clay).transform; p.localScale = Vector3.one * 9.5f; _wl = Kit.Obj("wing", _m, Toys.Wing(-1), Kit.Clay, new Vector3(-0.55f, 1.45f, -0.1f)).transform; _wr = Kit.Obj("wing", _m, Toys.Wing(1), Kit.Clay, new Vector3(0.55f, 1.45f, -0.1f)).transform; _wl.localScale = _wr.localScale = Vector3.one * 2.8f; var c = Kit.Obj("crown", _m, Crown(), Kit.Clay, new Vector3(0, 3.05f, 0.42f)).transform; c.localScale = Vector3.one * 1.3f; }
            else if (i.N == 3) { Models.Put("cow", _m, Vector3.zero, 0, 1.75f); Kit.Obj("crown", _m, Crown(), Kit.Clay, new Vector3(0, 2.72f, 1.6f)); } else { _body = i.N == 1 ? PenaltyGig.Baba(_m) : new Body(_m, RedView.Red, 1); if (i.N == 2) { _body.Costume("client"); Kit.Obj("face", _body.HeadT, Face.Plain(0), Kit.Clay, Vector3.zero, false); Hats.Make(_body, Hat.Crown); } _body.Scale = 2.25f; _body.Play(Clip.Idle, 0); } Kit.Blob(_m, 1.6f); _z = i.Z + Ahead + 1.5f;
            _name = new Label(g.Root, Name(i.N), Vector3.zero, 0.56f, Color.white, Palette.Hex(0x8E1B28), 0.34f, false, 4); _hp = new Label(g.Root, "", Vector3.zero, 0.52f, Color.white, Color.clear, 0, false, 4); Life(); float side = g.R.Sign; for (float z = 20; z < i.Len - 14; z += 10.5f) { side = -side; var p = new Vector3(side * g.R.Range(0.7f, 2.4f), 0.75f, i.Z + z); var t = Kit.Obj("ammo", g.Root, Toys.SlipperToy(), Kit.Clay, p).transform; t.localScale = Vector3.one * 2.1f; var rg = new MeshB(); rg.Glow = 0.8f; rg.Torus(Vector3.zero, 0.45f, 0.022f, Ui.Gold, 28, 6); Kit.Obj("halo", t, rg.ToMesh("halo"), Kit.Clay, new Vector3(0, -0.33f, 0), false); _a.Add(new Ammo { tr = t, P = p }); } Set();
        }
        static Mesh _crown; static Mesh Crown() { if (_crown) return _crown; var m = new MeshB(); m.Mat(Tx.Paint); m.Cyl(Vector3.zero, new Vector3(0, 0.18f, 0), 0.30f, 0.32f, 0.02f, Ui.Gold, 18); for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2 / 7; var p = new Vector3(Mathf.Cos(a) * 0.30f, 0.16f, Mathf.Sin(a) * 0.30f); m.Cyl(p, p + Vector3.up * 0.24f, 0.09f, 0.01f, 0.004f, Ui.Gold, 6); m.Ball(p + Vector3.up * 0.26f, 0.04f, Palette.Hex(0xE0313C), 7); } return _crown = m.ToMesh("boss-crown"); }
        void Life() { string s = ""; for (int i = 0; i < Hp - _hits; i++) s += "❤"; _hp.Set(s); }
        void Set() { float bob = _st == 1 ? Mathf.Abs(Mathf.Sin(_t * 8)) : 0; _m.position = new Vector3(_x, _y + (_body == null ? 0.28f * bob : 0), _z); if (_st < 2) _m.rotation = Quaternion.Euler(_body == null ? 5 * Mathf.Sin(_t * 8) : 0, 180, _hurt > 0 ? 14 * Mathf.Sin(_hurt * 40) : 0); float q = _hurt > 0 ? 0.16f * Mathf.Sin(_hurt * 30) : 0; _m.localScale = new Vector3(1 + q, 1 - q, 1 + q); if (_wl) { float w = _throw < 0.35f && _st == 1 ? 80 * Mathf.Sin(_throw * 9) : 10 + 14 * Mathf.Sin(_t * 8); _wl.localRotation = Quaternion.Euler(0, 0, 50 - w); _wr.localRotation = Quaternion.Euler(0, 0, -50 + w); } bool tag = _st < 2 && G.OnRoad; _name.Active = _hp.Active = tag; if (tag) { var c = G.App.Cam.C.transform; var h = _m.position + Vector3.up * (_body != null ? 4.75f : 4.15f); h.x *= 0.45f; float k = Mathf.Clamp((c.position - h).magnitude / 21, 0.55f, 1.25f); /* имя держится ближе к середине: у края экрана его обрезало */ _name.tr.SetPositionAndRotation(h + c.up * (0.60f * k), c.rotation); _hp.tr.SetPositionAndRotation(h, c.rotation); _name.tr.localScale = _hp.tr.localScale = new Vector3(k, k, k); } }
        protected override void Run(float dt)
        {
            _t += dt; _hurt = Mathf.Max(0, _hurt - dt); if (_st == 0) { if (_body != null) { _body.Play(Clip.Wave); _body.Tick(dt); } Set(); if (G.OnRoad && G.Z > I.Z - 5) { _st = 1; G.Hud.Big(Name(I.N), Palette.Hex(0xFF8A98)); G.Hud.Say("chief", 4); Sfx.Play(I.N == 0 ? "coo" : I.N == 3 ? "moo" : "horn", 1, 0.5f); Sfx.Play("alarm", 0.4f); G.App.Cam.Shake(0.6f); Haptics.Heavy(); } return; }
            foreach (var a in _a) if (!a.Off) { a.tr.position = a.P + Vector3.up * (0.14f * Mathf.Sin(_t * 4)); a.tr.Rotate(0, 170 * dt, 0); }
            if (_st == 1)
            {
                float end = I.Z + I.Len; float goal = Mathf.Min(G.Z + Ahead, end - 4); _z = Mathf.Max(_z, Mathf.Lerp(_z, goal, Ease.K(7, dt))); _x = Mathf.Lerp(_x, 1.9f * Mathf.Sin(_t * 1.1f), Ease.K(3, dt)); bool still = goal - _z < 0.4f && Mathf.Abs(G.Speed) < 1; if (_body != null) { _body.Play(_throw < 0.3f ? Clip.Push : still ? Clip.Bang : Clip.Run, 0.12f); _body.Tick(dt); }
                if (!G.Phoning && G.OnRoad) _throw -= dt; if (_throw <= 0 && G.OnRoad) { _throw = Mathf.Lerp(1.35f, 0.85f, _hits / (float)Hp); float lead = 0.95f, z = Mathf.Min(G.Z + Mathf.Max(0, G.Speed) * lead + 0.3f, _z - 3); var at = new Vector3(Mathf.Clamp(G.X + G.R.Range(-0.4f, 0.4f), -2.8f, 2.8f), 0, z); int kind = I.N == 0 ? 0 : I.N == 1 ? 3 : I.N == 2 ? 1 : 4; _b.Add(new Bomb { A = _m.position + new Vector3(0, 2.4f, -0.8f), B = at, tr = Drop.Make(G.Root, kind, _m.position), mark = Drop.Mark(G.Root, at, 1.05f) }); Sfx.Play("whoosh", 0.5f, 0.8f); }
                foreach (var a in _a) if (!a.Off && G.OnRoad && Mathf.Abs(a.P.z - G.Z) < 0.9f && Mathf.Abs(a.P.x - G.X) < 1.25f && G.Y < 1.6f) { a.Off = true; _f.Add(new Back { tr = a.tr, A = a.tr.position }); Sfx.Play("jump", 0.8f, 1.3f); Haptics.Light(); G.Hero.Punch(-4); G.Hero.Play(Clip.Push, 0.05f, 1.6f, true); G.KickT = 0.22f; }
                if (G.OnRoad && (G.Z > end - 10 || _hits >= Hp)) Fall(_hits >= Hp);
            }
            else { _t += dt; if (_st == 2) { _fallV -= 22 * dt; _y += _fallV * dt; _z += 9 * dt; _m.Rotate(-420 * dt, 90 * dt, 0); if (_y < -9) { _st = 3; _m.gameObject.SetActive(false); } } }
            for (int i = _b.Count - 1; i >= 0; i--) { var q = _b[i]; q.T += dt / 0.95f; float k = Mathf.Min(1, q.T); q.tr.position = Vector3.Lerp(q.A, q.B, k) + Vector3.up * (4 * 3.2f * k * (1 - k)); q.tr.rotation = Quaternion.Euler(k * 500, k * 300, 0); float b = 1.05f * (0.6f + 0.4f * k); q.mark.localScale = new Vector3(b, 1, b); if (k < 1) continue; Fx.Dust(q.B, 8, 4); Fx.Shards(q.B + Vector3.up * 0.4f, 0.9f, 0.7f, Palette.Hex(0xD9A86A), 8); Sfx.Play("crack", 0.5f); G.App.Cam.Shake(0.2f); if (G.OnRoad && Mathf.Abs(G.X - q.B.x) < 0.95f && Mathf.Abs(G.Z - q.B.z) < 0.95f && G.Y < 1.3f) G.Bump("drop_hit", G.X >= q.B.x ? 1 : -1); Object.Destroy(q.tr.gameObject); Object.Destroy(q.mark.gameObject); _b.RemoveAt(i); }
            for (int i = _f.Count - 1; i >= 0; i--) { var q = _f[i]; q.T += dt / 0.36f; float k = Mathf.Min(1, q.T); q.tr.position = Vector3.Lerp(q.A, _m.position + Vector3.up * 2.2f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI); q.tr.Rotate(900 * dt, 0, 0); if (k < 1) continue; Object.Destroy(q.tr.gameObject); _f.RemoveAt(i); if (_st != 1) continue; _hits++; _hurt = 0.45f; Life(); Fx.Spark(_m.position + Vector3.up * 2.2f, 22, Ui.Gold, 8, 0.17f); Fx.Text(_m.position + new Vector3(0, 1.0f, -1.6f), Loc.T("ТАПКОМ!", "SLIPPERED!"), Ui.Gold, 0.55f, 0.7f); Sfx.Play("punch", 1, 0.8f); Sfx.Play(I.N == 0 ? "coo" : I.N == 3 ? "moo" : "voice3", 0.8f, 1.4f); G.App.Cam.Shake(0.5f); Haptics.Medium(); G.AddCoins(2); Clock.Slow(0.35f, 0.1f); if (_hits == 3) G.Hud.Say("chief_hit", 3); }
            if (_st < 3) Set();
        }
        void Fall(bool won)
        {
            _st = 2; _fallV = 11; _name.Active = _hp.Active = false; foreach (var a in _a) if (!a.Off) { a.Off = true; a.tr.gameObject.SetActive(false); } foreach (var b in _b) { Object.Destroy(b.tr.gameObject); Object.Destroy(b.mark.gameObject); } _b.Clear(); Clock.Slow(0.18f, 0.5f); G.App.Cam.Shake(1); Haptics.Heavy(); Sfx.Play("cannon", 0.8f, 0.8f); Fx.Confetti(_m.position + Vector3.up * 2, 60, 9, 2); int c = won ? 40 : 10 + 4 * _hits; G.AddCoins(c); int pw = G.St.AddPower(won ? 0.35f : 0.15f, 5); G.Hud.Big(won ? Loc.T("ПОБЕЖДЁН!", "DEFEATED!") : Loc.T("УЛЕТЕЛ!", "GOT AWAY!"), Ui.Gold); Fx.Text(G.Hero.HeadPos + Vector3.up * 1.3f, "+" + pw + " 💪  +" + c * G.CoinWorth + " " + Loc.Mama, Ui.Gold, 0.9f, 1.8f); G.Hud.Say(won ? "chief_win" : "chief_out", 5); if (won) { Sfx.Play("win", 1); G.App.Give(Feat.Chief); G.App.Save.chiefs++; }
        }
        /// <summary>Куда бежать автоигроку: за тапком, но не под удар.</summary>
        public float Want { get { float x = G.X; foreach (var a in _a) if (!a.Off && a.P.z > G.Z && a.P.z < G.Z + 12) { x = a.P.x; break; } foreach (var b in _b) if (b.T < 0.9f && Mathf.Abs(b.B.x - x) < 1.25f && Mathf.Abs(b.B.z - G.Z - G.Speed * (1 - b.T) * 0.95f) < 2.4f) x = b.B.x > 0 ? b.B.x - 1.8f : b.B.x + 1.8f; return x; } }
    }
}
