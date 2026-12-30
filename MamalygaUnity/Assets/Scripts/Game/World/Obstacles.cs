using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Штука на дороге со своей логикой. Сама включается рядом с героем и сама решает, что с ним сделать.</summary>
    public abstract class Obst
    {
        public readonly LevelItem I; protected readonly Round G; protected readonly Transform T; protected float Cool; bool _on = true; protected virtual float Behind => 10;
        protected Obst(Round g, LevelItem i, string name) { G = g; I = i; T = new GameObject(name).transform; T.SetParent(g.Root, false); T.localPosition = new Vector3(0, 0, i.Z); }
        protected bool Near => Mathf.Abs(I.Z - G.Z) < 4 && G.OnRoad && Cool <= 0; protected abstract void Run(float dt);
        public void Tick(float dt) { float d = I.Z - G.Z; bool on = d < 74 && d > -Behind - I.Len; if (on != _on) { _on = on; T.gameObject.SetActive(on); } if (on) { Cool -= dt; Run(dt); } }
        public static Obst Make(Round g, LevelItem i)
        {
            switch (i.Kind) { case ItemKind.Pendulum: return new Pendulum(g, i); case ItemKind.Cross: return new Crosser(g, i); case ItemKind.Pad: return new Pad(g, i); case ItemKind.Quiz: return new QuizGate(g, i); case ItemKind.Boulder: return new Boulder(g, i); case ItemKind.Scooter: return new Scooter(g, i); case ItemKind.Puddle: return new Puddle(g, i); case ItemKind.Disco: return new DiscoFloor(g, i); case ItemKind.Wall: return new Wall(g, i); case ItemKind.Ball: return new Ball(g, i); } return null;
        }
    }

    /// <summary>Качается поперёк дороги: тапок, перчатка или сковородка.</summary>
    public sealed class Pendulum : Obst
    {
        readonly Transform _arm; float _t; const float Len = 4.5f, Piv = 5.5f; static readonly Mesh[] M = new Mesh[3];
        public Pendulum(Round g, LevelItem i) : base(g, i, "pendulum")
        {
            var m = new MeshB(); var navy = Palette.Hex(0x22315F); for (int s = -1; s <= 1; s += 2) m.Cyl(new Vector3(s * (Track.W + 0.45f), -2, 0), new Vector3(s * (Track.W + 0.45f), Piv + 0.2f, 0), 0.15f, 0.13f, 0.04f, navy, 10); m.Cyl(new Vector3(-Track.W - 0.6f, Piv, 0), new Vector3(Track.W + 0.6f, Piv, 0), 0.11f, 0.11f, 0.03f, navy, 10); Kit.Obj("gantry", T, m.ToMesh("gantry"), Kit.Clay); _arm = Kit.Obj("arm", T, Arm(i.N), Kit.Clay, new Vector3(0, Piv, 0)).transform; _t = i.Phase;
        }
        static Mesh Arm(int k)
        {
            if (M[k]) return M[k]; var m = new MeshB(); m.Cyl(new Vector3(0, -Len + 0.9f, 0), Vector3.zero, 0.05f, 0.05f, 0.01f, Palette.Hex(0x3C4A6E), 8); var c = new Vector3(0, -Len, 0);
            if (k == 0) { m.At(c + new Vector3(0, 0.1f, 0), Quaternion.Euler(0, 0, 0)); m.Box(new Vector3(0, 0, 0), new Vector3(0.24f, 1.7f, 0.82f), 0.11f, Palette.Hex(0xFF8A3D), 3); m.Box(new Vector3(-0.09f, 0, 0), new Vector3(0.12f, 1.62f, 0.76f), 0.05f, Palette.Hex(0x7A3B12)); m.At(c + new Vector3(0.16f, -0.28f, 0), Quaternion.Euler(0, 0, 0)).Ball(Vector3.zero, new Vector3(0.30f, 0.40f, 0.46f), Palette.Hex(0x2F7BF2), 14); m.Reset(); }
            else if (k == 1) { m.Ball(c, new Vector3(0.66f, 0.72f, 0.60f), RedView.Red, 16); m.Ball(c + new Vector3(0.1f, 0.05f, -0.52f), new Vector3(0.24f, 0.36f, 0.22f), RedView.Red, 10); m.Cyl(c + new Vector3(0, 0.55f, 0), c + new Vector3(0, 1.0f, 0), 0.42f, 0.38f, 0.05f, Color.white, 14); }
            else { m.At(c, Quaternion.Euler(0, 0, 90)); m.Lathe(Vector3.zero, new[] { new Vector2(0, -0.08f), new Vector2(0.72f, -0.08f), new Vector2(0.86f, 0.14f), new Vector2(0.86f, 0.14f), new Vector2(0.78f, 0.14f), new Vector2(0.68f, 0), new Vector2(0, 0) }, Palette.Hex(0x2B3354), 22); m.Reset(); m.Cyl(c + new Vector3(0, 0.75f, 0), c + new Vector3(0, 1.7f, 0), 0.09f, 0.07f, 0.03f, Palette.Hex(0x8A5A34), 8); }
            return M[k] = m.ToMesh("arm" + k);
        }
        protected override void Run(float dt)
        {
            _t += dt; float a = 50 * Mathf.Sin(_t * 2.15f); _arm.localRotation = Quaternion.Euler(0, 0, a); var p = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad) * Len, Piv - Mathf.Cos(a * Mathf.Deg2Rad) * Len); if (Near && Mathf.Abs(G.Z - I.Z) < 0.75f && Mathf.Abs(G.X - p.x) < 0.95f && p.y < G.Y + 2.1f) { Cool = 1.3f; G.Bump("pendulum", Mathf.Cos(_t * 2.15f) > 0 ? 1 : -1); }
        }
    }

    /// <summary>Ходит поперёк дороги по своим делам: корова, свинья, овца, лама, собака, лошадь, велосипед без хозяина или бабушка.</summary>
    public sealed class Crosser : Obst
    {
        static readonly string[] Names = { "cow", "pig", "sheep", "llama", "dog", "horse", "bike" }, Snd = { "moo", "moo", "moo", "moo", "bark", "moo", "ring" }; readonly Transform _m; readonly Body _b; float _t, _hop, _x; bool _said; readonly float _s;
        public Crosser(Round g, LevelItem i) : base(g, i, "crosser")
        {
            _t = i.Phase; if (i.N < 7) { _s = i.N == 4 ? 1.35f : i.N == 3 ? 0.72f : i.N == 5 ? 0.78f : 0.9f; _m = Models.Put(Names[i.N], T, Vector3.zero, 0, _s).transform; Kit.Blob(_m, 0.95f / _s); }
            else { _b = new Body(T, Palette.Hex(0xFFD3B5), 1); _b.Wear(0xD96AA7, 0x7A4FA0); Hats.Make(_b, Hat.Scarf); Kit.Obj("face", _b.HeadT, Face.Plain(1), Kit.Clay, Vector3.zero, false); _b.Play(Clip.Walk, 0, 0.8f); }
        }
        protected override void Run(float dt)
        {
            _t += dt * I.Amp; float L = Track.W - 0.9f, ph = Mathf.PingPong(_t * 2.1f, 2 * L), x = ph - L; bool right = x > _x; _x = x; float yaw = right ? 90 : -90; _hop = Mathf.MoveTowards(_hop, 0, dt * 2); float y = Mathf.Sin(_hop * Mathf.PI) * 0.9f; var tr = _b != null ? _b.tr : _m; tr.localPosition = new Vector3(x, y + (_b == null ? 0.05f * Mathf.Abs(Mathf.Sin(_t * 9)) : 0), 0); tr.localRotation = Quaternion.Slerp(tr.localRotation, Quaternion.Euler(0, yaw, _b == null ? 3.5f * Mathf.Sin(_t * 9) : 0), Ease.K(9, dt)); _b?.Tick(dt);
            if (!_said && I.Z - G.Z < 15 && G.OnRoad) { _said = true; if (G.R.Chance(0.4f)) G.Hud.Say("cross", 1); }
            if (Near && Mathf.Abs(G.Z - I.Z) < 0.75f && Mathf.Abs(G.X - x) < 1.0f && G.Y < 1.0f) { Cool = 1.4f; _hop = 1; Sfx.Play(_b != null ? "voice2" : Snd[I.N], 0.9f, 1.1f); if (I.N == 0) G.App.Give(Feat.Cow); G.Bump("cross", G.X > x ? 1 : -1); }
        }
    }

    public sealed class Pad : Obst
    {
        readonly Transform _net; float _k; static Mesh _f, _n;
        public static Mesh Frame { get { if (_f) return _f; var m = new MeshB(); m.Torus(new Vector3(0, 0.30f, 0), 1.0f, 0.11f, Palette.Hex(0xFF5C9A), 26, 8); for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); m.Cyl(d * 1.08f, d * 1.0f + Vector3.up * 0.28f, 0.05f, 0.05f, 0.01f, Palette.Hex(0x22315F), 7); } return _f = m.ToMesh("padframe"); } }
        public static Mesh Net { get { if (_n) return _n; var m = new MeshB(); m.Lathe(Vector3.zero, new[] { new Vector2(0.95f, 0), new Vector2(0, 0.02f) }, Palette.Hex(0x22315F), 26); m.Glow = 0.8f; for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++) { float z = -0.25f + k * 0.42f; m.At(new Vector3(s * 0.2f, 0.03f, z), Quaternion.Euler(0, s * -45, 0)).Box(Vector3.zero, new Vector3(0.13f, 0.02f, 0.62f), 0.005f, Palette.Hex(0xFFE14A)); } m.Reset(); return _n = m.ToMesh("padnet"); } }
        public Pad(Round g, LevelItem i) : base(g, i, "pad") { T.localPosition = new Vector3(i.X, 0, i.Z); Kit.Obj("frame", T, Frame, Kit.Clay); _net = Kit.Obj("net", T, Net, Kit.Clay, new Vector3(0, 0.28f, 0)).transform; }
        protected override void Run(float dt)
        {
            _k = Mathf.MoveTowards(_k, 0, dt * 2.2f); _net.localPosition = new Vector3(0, 0.28f - 0.24f * Mathf.Sin(_k * 14) * _k, 0); if (Near && G.Y < 0.5f && G.Vy <= 0 && Mathf.Abs(G.Z - I.Z) < 0.9f && Mathf.Abs(G.X - I.X) < 1.15f) { Cool = 0.7f; _k = 1; G.Launch(G.Plan.Gravity * LevelGenerator.PadAir * 0.5f, true); }
        }
    }

    /// <summary>Три двери с ответами. Правильны все.</summary>
    public sealed class QuizGate : Obst
    {
        readonly Transform[] _d = new Transform[3]; bool _done, _said; readonly Quiz.Q _q; int _pick; float _t; const float DW = Track.W * 2 / 3;
        public QuizGate(Round g, LevelItem i) : base(g, i, "quiz")
        {
            _q = Quiz.All[i.N % Quiz.All.Length]; var m = new MeshB(); var navy = Palette.Hex(0x22315F); for (int k = 0; k < 4; k++) m.Cyl(new Vector3(-Track.W + k * DW, 0, 0), new Vector3(-Track.W + k * DW, 2.9f, 0), 0.12f, 0.12f, 0.04f, navy, 10); m.Box(new Vector3(0, 3.55f, 0), new Vector3(Track.W * 2 + 0.5f, 1.35f, 0.24f), 0.12f, Palette.Hex(0x9B5CFF)); m.Box(new Vector3(0, 3.55f, -0.05f), new Vector3(Track.W * 2 + 0.2f, 1.08f, 0.22f), 0.10f, Palette.Hex(0x6E2BE0)); m.Glow = 1; for (int k = 0; k < 13; k++) for (int s = -1; s <= 1; s += 2) m.Ball(new Vector3((k - 6) * 0.6f, 3.55f + s * 0.61f, -0.15f), 0.055f, k % 2 == 0 ? Palette.Hex(0xFFE14A) : Color.white, 6); Kit.Obj("frame", T, m.ToMesh("quiz"), Kit.Clay);
            new Label(T, _q.Ask, new Vector3(0, 3.55f, -0.22f), 0.74f, Color.white, Palette.Hex(0x3A0F8C), 0.34f, false, 3, 6.6f); var cols = new[] { Palette.Hex(0xF2465A), Palette.Hex(0xFFB62E), Palette.Hex(0x35D07F) };
            for (int k = 0; k < 3; k++) { var o = new GameObject("door").transform; o.SetParent(T, false); o.localPosition = new Vector3(-Track.W + (k + 0.5f) * DW, 0, 0); _d[k] = o; var b = new MeshB(); var c = cols[k]; b.Box(new Vector3(0, 1.42f, 0), new Vector3(DW - 0.28f, 2.7f, 0.10f), 0.05f, c); b.Ball(new Vector3(DW * 0.33f, 1.15f, -0.10f), 0.09f, Color.white, 8); Kit.Obj("d", o, b.ToMesh("door"), Kit.Clay); new Label(o, _q.A[(k + (int)i.Phase) % 3], new Vector3(0, 1.75f, -0.10f), 0.52f, Color.white, Color.Lerp(c, Color.black, 0.45f), 0.36f, false, 3, DW - 0.45f); }
        }
        protected override void Run(float dt)
        {
            if (_done) { _t += dt; if (_t < 0.5f) T.localScale = new Vector3(1, Mathf.Max(0.02f, 1 - Ease.InOut(Mathf.Min(1, _t * 3.5f))), 1); return; } /* складывается, чтобы вывеска не ехала по субтитрам */ if (G.Z < I.Z - 0.2f || !G.OnRoad || G.Z > I.Z + 6) return; _done = true; _pick = Mathf.Clamp((int)((G.X + Track.W) / DW), 0, 2); _d[_pick].gameObject.SetActive(false); Fx.Shards(T.position + _d[_pick].localPosition + Vector3.up * 1.5f, 2, 2.4f, Palette.Hex(0xFFE14A), 24); int pw = G.St.AddPower(0.2f, 2); Fx.Text(G.Hero.HeadPos + Vector3.up, Loc.T("ВЕРНО! ", "RIGHT! ") + "+" + pw, Color.white, 1, 1); Fx.Confetti(G.Hero.HeadPos, 34, 7); Sfx.Play("win", 0.55f, 1.15f); G.Hud.Say("quiz_ok", 2); G.Hero.Punch(4); G.Hero.Feel(Mood.Happy); Haptics.Medium(); G.App.Give(Feat.Quiz);
        }
    }

    /// <summary>Гигантская мамалыга катится сзади ребром. Остановился — раскатало.</summary>
    public sealed class Boulder : Obst
    {
        static Mesh _m; readonly Transform _w; float _z, _x, _a, _y, _vy; int _st; float _r = 0; protected override float Behind => 46; const float R = 1.55f;
        public Boulder(Round g, LevelItem i) : base(g, i, "boulder") { if (!_m) { var m = new MeshB(); Dish.Loaf(m, new Vector3(0, -0.55f, 0), R, 1.1f, 8, 0, 0.03f, 5); m.Fix = true; m.Fix = false; _m = m.ToMesh("boulder"); } _w = Kit.Obj("wheel", T, _m, Kit.Clay).transform; _w.gameObject.SetActive(false); }
        protected override void Run(float dt)
        {
            if (_st == 0) { if (G.Z > I.Z && G.OnRoad) { _st = 1; _z = G.Z - 9.5f; _x = G.X; _y = 6; _w.gameObject.SetActive(true); G.Hud.Say("boulder", 3); Sfx.Play("alarm", 0.4f); G.App.Cam.Shake(0.5f); G.Hero.Feel(Mood.Shock, 3); } return; } if (_st == 3) return;
            _r += dt; _vy -= 26 * dt; _y += _vy * dt; if (_y < 0 && (_st == 1 || Mathf.Abs(_x) < Track.W)) { if (_vy < -4) { G.App.Cam.Shake(0.35f); Sfx.Play("thud", 0.7f, 0.7f); Fx.Dust(new Vector3(_x, 0, _z), 8, 3); } _y = 0; _vy = -_vy * 0.25f; }
            float sp = _st == 1 ? Mathf.Min(LevelGenerator.Speed * (G.Plan.Law == Law.Late ? 1.19f : 1) * 1.02f + Mathf.Max(0, G.Z - _z - 9) * 1.5f, 16) : 12; _z += sp * dt; _a += sp * dt / R * Mathf.Rad2Deg; if (_st == 1) _x = Mathf.MoveTowards(_x, G.X, 2.6f * dt); else _x += (_x >= 0 ? 5 : -5) * dt; if (_st == 1 && (G.Z > I.Z + I.Len || !G.OnRoad && G.State != Mode.Run)) { _st = 2; G.AddCoins(5); G.Hud.Say("mission_ok", 1); }
            _w.SetPositionAndRotation(new Vector3(_x, _y + R, _z), Quaternion.Euler(_a, 0, 0) * Quaternion.Euler(0, 0, 90)); if (_r % 0.4f < dt) Sfx.Play("roll", 0.35f, 0.8f); if (_st == 1 && G.OnRoad && _z > G.Z - 1.2f && Mathf.Abs(_x - G.X) < 1.1f && G.Y < 1.6f) { _st = 2; G.Flatten(); } if (_r > 9) { _st = 3; _w.gameObject.SetActive(false); }
        }
    }

    public sealed class Scooter : Obst
    {
        static Mesh _m; bool _done; readonly Transform _s;
        public static Mesh Model { get { if (_m) return _m; var m = new MeshB(); var g = Palette.Hex(0x57E08A); var k = Palette.Hex(0x1B2440); m.Box(new Vector3(0, 0.16f, 0), new Vector3(0.26f, 0.07f, 1.0f), 0.03f, g); for (int s = -1; s <= 1; s += 2) m.Cyl(new Vector3(-0.05f, 0.13f, s * 0.58f), new Vector3(0.05f, 0.13f, s * 0.58f), 0.13f, 0.13f, 0.03f, k, 14); m.Cyl(new Vector3(0, 0.18f, 0.54f), new Vector3(0, 1.08f, 0.40f), 0.035f, 0.035f, 0.01f, k, 8); m.Cyl(new Vector3(-0.30f, 1.08f, 0.40f), new Vector3(0.30f, 1.08f, 0.40f), 0.028f, 0.028f, 0.01f, k, 8); m.Glow = 1; m.Ball(new Vector3(0, 0.90f, 0.48f), 0.06f, Palette.Hex(0xFFF0B0), 8); return _m = m.ToMesh("scooter"); } }
        public Scooter(Round g, LevelItem i) : base(g, i, "scooter") { T.localPosition = new Vector3(i.X, 0, i.Z); _s = Kit.Obj("s", T, Model, Kit.Clay).transform; var m = new MeshB(); m.Torus(new Vector3(0, 0.04f, 0), 1.0f, 0.06f, Palette.Hex(0x57E08A), 26, 6); Kit.Obj("ring", T, m.ToMesh("ring"), Kit.Clay); }
        protected override void Run(float dt) { if (_done) return; _s.localPosition = new Vector3(0, 0.25f + 0.12f * Mathf.Sin(Clock.Now * 5), 0); _s.localRotation = Quaternion.Euler(0, Clock.Now * 120, 0); if (Near && Mathf.Abs(G.Z - I.Z) < 1 && Mathf.Abs(G.X - I.X) < 1.5f && G.Y < 1.4f) { _done = true; T.gameObject.SetActive(false); G.Ride(3.4f); } }
    }

    public sealed class Puddle : Obst
    {
        static Mesh _m; public Puddle(Round g, LevelItem i) : base(g, i, "puddle") { T.localPosition = new Vector3(i.X, 0, i.Z); if (!_m) { var m = new MeshB(); var c = Palette.Hex(0x3FB6F5); c.a = 0.72f; m.V.Clear(); const int n = 26; m.V.Add(new Vector3(0, 0.02f, 0)); m.N.Add(Vector3.up); m.C.Add(Palette.Hex(0xBDEBFF, 0.8f)); m.U.Add(Vector2.zero); for (int k = 0; k <= n; k++) { float a = k * 2 * Mathf.PI / n, r = 1.25f + 0.22f * Mathf.Sin(a * 3 + 1) + 0.12f * Mathf.Sin(a * 5); m.V.Add(new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r * 0.85f)); m.N.Add(Vector3.up); m.C.Add(c); m.U.Add(Vector2.zero); } for (int k = 0; k < n; k++) { m.T.Add(0); m.T.Add(k + 2); m.T.Add(k + 1); } _m = m.ToMesh("puddle"); } Kit.Obj("p", T, _m, Kit.Flat, Vector3.zero, false); }
        protected override void Run(float dt) { if (Near && G.Y < 0.1f && Mathf.Abs(G.Z - I.Z) < 0.9f && Mathf.Abs(G.X - I.X) < 1.25f) { Cool = 2; G.Slip(); } }
    }

    public sealed class DiscoFloor : Obst
    {
        readonly MeshRenderer[] _t = new MeshRenderer[3]; readonly MaterialPropertyBlock _b = new MaterialPropertyBlock(); bool _done; static readonly Color[] C = { Palette.Hex(0xFF4FA0), Palette.Hex(0x35D0FF), Palette.Hex(0xFFE14A), Palette.Hex(0x8CF26B), Palette.Hex(0xB07CFF) }; readonly Transform _ball;
        public DiscoFloor(Round g, LevelItem i) : base(g, i, "disco")
        {
            float s = Track.W * 2 / 5; int nz = Mathf.RoundToInt(i.Len / s); for (int k = 0; k < 3; k++) { var m = new MeshB(); m.Glow = 0.9f; for (int a = 0; a < 5; a++) for (int b = 0; b < nz; b++) if ((a + b * 2) % 3 == k) m.Box(new Vector3(-Track.W + (a + 0.5f) * s, 0.02f, (b + 0.5f) * s), new Vector3(s - 0.08f, 0.05f, s - 0.08f), 0.02f, Color.white, 1); _t[k] = Kit.Obj("tiles", T, m.ToMesh("tiles"), Kit.Clay).GetComponent<MeshRenderer>(); }
            var q = new MeshB(); q.Cyl(new Vector3(0, 1.0f, 0), new Vector3(0, 6, 0), 0.02f, 0.02f, 0.004f, Palette.Hex(0x22315F), 5); q.Glow = 0.35f; for (int a = 0; a < 9; a++) for (int b = 0; b < 16; b++) { float la = (a - 4) * 20 * Mathf.Deg2Rad, lo = b * 22.5f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(lo) * Mathf.Cos(la), Mathf.Sin(la), Mathf.Sin(lo) * Mathf.Cos(la)); q.At(d * 0.95f, Quaternion.LookRotation(d)).Box(Vector3.zero, new Vector3(0.34f * Mathf.Cos(la) + 0.02f, 0.30f, 0.04f), 0, (a * 5 + b * 3) % 4 == 0 ? Color.white : (a + b) % 3 == 0 ? Palette.Hex(0x8FD6FF) : Palette.Hex(0xC9D6EA)); } _ball = Kit.Obj("ball", T, q.ToMesh("discoball"), Kit.Clay, new Vector3(Track.W + 2.0f, 3.2f, i.Len * 0.5f)).transform;
        }
        protected override void Run(float dt) { int bt = (int)Sfx.BeatTime; for (int k = 0; k < 3; k++) { _b.SetColor("_Color", C[(k + bt * 2) % 5]); _t[k].SetPropertyBlock(_b); } _ball.localRotation = Quaternion.Euler(0, Clock.Now * 70, 0); if (!_done && G.OnRoad && G.Z > I.Z && G.Z < I.Z + I.Len && G.Y < 0.4f) { _done = true; G.StartDance(6.4f); } }
    }

    /// <summary>Стена посылок: пробегаешь насквозь, коробки летят во все стороны.</summary>
    public sealed class Wall : Obst
    {
        static readonly Mesh[] M = new Mesh[3]; static Mesh _one; bool _done; readonly GameObject _go; readonly List<Transform> _fly = new List<Transform>(); readonly List<Vector3> _v = new List<Vector3>(); float _t;
        public static Mesh One { get { if (_one) return _one; var m = new MeshB(); m.Box(Vector3.zero, new Vector3(0.86f, 0.72f, 0.80f), 0.04f, Palette.Hex(0xD9B98C)); m.Box(new Vector3(0, 0, 0), new Vector3(0.16f, 0.73f, 0.81f), 0.01f, Palette.Hex(0xC39B66)); return _one = m.ToMesh("parcel"); } }
        public Wall(Round g, LevelItem i) : base(g, i, "wall")
        {
            int n = Mathf.Clamp(i.N, 1, 2); if (!M[n]) { var m = new MeshB(); for (int r = 0; r < n + 1; r++) for (int k = 0; k < 8; k++) { if (r > 0 && (k + r) % 5 == 0) continue; float a = (k * 7 + r * 13) % 5 - 2; var c = (k + r) % 3 == 0 ? Palette.Hex(0xE6CBA0) : Palette.Hex(0xD9B98C); m.At(new Vector3(-3.24f + k * 0.925f + (r % 2) * 0.12f, 0.37f + r * 0.73f, 0), Quaternion.Euler(0, a * 4, 0)); m.Box(Vector3.zero, new Vector3(0.86f, 0.72f, 0.80f), 0.04f, c, 1); m.Box(Vector3.zero, new Vector3(0.16f, 0.73f, 0.81f), 0.01f, Palette.Hex(0xC39B66), 1); m.Box(new Vector3(0.26f, -0.15f, -0.405f), new Vector3(0.22f, 0.20f, 0.01f), 0, Color.white, 1); } M[n] = m.ToMesh("wall"); } _go = Kit.Obj("w", T, M[n], Kit.Clay);
        }
        protected override void Run(float dt)
        {
            if (!_done) { if (!G.OnRoad || G.Z < I.Z - 0.7f || G.Z > I.Z + 2 || G.Y > 0.6f + 0.73f * I.N) return; _done = true; _go.SetActive(false); for (int k = 0; k < 11; k++) { var p = new Vector3(-3.4f + k * 0.68f, 0.4f + (k % 3) * 0.7f, I.Z); _fly.Add(Kit.Obj("box", G.Root, One, Kit.Clay, p).transform); float near = Mathf.Clamp01(1 - Mathf.Abs(p.x - G.X) / 3.5f); _v.Add(new Vector3((p.x - G.X) * Fx.R(1, 3), Fx.R(3, 7) + 5 * near, Fx.R(3, 7) + 11 * near)); } G.Hero.Punch(-4); G.Hero.Feel(Mood.Angry); G.App.Cam.Shake(0.55f); G.App.Cam.Punch(4); Sfx.Play("crack", 0.9f); Sfx.Play("punch", 0.7f); Haptics.Heavy(); Fx.Dust(new Vector3(G.X, 0, I.Z), 12, 5); G.Hud.Say("wall", 1); G.AddCoins(2); G.Slow(0.35f); return; }
            _t += dt; if (_t > 2.5f) { if (_fly.Count > 0) { foreach (var f in _fly) Object.Destroy(f.gameObject); _fly.Clear(); } return; } for (int k = 0; k < _fly.Count; k++) { var v = _v[k]; v.y -= 24 * dt; var p = _fly[k].position + v * dt; if (p.y < 0.36f && Mathf.Abs(p.x) < Track.W && v.y < 0) { p.y = 0.36f; v.y *= -0.35f; v.x *= 0.7f; v.z *= 0.7f; } _v[k] = v; _fly[k].position = p; _fly[k].Rotate(new Vector3(v.z, 0, -v.x) * (28 * dt), UnityEngine.Space.World); }
        }
    }

    /// <summary>Огромный футбольный мяч: пинаешь — сносит красных.</summary>
    public sealed class Ball : Obst
    {
        static Mesh _m; readonly Transform _b; Vector3 _v; float _t; int _hits; const float R = 1.05f; protected override float Behind => 60;
        public static Mesh Model { get { if (_m) return _m; var m = new MeshB(); m.Ball(Vector3.zero, 1, Color.white, 24); var k = Palette.Hex(0x1B2440); float g = 1.618f; for (int s = -1; s <= 1; s += 2) for (int q = -1; q <= 1; q += 2) foreach (var d0 in new[] { new Vector3(0, s, q * g), new Vector3(s, q * g, 0), new Vector3(q * g, 0, s) }) { var d = d0.normalized; m.At(d * 0.955f, Quaternion.FromToRotation(Vector3.up, d)).Cyl(Vector3.zero, new Vector3(0, 0.06f, 0), 0.32f, 0.29f, 0.02f, k, 5); } m.Reset(); return _m = m.ToMesh("football"); } }
        public Ball(Round g, LevelItem i) : base(g, i, "ball") { _b = Kit.Obj("b", T, Model, Kit.Clay, new Vector3(i.X, R, 0)).transform; _b.localScale = Vector3.one * R; Kit.Blob(T, 0.01f).SetActive(false); }
        protected override void Run(float dt)
        {
            var p = _b.position; if (G.OnRoad && Mathf.Abs(p.z - G.Z) < R + 0.4f && Mathf.Abs(p.x - G.X) < R + 0.35f && G.Y < 1.6f && Cool <= 0 && p.y > -1) { Cool = 0.35f; _v = new Vector3(Mathf.Clamp((p.x - G.X) * 3.2f, -3, 3), 4.5f, 19); G.Hero.Play(Clip.Kick, 0.05f, 1, true); G.KickT = 0.3f; Sfx.Play("boing", 0.9f, 0.7f); Haptics.Medium(); G.App.Cam.Punch(4); if (_hits++ == 0) G.Hud.Say("ball", 2); }
            _v.y -= 24 * dt; p += _v * dt; bool road = Mathf.Abs(p.x) < Track.W && !G.Plan.InGap(p.z, -0.2f); if (road && p.y < R) { p.y = R; _v.y = -_v.y * 0.45f; _v.x *= 1 - 0.6f * dt; _v.z *= 1 - 0.55f * dt; } if (road && Mathf.Abs(p.x) > Track.W - 0.9f) { p.x = Mathf.Sign(p.x) * (Track.W - 0.9f); _v.x *= -0.6f; }
            if (p.y < Track.GY + R) { p.y = Track.GY + R; _v *= 0.6f; _v.y = 0; } _b.position = p; _b.Rotate(new Vector3(_v.z, 0, -_v.x) * (57.3f * dt / R), UnityEngine.Space.World); if (_v.z > 5) foreach (var r in G.Reds) if (!r.Done && !r.Item.Boss && Mathf.Abs(r.Pos.z - p.z) < 1.2f && Mathf.Abs(r.Pos.x - p.x) < 1.35f) G.Knock(r, 0.7f);
        }
    }
}
