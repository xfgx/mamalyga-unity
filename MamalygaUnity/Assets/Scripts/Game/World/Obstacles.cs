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
            string id = i.Kind == ItemKind.Pendulum ? new[] { "pendulum_slipper", "pendulum_glove", "pendulum_pan" }[Mathf.Clamp(i.N, 0, 2)] : i.Kind == ItemKind.Pad ? "trampoline" : i.Kind == ItemKind.Quiz ? "quiz" : i.Kind == ItemKind.Boulder ? "boulder" : i.Kind == ItemKind.Scooter && i.N == 0 ? "scooter" : i.Kind == ItemKind.Puddle ? "puddle" : i.Kind == ItemKind.Disco ? "disco" : i.Kind == ItemKind.Wall ? "parcel_wall" : i.Kind == ItemKind.Ball ? "football" : "";
            if (id == "") return New(g, i); Slots.Begin(id); var o = New(g, i); Slots.End(id, new Vector3(0, 0, i.Z), stretch: i.Kind == ItemKind.Disco ? i.Len / 8.88f : 1); return o;
        }
        static Obst New(Round g, LevelItem i)
        {
            switch (i.Kind) { case ItemKind.Pendulum: return new Pendulum(g, i); case ItemKind.Cross: return new Crosser(g, i); case ItemKind.Pad: return new Pad(g, i); case ItemKind.Quiz: return new QuizGate(g, i); case ItemKind.Boulder: return new Boulder(g, i); case ItemKind.Scooter: return new Scooter(g, i); case ItemKind.Puddle: return new Puddle(g, i); case ItemKind.Disco: return new DiscoFloor(g, i); case ItemKind.Wall: return new Wall(g, i); case ItemKind.Ball: return new Ball(g, i); case ItemKind.Traffic: return new Traffic(g, i); case ItemKind.Watch: return new Watch(g, i); case ItemKind.Fly: return new Fly(g, i); case ItemKind.Beam: return new Beam(g, i); case ItemKind.Belt: return new Belt(g, i); case ItemKind.Drop: return new Drop(g, i); case ItemKind.Chief: return new Chief(g, i); } return null;
        }
    }

    /// <summary>Качается поперёк дороги: тапок, перчатка или сковородка.</summary>
    public sealed class Pendulum : Obst
    {
        readonly Transform _arm; float _t; const float Len = 4.5f, Piv = 5.5f;
        public Pendulum(Round g, LevelItem i) : base(g, i, "pendulum")
        {
            Kit.Obj("gantry", T, Toys.Gantry(Track.W + 0.45f, Piv), Kit.Clay); _arm = Kit.Obj("arm", T, Toys.Swing(i.N, Len), Kit.Clay, new Vector3(0, Piv, 0)).transform; _t = i.Phase;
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
            else { _b = new Body(T, Palette.Hex(0xFFD3B5), 1); if (!_b.Costume("baba")) _b.Wear(0xD96AA7, 0x7A4FA0); Hats.Own(_b, Hat.Scarf, "baba"); Kit.Obj("face", _b.HeadT, Face.Plain(1), Kit.Clay, Vector3.zero, false); _b.Play(Clip.Walk, 0, 0.8f); }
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
        readonly Transform _net; float _k;
        public static Mesh Frame => Toys.TrampFrame(); public static Mesh Net => Toys.TrampNet();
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
            _q = Quiz.All[i.N % Quiz.All.Length]; Kit.Obj("frame", T, Toys.QuizSet(Track.W, DW), Kit.Clay);
            new Label(T, _q.Ask, new Vector3(0, 3.55f, -0.22f), 0.74f, Color.white, Palette.Hex(0x3A0F8C), 0.34f, false, 3, 6.6f); var cols = new[] { Palette.Hex(0xC9404C), Palette.Hex(0xD9962B), Palette.Hex(0x3E9A5F) };
            for (int k = 0; k < 3; k++) { var o = new GameObject("door").transform; o.SetParent(T, false); o.localPosition = new Vector3(-Track.W + (k + 0.5f) * DW, 0, 0); _d[k] = o; var c = cols[k]; Kit.Obj("d", o, Toys.QuizDoor(k, DW), Kit.Clay); new Label(o, _q.A[(k + (int)i.Phase) % 3], new Vector3(0, 1.75f, -0.10f), 0.52f, Color.white, Color.Lerp(c, Color.black, 0.45f), 0.36f, false, 3, DW - 0.45f); }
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
            if (_st == 0) { if (G.Z > I.Z && G.OnRoad) { _st = 1; _z = G.Z - 26; _x = G.X; _y = 1.5f; _w.gameObject.SetActive(true); G.Hud.Say("boulder", 3); Sfx.Play("alarm", 0.4f); G.App.Cam.Shake(0.5f); G.Hero.Feel(Mood.Shock, 3); } return; } if (_st == 3) return;
            if (_st == 1) G.Chase = true; _r += dt; _vy -= 26 * dt; _y += _vy * dt; if (_y < 0 && (_st == 1 || Mathf.Abs(_x) < Track.W)) { if (_vy < -4) { G.App.Cam.Shake(0.35f); Sfx.Play("thud", 0.7f, 0.7f); Fx.Dust(new Vector3(_x, 0, _z), 8, 3); } _y = 0; _vy = -_vy * 0.25f; }
            float sp = _st == 1 ? Mathf.Min(LevelGenerator.Speed * (G.Plan.Law == Law.Late ? 1.19f : 1) * 1.02f + Mathf.Max(0, G.Z - _z - 6.6f) * 1.7f, 27) : 12; _z += sp * dt; _a += sp * dt / R * Mathf.Rad2Deg; if (_st == 1) _x = Mathf.MoveTowards(_x, G.X, 2.6f * dt); else _x += (_x >= 0 ? 5 : -5) * dt; if (_st == 1 && (G.Z > I.Z + I.Len || !G.OnRoad && G.State != Mode.Run)) { _st = 2; G.AddCoins(5); G.Hud.Say("mission_ok", 1); }
            _w.SetPositionAndRotation(new Vector3(_x, _y + R, _z), Quaternion.Euler(_a, 0, 0) * Quaternion.Euler(0, 0, 90)); if (_r % 0.4f < dt) Sfx.Play("roll", 0.35f, 0.8f); if (_st == 1 && G.OnRoad && _z > G.Z - 1.2f && Mathf.Abs(_x - G.X) < 1.1f && G.Y < 1.6f) { _st = 2; G.Flatten(); } if (_r > 9) { _st = 3; _w.gameObject.SetActive(false); }
        }
    }

    public sealed class Scooter : Obst
    {
        bool _done; readonly Transform _s; public static Mesh Model => Toys.Scooter();
        public Scooter(Round g, LevelItem i) : base(g, i, "scooter") { T.localPosition = new Vector3(i.X, 0, i.Z); _s = i.N == 0 ? Kit.Obj("s", T, Model, Kit.Clay).transform : Round.Mount(i.N, T).transform; var m = new MeshB(); m.Glow = 0.5f; m.Torus(new Vector3(0, 0.02f, 0), 0.95f, 0.035f, Palette.Hex(0x7BE0A0), 30, 6); Kit.Obj("ring", T, m.ToMesh("ring"), Kit.Clay); }
        protected override void Run(float dt) { if (_done) return; _s.localPosition = new Vector3(0, I.N == 0 ? 0.25f + 0.12f * Mathf.Sin(Clock.Now * 5) : 0.1f * Mathf.Abs(Mathf.Sin(Clock.Now * 6)), 0); _s.localRotation = Quaternion.Euler(0, I.N == 0 ? Clock.Now * 120 : 14 * Mathf.Sin(Clock.Now * 3), 0); if (Near && Mathf.Abs(G.Z - I.Z) < 1 && Mathf.Abs(G.X - I.X) < 1.5f && G.Y < 1.4f) { _done = true; T.gameObject.SetActive(false); G.Ride(I.N == 0 ? 3.4f : 3.0f, I.N); } }
    }

    public sealed class Puddle : Obst
    {
        static Mesh _m; public Puddle(Round g, LevelItem i) : base(g, i, "puddle") { T.localPosition = new Vector3(i.X, 0, i.Z); if (!_m) { var m = new MeshB(); var c = Palette.Hex(0x5E86A0); c.a = 0.55f; m.V.Clear(); const int n = 26; m.V.Add(new Vector3(0, 0.02f, 0)); m.N.Add(Vector3.up); m.C.Add(Palette.Hex(0xBFE0F2, 0.80f)); m.U.Add(Vector2.zero); for (int k = 0; k <= n; k++) { float a = k * 2 * Mathf.PI / n, r = 1.25f + 0.22f * Mathf.Sin(a * 3 + 1) + 0.12f * Mathf.Sin(a * 5); m.V.Add(new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r * 0.85f)); m.N.Add(Vector3.up); m.C.Add(c); m.U.Add(Vector2.zero); } for (int k = 0; k < n; k++) { m.T.Add(0); m.T.Add(k + 2); m.T.Add(k + 1); } _m = m.ToMesh("puddle"); } Kit.Obj("p", T, _m, Kit.Flat, Vector3.zero, false); }
        protected override void Run(float dt) { if (Near && G.Y < 0.1f && Mathf.Abs(G.Z - I.Z) < 0.9f && Mathf.Abs(G.X - I.X) < 1.25f) { Cool = 2; G.Slip(); } }
    }

    public sealed class DiscoFloor : Obst
    {
        readonly MeshRenderer[] _t = new MeshRenderer[3]; readonly MaterialPropertyBlock _b = new MaterialPropertyBlock(); bool _done; static readonly Color[] C = { Palette.Hex(0xFF4FA0), Palette.Hex(0x35D0FF), Palette.Hex(0xFFE14A), Palette.Hex(0x8CF26B), Palette.Hex(0xB07CFF) }; readonly Transform _ball;
        public DiscoFloor(Round g, LevelItem i) : base(g, i, "disco")
        {
            float s = Track.W * 2 / 5; int nz = Mathf.RoundToInt(i.Len / s); for (int k = 0; k < 3; k++) { var m = new MeshB(); m.Glow = 0.9f; for (int a = 0; a < 5; a++) for (int b = 0; b < nz; b++) if ((a + b * 2) % 3 == k) m.Box(new Vector3(-Track.W + (a + 0.5f) * s, 0.035f, (b + 0.5f) * s), new Vector3(s - 0.12f, 0.05f, s - 0.12f), 0.02f, Color.white, 1); _t[k] = Kit.Obj("tiles", T, m.ToMesh("tiles"), Kit.Clay).GetComponent<MeshRenderer>(); }
            Kit.Obj("base", T, Toys.DiscoBase(Track.W, i.Len), Kit.Clay); _ball = Kit.Obj("ball", T, Toys.DiscoBall(), Kit.Clay, new Vector3(Track.W + 2.0f, 3.2f, i.Len * 0.5f)).transform;
        }
        protected override void Run(float dt) { int bt = (int)Sfx.BeatTime; for (int k = 0; k < 3; k++) { _b.SetColor("_Color", C[(k + bt * 2) % 5]); _t[k].SetPropertyBlock(_b); } _ball.localRotation = Quaternion.Euler(0, Clock.Now * 70, 0); if (!_done && G.OnRoad && G.Z > I.Z && G.Z < I.Z + I.Len && G.Y < 0.4f) { _done = true; G.StartDance(6.4f); } }
    }

    /// <summary>Стена посылок: пробегаешь насквозь, коробки летят во все стороны.</summary>
    public sealed class Wall : Obst
    {
        static readonly Mesh[] M = new Mesh[3]; static Mesh _one; bool _done; readonly GameObject _go; readonly List<Transform> _fly = new List<Transform>(); readonly List<Vector3> _v = new List<Vector3>(); float _t;
        public static Mesh One { get { if (_one) return _one; var m = new MeshB(); Bits.Parcel(m, Vector3.zero, new Vector3(0.86f, 0.72f, 0.80f), 0, 4); return _one = m.ToMesh("parcel"); } }
        public Wall(Round g, LevelItem i) : base(g, i, "wall")
        {
            int n = Mathf.Clamp(i.N, 1, 2); if (!M[n]) { var m = new MeshB(); for (int r = 0; r < n + 1; r++) for (int k = 0; k < 8; k++) { if (r > 0 && (k + r) % 5 == 0) continue; float a = (k * 7 + r * 13) % 5 - 2; Bits.Parcel(m, new Vector3(-3.24f + k * 0.925f + (r % 2) * 0.12f, 0.37f + r * 0.73f, 0), new Vector3(0.86f, 0.72f, 0.80f), a * 4, k * 3 + r * 11); } M[n] = m.ToMesh("wall"); } _go = Kit.Obj("w", T, M[n], Kit.Clay);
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
        readonly Transform _b; Vector3 _v; float _t; int _hits; const float R = 1.05f; protected override float Behind => 60;
        public static Mesh Model => Toys.Football();
        public Ball(Round g, LevelItem i) : base(g, i, "ball") { _b = Kit.Obj("b", T, Model, Kit.Clay, new Vector3(i.X, R, 0)).transform; _b.localScale = Vector3.one * R; Kit.Blob(T, 0.01f).SetActive(false); }
        protected override void Run(float dt)
        {
            var p = _b.position; if (G.OnRoad && Mathf.Abs(p.z - G.Z) < R + 0.4f && Mathf.Abs(p.x - G.X) < R + 0.35f && G.Y < 1.6f && Cool <= 0 && p.y > -1) { Cool = 0.35f; _v = new Vector3(Mathf.Clamp((p.x - G.X) * 3.2f, -3, 3), 4.5f, 19); G.Hero.Play(Clip.Kick, 0.05f, 1, true); G.KickT = 0.3f; Sfx.Play("boing", 0.9f, 0.7f); Haptics.Medium(); G.App.Cam.Punch(4); if (_hits++ == 0) G.Hud.Say("ball", 2); }
            _v.y -= 24 * dt; p += _v * dt; bool road = Mathf.Abs(p.x) < Track.W && !G.Plan.InGap(p.z, -0.2f); if (road && p.y < R) { p.y = R; _v.y = -_v.y * 0.45f; _v.x *= 1 - 0.6f * dt; _v.z *= 1 - 0.55f * dt; } if (road && Mathf.Abs(p.x) > Track.W - 0.9f) { p.x = Mathf.Sign(p.x) * (Track.W - 0.9f); _v.x *= -0.6f; }
            if (p.y < Track.GY + R) { p.y = Track.GY + R; _v *= 0.6f; _v.y = 0; } _b.position = p; _b.Rotate(new Vector3(_v.z, 0, -_v.x) * (57.3f * dt / R), UnityEngine.Space.World); if (_v.z > 5) foreach (var r in G.Reds) if (!r.Done && !r.Item.Boss && Mathf.Abs(r.Pos.z - p.z) < 1.2f && Mathf.Abs(r.Pos.x - p.x) < 1.35f) G.Knock(r, 0.7f);
        }
    }
}
