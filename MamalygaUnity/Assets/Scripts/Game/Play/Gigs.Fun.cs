using System.Collections;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Что сделал бы на этом месте хороший игрок: по этим подсказкам играет автотест.</summary>
    public enum Act { None, Tap, Swipe }

    /// <summary>Места-аттракционы: у каждого своя механика, свои камеры и свой рекорд.</summary>
    public abstract class FunGig : Gig
    {
        protected FunGig(Round g, LevelItem e) : base(g, e) { }
        /// <summary>Ход автотеста: где тапнуть или куда смахнуть, в пикселях.</summary>
        public virtual Act Bot(out Vector2 at) { at = Vector2.zero; return Act.None; }
        /// <summary>Что показать на снимке автотеста прямо сейчас.</summary>
        public string Scene = "";

        /// <summary>Отметка «это я уже умею»: подсказки места живут под своим номером.</summary>
        protected int Lesson => 9 + (int)E.Gig;
        protected void Teach(Gesture g) { G.Hud.PlaceOff(); G.Hud.Gest(g, Lesson); }
        protected void Learned(float k = 0.5f) { G.App.Learn(Lesson, k); G.Hud.Gest(Gesture.None); }
        protected Transform Model(string id, Transform parent, Vector3 at, float yaw = 0, float k = 1, bool shadows = true) { var o = Kit.Obj(id, parent, Slots.Has(id) ? Slots.Solo(id) : Wall.One, Kit.Clay, at, shadows).transform; o.localRotation = Quaternion.Euler(0, yaw, 0); o.localScale = new Vector3(k, k, k); return o; }
        protected Transform Group(string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(Root, false); t.localPosition = at; return t; }
        /// <summary>Наград столько, сколько наиграл, и рекорд, если он побит.</summary>
        protected void Pay(int score, string shown, float power, int coins, Vector3 at)
        {
            bool rec = G.App.Record(E.Gig, score, out bool first); if (rec && !first) coins += 10; G.AddCoins(coins); int pw = G.St.AddPower(power, 3); string head = shown == "" ? "" : shown + "\n"; if (rec && !first) head += Loc.T("НОВЫЙ РЕКОРД!", "NEW RECORD!") + "\n";
            Fx.Text(at, head + "+" + pw + " 💪  +" + coins * G.CoinWorth + " " + Loc.Mama, Ui.Gold, 0.62f, 2.0f); Fx.Confetti(H.HeadPos, rec ? 70 : 40, 6, 1.2f); Sfx.Play("win", 0.7f, rec ? 1.12f : 1); Haptics.Medium();
        }
        /// <summary>Зрители: пацаны вдоль дорожки.</summary>
        protected Body Fan(int i, float x, float z, float yaw) { var b = Round.MakeLad(Root, i, 1.05f); b.tr.position = W(x, 0, z); b.tr.rotation = Quaternion.Euler(0, yaw, 0); b.Play(i % 2 == 0 ? Clip.Cheer : Clip.Wave, 0); b.Time = i * 0.7f; Fans.Add(b); return b; }
        protected readonly List<Body> Fans = new List<Body>();
        public override void Tick() { base.Tick(); if (Near) foreach (var f in Fans) if (f.go.activeInHierarchy) f.Tick(Clock.Dt); }
        protected static Vector2 Px(Cam c, Vector3 w) { var p = c.C.WorldToScreenPoint(w); return new Vector2(p.x, p.y); }
        /// <summary>Что из целей ближе всего к касанию; −1 — мимо всех.</summary>
        protected int Nearest(IList<Transform> t, float reach, Vector3 up = default) { int k = -1; float best = Screen.width * reach; for (int i = 0; i < t.Count; i++) { if (!t[i] || !t[i].gameObject.activeSelf) continue; float d = (Px(C, t[i].position + up) - Touch1.Pos).magnitude; if (d < best) { best = d; k = i; } } return k; }
        protected IEnumerator Wait(float sec) { float t = 0; while (t < sec) { t += Clock.Dt; yield return null; } }
    }

    // ===================================================================== кран: строим башню из всего, что подвезли
    public sealed class CraneGig : FunGig
    {
        protected override string Sign => "🏗"; protected override string Name => Loc.T("КРАН", "THE CRANE"); protected override string About => Loc.T("техника безопасности ушла на обед", "safety is out for lunch"); protected override float SignY => 6;
        sealed class Load { public Transform tr; public float Wd, Ht, X, Pop; }
        static readonly (string id, float k, float yaw, float w, float h)[] Things = { ("container", 0.62f, 0, 1.78f, 0.98f), ("parcel_a", 1.35f, 0, 1.30f, 0.97f), ("crate", 1.6f, 0, 1.42f, 0.90f), ("cow", 0.78f, 90, 1.55f, 0.92f), ("mamalyga_big", 0.62f, 0, 1.60f, 0.45f), ("parcel_b", 1.7f, 0, 1.20f, 0.86f), ("car", 0.56f, 90, 1.70f, 0.54f), ("brick_pallet", 0.95f, 0, 1.19f, 1.08f), ("pig", 0.95f, 90, 1.45f, 0.74f), ("haystack", 0.52f, 0, 1.30f, 1.05f), ("bench", 1.0f, 0, 1.45f, 0.50f) };
        const int Goal = 10; const float Rope = 3.1f; readonly List<Load> _stack = new List<Load>(); readonly List<int> _order = new List<int>(); Load _cur; readonly Transform _rope, _hook, _box; float _t, _pivot, _angle, _top; int _miss; bool _hang;
        float Floor => 0.34f; public override Vector3 Out => W(0, 0, -4.2f); public override bool At(float x, float z) => Mathf.Abs(x - O.x) < 2.4f && z > O.z - 3.4f && z < O.z + 1;

        public CraneGig(Round g, LevelItem e) : base(g, e)
        {
            var m = new MeshB(); Slots.Put(m, "crane", W(0.4f, 0, 9.2f), 90); m.Mat(Tx.Concrete); m.Box(W(0, 0.17f, 0.6f), new Vector3(3.0f, 0.34f, 2.2f), 0.04f, G.Track.Q(0xC9CDD2), 1); m.Mat(Tx.Paint); for (int i = 0; i < 10; i++) m.Box(W(-1.35f + i * 0.3f, 0.26f, -0.51f), new Vector3(0.15f, 0.16f, 0.02f), 0, G.Track.Q(i % 2 == 0 ? 0xFFC62E : 0x2B3038)); m.Mat(Tx.None);
            Slots.Put(m, "cement_mixer", W(-E.Side * 3.6f, 0, 3.6f), 30); Slots.Put(m, "brick_pallet", W(E.Side * 3.7f, 0, 2.2f), 12); Slots.Put(m, "sand_pile", W(-E.Side * 3.9f, 0, 6.4f), 60, 0.8f); Slots.Put(m, "container", W(E.Side * 3.9f, 0, 5.4f), 80); for (int s = -1; s <= 1; s += 2) Slots.Put(m, "road_cone", W(s * 2.2f, 0, -1.2f), 0, 0.8f); Kit.Obj("site", Root, m.ToMesh("site"), Kit.Clay);
            var r = new MeshB(); r.Cyl(Vector3.zero, Vector3.down, 0.035f, 0.035f, 0.004f, Palette.Hex(0x2B3038), 6); _rope = Kit.Obj("rope", Root, r.ToMesh("rope"), Kit.Clay, Vector3.zero, false).transform; var k = new MeshB(); k.Mat(Tx.Paint); k.Box(new Vector3(0, 0.14f, 0), new Vector3(0.26f, 0.26f, 0.2f), 0.04f, Palette.Hex(0xFFC62E)); k.Torus(new Vector3(0, -0.06f, 0), 0.09f, 0.03f, Palette.Hex(0x3E464F), 12, 6); _hook = Kit.Obj("hook", Root, k.ToMesh("hook"), Kit.Clay).transform;
            var b = new MeshB(); b.Mat(Tx.Paint); b.Box(Vector3.zero, new Vector3(0.34f, 0.12f, 0.22f), 0.03f, Palette.Hex(0xFFC62E)); b.Ball(new Vector3(-0.08f, 0.07f, 0), 0.035f, Palette.Hex(0xE0313C), 8); b.Ball(new Vector3(0.08f, 0.07f, 0), 0.035f, Palette.Hex(0x35C977), 8); b.Cyl(new Vector3(0.14f, 0.05f, 0.08f), new Vector3(0.14f, 0.42f, 0.08f), 0.008f, 0.006f, 0.001f, Palette.Hex(0x2B3038), 5); _box = Kit.Obj("remote", Root, b.ToMesh("remote"), Kit.Clay).transform; _box.gameObject.SetActive(false);
            for (int i = 1; i < Things.Length; i++) _order.Add(i); g.R.Shuffle(_order); _order.Insert(0, 0); Solid(0, 0.6f, 1.6f, 1.2f); Hang(0, 6.4f); Fan(1, 3.0f * E.Side, 0.2f, -120 * E.Side);
        }
        Load Make(int k) { var d = Things[k % Things.Length]; var t = Group("load", Vector3.zero); if (Slots.Has(d.id)) { Model(d.id, t, Vector3.zero, d.yaw, d.k); return new Load { tr = t, Wd = d.w, Ht = d.h }; } Kit.Obj("m", t, Wall.One, Kit.Clay, new Vector3(0, 0.36f, 0)); return new Load { tr = t, Wd = 0.86f, Ht = 0.72f }; }
        void Hang(float angle, float pivot) { _angle = angle; var a = W(0, pivot + 3.5f, 0.6f); var h = W(Mathf.Sin(angle) * Rope, pivot - Mathf.Cos(angle) * Rope, 0.6f); var d = h - a; _rope.position = a; _rope.rotation = Quaternion.FromToRotation(Vector3.down, d.normalized); _rope.localScale = new Vector3(1, d.magnitude, 1); _hook.position = h; _hook.rotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg * 0.5f); if (_cur != null && _hang) { _cur.tr.position = h - Vector3.up * (_cur.Ht + 0.12f); _cur.tr.rotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg * 0.35f); } }
        float Sway(int i) => 0.0032f * i * i * Mathf.Sin(_t * 1.9f);
        /// <summary>Башня покачивается: чем выше, тем страшнее.</summary>
        void Pose(float dt) { _t += dt; float y = Floor; for (int i = 0; i < _stack.Count; i++) { var l = _stack[i]; l.Pop = Mathf.MoveTowards(l.Pop, 0, dt * 3.2f); float q = 0.16f * l.Pop * Mathf.Sin(l.Pop * 16); l.tr.position = W(l.X + Sway(i), y, 0.6f); l.tr.localScale = new Vector3(1 + q, 1 - q, 1 + q); l.tr.rotation = Quaternion.Euler(0, 0, -Sway(i) * 7); y += l.Ht; } _top = y; Moves.Hold(H, _box.position, 0.18f); H.LookTilt = -Mathf.Min(26, _stack.Count * 2.6f); }
        void View(float dt) { _pivot = Mathf.Lerp(_pivot, _top + Rope + 2.35f, Ease.K(3.5f, dt)); float far = 8.4f + 0.18f * _stack.Count; C.Set(W(0.75f, _top + 2.1f, 0.6f - far), W(0.08f, _top + 1.0f, 0.6f), 54, 4); }

        public override IEnumerator Play()
        {
            Playing = true; yield return Arrive(-1.55f, -1.5f, 7.8f, 5.2f); yield return Face(H, 24); H.Scale = Mathf.Min(H.Scale, 1.2f); H.Play(Clip.Stand, 0.15f); _box.gameObject.SetActive(true); _box.position = H.tr.position + H.tr.forward * 0.42f + Vector3.up * (1.02f * H.Scale); _box.rotation = Quaternion.Euler(18, 24, 0); G.Hud.Say("crane_in", 3); _top = Floor; _pivot = _top + Rope + 2.4f; C.Shot(W(-3.0f, 7.2f, -8.6f), W(0.2f, 6.4f, 0.6f), W(0.75f, 2.5f, -7.8f), W(0.08f, 1.5f, 0.6f), 58, 54, 1.25f); yield return 1.0f; int perfect = 0;
            for (int n = 0; _stack.Count < Goal && _miss < 3; n++)
            {
                _cur = Make(_order[n % _order.Count]); _hang = true; float t = 0, w = 1.65f + 0.11f * _stack.Count, ph = n % 2 == 0 ? 0 : Mathf.PI; Scene = "swing"; if (n < 2) Teach(Gesture.Tap); G.Hud.Chip("🏗 " + _stack.Count + "/" + Goal);
                while (true) { float dt = Clock.Dt; t += dt; Pose(dt); View(dt); float grow = Mathf.Min(1, t * 1.6f); Hang(0.62f * grow * Mathf.Sin(t * w + ph), _pivot + 3.5f * (1 - Ease.Out(t * 1.8f))); if (t > 0.55f && Touch1.Down) break; yield return null; }
                _hang = false; Learned(0.34f); Sfx.Play("pop", 0.7f, 0.8f); Haptics.Light(); float y = _cur.tr.position.y - O.y, x = _cur.tr.position.x - O.x, v = 0; int last = _stack.Count - 1; var turn = _cur.tr.rotation;
                while (y > _top) { float dt = Clock.Dt; Pose(dt); View(dt); t += dt; Hang(0.5f * Mathf.Sin(t * w + ph), _pivot); v += 24 * dt; y -= v * dt; turn = Quaternion.Slerp(turn, Quaternion.identity, Ease.K(12, dt)); _cur.tr.SetPositionAndRotation(W(x, Mathf.Max(y, _top), 0.6f), turn); yield return null; }
                float at = last < 0 ? 0 : _stack[last].X + Sway(last), off = x - at, lim = last < 0 ? 1.2f : _stack[last].Wd * 0.5f + 0.04f; var hit = W(x, _top, 0.6f);
                if (Mathf.Abs(off) < lim)
                {
                    bool even = last >= 0 && Mathf.Abs(off) < 0.15f; _cur.X = even ? _stack[last].X : last < 0 ? x : _stack[last].X + off; _cur.Pop = 1; _stack.Add(_cur); _cur = null; Fx.Dust(hit, 10, 3.4f); Sfx.Play("thud", 0.9f, 0.9f + 0.03f * _stack.Count); C.Shake(0.4f); Haptics.Medium(); H.Feel(Mood.Happy, 1); foreach (var f in Fans) f.Play(Clip.Cheer, 0.1f, 1, true);
                    if (even) { perfect++; Clock.Slow(0.4f, 0.22f); Fx.Text(hit + new Vector3(0, 0.9f, -1), Loc.T("РОВНО!", "PERFECT!"), Ui.Gold, 0.8f, 0.8f); Fx.Spark(hit, 18, Ui.Gold, 6, 0.13f); Sfx.Play("good", 0.8f, 1 + 0.06f * perfect); G.AddCoins(2); } else if (_stack.Count % 3 == 0) G.Hud.Say("crane_ok", 2); G.Hud.Chip("🏗 " + _stack.Count + "/" + Goal); Scene = _stack.Count >= 3 ? "tower" : "";
                }
                else
                {
                    _miss++; var l = _cur; _cur = null; float s = Mathf.Sign(off), vx = s * 2.2f, vy = 1.5f, a = 0; Sfx.Play("bad", 0.7f); G.Hud.Say("crane_bad", 3); H.Feel(Mood.Shock, 1.4f); C.Shake(0.5f); Haptics.Heavy(); var p = hit; while (p.y > O.y + 0.1f) { float dt = Clock.Dt; Pose(dt); View(dt); vy -= 24 * dt; p += new Vector3(vx, vy, -1.2f) * dt; a -= s * 260 * dt; l.tr.SetPositionAndRotation(p, Quaternion.Euler(0, 0, a)); yield return null; } Fx.Dust(p, 16, 5); Fx.Shards(p + Vector3.up * 0.5f, 1.4f, 1, Palette.Hex(0xD9A86A), 12); Sfx.Play("crack", 0.9f); if (l.tr) Object.Destroy(l.tr.gameObject); G.Hud.Chip("🏗 " + _stack.Count + "/" + Goal + "  " + new string('×', _miss));
                }
            }
            Scene = "end"; G.Hud.Chip(null); G.Hud.Gest(Gesture.None); _box.gameObject.SetActive(false); H.Release(); H.LookTilt = 0; H.Play(_stack.Count >= 5 ? Clip.Cheer : Clip.Sad, 0.15f); int c = _stack.Count; if (c == Goal) { G.App.Give(Feat.Builder); G.Hud.Big(Loc.T("СДАНО!", "BUILT!"), Ui.Gold); } G.Hud.Say(c >= 5 ? "crane_end" : "miss", 3);
            Pay(c, c + " " + Loc.T("из ", "of ") + Goal, 0.05f * c, 4 + c * 2, H.HeadPos + new Vector3(0.7f, 0.9f, 0)); C.Shot(W(2.6f, 0.9f, -6.4f), W(-0.2f, _top * 0.45f, 0.4f), W(1.4f, 1.4f, -8.8f - _top * 0.35f), W(-0.2f, _top * 0.55f, 0.4f), 60, 58, 2.0f); float q = 0; while (q < 2.0f) { q += Clock.Dt; _t += Clock.Dt; H.Release(); float y = Floor; for (int i = 0; i < _stack.Count; i++) { _stack[i].tr.position = W(_stack[i].X + Sway(i), y, 0.6f); y += _stack[i].Ht; } yield return null; }
        }
        public override Act Bot(out Vector2 at) { at = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f); if (_cur == null || !_hang) return Act.None; float to = _stack.Count == 0 ? 0 : _stack[_stack.Count - 1].X; return Mathf.Abs(Mathf.Sin(_angle) * Rope - to) < 0.13f + 0.07f * (_stack.Count % 3) ? Act.Tap : Act.None; }
    }

    // ===================================================================== скачки: корова скачет сама, твоё дело — барьеры
    public sealed class RaceGig : FunGig
    {
        protected override string Sign => "🐄"; protected override string Name => Loc.T("СКАЧКИ", "THE DERBY"); protected override string About => Loc.T("ставки принимаем кукурузой", "we take bets in corn"); protected override float SignY => 6;
        sealed class Rider { public Transform Beast; public Body B; public float X, Z, V, Y, Vy, Boost, Stun, Seat, Ph; public int Row; public bool Jumped, Done; public string Snd; }
        static readonly (string id, float k, float seat, string snd)[] Beasts = { ("cow", 1.05f, 0.72f, "moo"), ("pig", 1.25f, 0.55f, "moo"), ("llama", 0.92f, 0.66f, "moo"), ("horse", 0.88f, 0.74f, "moo") };
        const float Start = 8.0f, End = -14.5f; static readonly float[] Rows = { 3.6f, -0.9f, -5.3f, -9.8f }; readonly Rider[] _r = new Rider[4]; readonly Transform[,] _bar = new Transform[4, 4]; bool _go; int _clean;
        public override Vector3 Out => W(0, 0, -16.5f); public override bool At(float x, float z) => Mathf.Abs(x - O.x) < 2.6f && z > O.z - 3.2f && z < O.z + 3;

        public RaceGig(Round g, LevelItem e) : base(g, e)
        {
            var m = new MeshB(); G.Track.Lane(m, O.x - 3.2f, O.x + 3.2f, O.y + 0.045f, O.z - 0.2f, O.z + 10.5f); Slots.Put(m, "circus_tent", W(0, 0, 13.2f), 0, 1.15f); foreach (var s in new[] { -1, 1 }) { Slots.Put(m, "haystack", W(s * 4.2f, 0, 9.4f), s * 40, 0.8f); for (int i = 0; i < 4; i++) Slots.Put(m, "picket_fence", W(s * 3.45f, 0, 7.2f - i * 2.6f), 90, 1); }
            m.Mat(Tx.None); for (int i = 0; i < 2; i++) for (int k = 0; k < 14; k++) for (int j = 0; j < 2; j++) if (i == 0 || (k + j) % 2 == 0) m.Quad(W(-2.8f + k * 0.4f, 0.07f, (i == 0 ? Start - 1.4f : End) + j * 0.2f), W(-2.8f + k * 0.4f, 0.07f, (i == 0 ? Start - 1.4f : End) + 0.2f + j * 0.2f), W(-2.4f + k * 0.4f, 0.07f, (i == 0 ? Start - 1.4f : End) + 0.2f + j * 0.2f), W(-2.4f + k * 0.4f, 0.07f, (i == 0 ? Start - 1.4f : End) + j * 0.2f), Color.white);
            m.Mat(Tx.Paint); for (int s = -1; s <= 1; s += 2) { m.Cyl(W(s * 3.1f, 0, End), W(s * 3.1f, 3.9f, End), 0.07f, 0.06f, 0.01f, Palette.Hex(0xE9EDF2), 9); m.Ball(W(s * 3.1f, 3.95f, End), 0.12f, Palette.Hex(0xFFC62E), 9); } m.Mat(Tx.Cloth); m.Box(W(0, 3.35f, End), new Vector3(6.1f, 0.95f, 0.06f), 0.02f, Palette.Hex(0xD63A48), 1); m.Mat(Tx.None); Kit.Obj("derby", Root, m.ToMesh("derby"), Kit.ClaySee);
            for (int s = -1; s <= 1; s += 2) { var l = new Label(Root, Loc.T("ФИНИШ", "FINISH"), W(0, 3.35f, End + s * 0.05f), 0.78f, Color.white, Palette.Hex(0x8E1B28), 0.12f, false, 2); if (s > 0) l.tr.rotation = Quaternion.Euler(0, 180, 0); }
            var h = new MeshB(); h.Mat(Tx.Paint); for (int s = -1; s <= 1; s += 2) { h.Box(new Vector3(s * 0.56f, 0.30f, 0), new Vector3(0.07f, 0.60f, 0.07f), 0.01f, Color.white, 1); h.Box(new Vector3(s * 0.56f, 0.03f, 0), new Vector3(0.09f, 0.05f, 0.42f), 0.01f, Palette.Hex(0x3E464F), 1); } for (int i = 0; i < 6; i++) for (int y = 0; y < 2; y++) h.Box(new Vector3(-0.47f + i * 0.187f, 0.30f + y * 0.24f, 0), new Vector3(0.185f, 0.09f, 0.045f), 0, (i + y) % 2 == 0 ? Palette.Hex(0xE0313C) : Color.white); var hm = h.ToMesh("hurdle");
            for (int r = 0; r < 4; r++) for (int i = 0; i < 4; i++) _bar[r, i] = Kit.Obj("hurdle", Root, hm, Kit.Clay, W(Lane(i), 0.05f, Rows[r])).transform;
            for (int i = 0; i < 4; i++) { var d = Beasts[i]; var q = _r[i] = new Rider { X = Lane(i), Z = Start, Seat = d.seat, Snd = d.snd, Ph = i * 1.3f }; q.Beast = Models.Put(d.id, Root, W(q.X, 0, q.Z), 180, d.k).transform; Kit.Blob(q.Beast, 0.8f); if (i != Me) q.B = Round.MakeLad(Root, i, 0.95f); Set(q); }
            Fan(3, 4.0f * E.Side, -3, -90 * E.Side); Fan(4, 4.0f * E.Side, -7.4f, -90 * E.Side); Fan(5, 4.0f * E.Side, -11.5f, -90 * E.Side); Solid(0, 13, 3.4f, 3);
        }
        int Me => 2 - (E.Side > 0 ? 0 : 1); float Lane(int i) => -2.1f + i * 1.4f;
        void Set(Rider q) { float run = q.V > 0.2f ? 1 : 0, b = Mathf.Sin(Clock.Now * 12 + q.Ph); var p = W(q.X, q.Y + run * 0.10f * Mathf.Abs(b), q.Z); q.Beast.position = p; float pitch = q.Y > 0.02f ? Mathf.Clamp(-q.Vy * 5, -20, 20) : run * 6 * b; q.Beast.rotation = Quaternion.Euler(pitch, 180, q.Stun > 0 ? 9 * Mathf.Sin(Clock.Now * 34) : 0); if (q.B == null || q == _r[Me] && !_go) return; q.B.tr.SetPositionAndRotation(p + new Vector3(0, q.Seat, 0.12f), Quaternion.Euler(pitch * 0.5f, 180, 0)); }
        public override void Tick() { base.Tick(); if (Near && !Playing) foreach (var q in _r) { Set(q); if (q.B != null) { q.B.Play(Clip.Sit); q.B.Tick(Clock.Dt); } } }

        public override IEnumerator Play()
        {
            Playing = true; H.Scale = Mathf.Min(H.Scale, 1.05f); var me = _r[Me]; yield return Arrive(0, -1.4f, 8.6f, 2.4f); var seq = new Seq(); C.Shot(W(-1.8f, 1.6f, 1.0f), W(0.2f, 1.2f, 7), W(1.2f, 1.9f, 2.0f), W(0.3f, 1.3f, 8), 56, 52, 1.6f); seq.Start(Go(me.X, 6.0f, 7.4f)); G.Hud.Say("race_in", 3); while (seq.Busy) { seq.Tick(); Riders(0, false); yield return null; }
            float t = 0; var a = H.tr.position; H.Play(Clip.Tuck, 0.08f); Sfx.Play("jump"); while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.5f); H.tr.SetPositionAndRotation(Vector3.Lerp(a, W(me.X, me.Seat, me.Z + 0.12f), t) + Vector3.up * (4 * 1.1f * t * (1 - t)), Quaternion.Euler(0, 180 * t, 0)); Riders(0, false); yield return null; } H.Play(Clip.Sit, 0.12f, 1, false, false); H.Punch(4); me.B = H; Sfx.Play("moo", 0.8f);
            // старт: проезд мимо лиц
            Scene = "start"; C.Shot(W(-2.6f, 1.35f, 4.4f), W(-1.4f, 1.55f, 8.2f), W(2.4f, 1.55f, 4.7f), W(1.0f, 1.6f, 8.2f), 50, 48, 2.1f); for (int n = 3; n > 0; n--) { G.Hud.Big(n.ToString(), Color.white); Sfx.Play("beep", 0.6f, 0.8f); Haptics.Light(); t = 0; while (t < 0.62f) { t += Clock.Dt; Riders(0, false); yield return null; } }
            G.Hud.Big(Loc.T("ПОШЛИ!", "GO!"), Ui.Gold); Sfx.Play("horn", 0.8f); Sfx.Play("whistle", 0.6f); _go = true; for (int i = 0; i < 4; i++) _r[i].V = 3; Teach(Gesture.Tap); C.Set(W(me.X * 0.35f - E.Side * 1.9f, 2.6f, me.Z + 7.2f), W(me.X * 0.7f, 0.95f, me.Z - 3.2f), 57, 6); C.Snap(); /* склейка: иначе камера летит сквозь головы */ t = 0; bool cut = false, tape = false; float time = 0;
            while (!me.Done || t < 0.7f)
            {
                float dt = Clock.Dt; time += me.Done ? 0 : dt; if (Touch1.Down && me.Y <= 0.01f && me.Stun <= 0 && !me.Done) { me.Vy = 5.3f; me.Y = 0.02f; me.Jumped = true; Sfx.Play("jump", 0.8f); Haptics.Light(); Learned(0.25f); H.Punch(-3); } Riders(dt, true); foreach (var f in Fans) { f.Play(Clip.Cheer, 0.1f); f.tr.rotation = Quaternion.LookRotation(new Vector3(W(me.X, 0, 0).x - f.tr.position.x, 0, O.z + me.Z - f.tr.position.z + 0.01f)); }
                if (me.Done) { t += dt; if (!tape) { tape = true; Clock.Slow(0.3f, 0.9f); Fx.Confetti(W(0, 3, End), 60, 7, 3); Sfx.Play("whoosh", 0.8f, 0.6f); Haptics.Heavy(); } } Scene = me.Row >= 1 && !cut ? "race" : cut ? "finish" : "start";
                if (me.Z < End + 3.4f) { if (!cut) { cut = true; C.Shot(W(-1.8f, 0.55f, End - 4.8f), W(0.3f, 1.4f, End + 3), W(-1.1f, 0.8f, End - 5.6f), W(0.2f, 1.5f, End), 58, 54, 1.2f); } }
                else C.Set(W(me.X * 0.35f - E.Side * 1.9f, 3.1f, me.Z + 6.0f), W(me.X * 0.7f, 0.95f, me.Z - 3.2f), 57, 6); yield return null;
            }
            int place = 1; foreach (var q in _r) if (q != me && q.Z < me.Z - 0.02f) place++; G.Hud.Gest(Gesture.None); _go = false; me.V = 0; H.Play(place == 1 ? Clip.Cheer : place < 4 ? Clip.Salute : Clip.Sad, 0.2f); H.tr.position += Vector3.up * 0.1f; G.Hud.Say(place == 1 ? "race_win" : "race_lose", 3); if (place == 1) G.App.Give(Feat.Cowboy); Scene = "end";
            string s = place + Loc.T("-е место  ", place == 1 ? "st place  " : place == 2 ? "nd place  " : place == 3 ? "rd place  " : "th place  ") + time.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); Pay(Mathf.Max(0, 6000 - Mathf.RoundToInt(time * 100)), s, place == 1 ? 0.45f : place == 2 ? 0.3f : 0.2f, (place == 1 ? 14 : place == 2 ? 9 : 5) + _clean * 2, H.HeadPos + Vector3.up * 0.8f); { var hp = H.tr.position; float hh = H.HeadPos.y - O.y, back = 3.4f + hh; C.Shot(hp + new Vector3(-1.7f, 0.3f, -back), hp + Vector3.up * (hh * 0.34f), hp + new Vector3(-0.7f, 0.6f, -back - 0.5f), hp + Vector3.up * (hh * 0.38f), 54, 51, 1.7f); } t = 0; while (t < 1.7f) { t += Clock.Dt; Riders(Clock.Dt, true); yield return null; } _go = false;
        }
        void Riders(float dt, bool run)
        {
            foreach (var q in _r)
            {
                bool hero = q == _r[Me]; if (run && dt > 0)
                {
                    q.Boost = Mathf.MoveTowards(q.Boost, 0, dt * 1.5f); q.Stun -= dt; float want = q.Done ? 0 : q.Stun > 0 ? 1.1f : (hero ? 4.75f : 4.62f + 0.12f * Mathf.Sin(q.Ph * 7)) + q.Boost; q.V = Mathf.MoveTowards(q.V, want, dt * (q.Done ? 3 : 14)); q.Z -= q.V * dt; if (q.Y > 0) { q.Vy -= 17 * dt; q.Y = Mathf.Max(0, q.Y + q.Vy * dt); if (q.Y <= 0) { q.Vy = 0; Fx.Dust(W(q.X, 0, q.Z), 6, 2.6f); if (hero) Sfx.Play("thud", 0.4f, 1.1f); } }
                    if (q.Row < 4)
                    {
                        float d = q.Z - Rows[q.Row]; if (!hero && !q.Jumped && d < 1.35f) { q.Jumped = true; if (G.R.Chance(0.74f)) { q.Vy = 5.3f; q.Y = 0.02f; } }
                        if (d <= 0) { var b = _bar[q.Row, Mathf.RoundToInt((q.X + 2.1f) / 1.4f)]; bool ok = q.Y > 0.34f; if (ok) { q.Boost = hero ? 1.55f : 0.7f; if (hero) { _clean++; Fx.Text(H.HeadPos + Vector3.up * 0.7f, _clean > 1 ? Loc.T("ЧИСТО ×", "CLEAN ×") + _clean : Loc.T("ЧИСТО!", "CLEAN!"), Ui.Gold, 0.7f, 0.7f); Sfx.Play("good", 0.7f, 0.9f + 0.1f * _clean); G.AddCoins(1); } } else { q.Stun = 0.55f; Fly(b); if (hero) { C.Shake(0.6f); Haptics.Heavy(); G.Hud.Say("race_hit", 2); H.Feel(Mood.Shock, 1); H.Punch(5); } Sfx.Play("crack", hero ? 0.9f : 0.3f); Sfx.Play(q.Snd, hero ? 0.8f : 0.3f, 1.2f); } q.Row++; q.Jumped = false; }
                    }
                    if (!q.Done && q.Z < End) q.Done = true;
                }
                Set(q); if (q.B == null) continue; if (!hero) { q.B.Play(q.V > 0.3f ? Clip.Ride : Clip.Sit, 0.15f); q.B.Tick(Clock.Dt); } else if (_go) H.Play(q.V > 0.3f && !q.Done ? Clip.Ride : Clip.Sit, 0.15f);
            }
        }
        /// <summary>Барьер улетел вместе с репутацией.</summary>
        void Fly(Transform b) { var p = b.position; float s = G.R.Sign; Tween.Go(0.7f, k => { if (!b) return; b.position = p + new Vector3(s * 1.4f * k, 4 * 1.1f * k * (1 - k), -2.6f * k); b.rotation = Quaternion.Euler(-320 * k, 60 * k * s, 90 * k); }); }
        public override Act Bot(out Vector2 at) { at = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f); var q = _r[Me]; if (!_go || q.Done || q.Row > 3 || q.Y > 0) return Act.None; float d = q.Z - Rows[q.Row]; return d < 1.55f && d > 0.4f ? Act.Tap : Act.None; }
        public override IEnumerator Leave() { H.tr.position = Out; return base.Leave(); }
    }

    // ===================================================================== пенальти: на воротах бабушка
    public sealed class PenaltyGig : FunGig
    {
        protected override string Sign => "⚽"; protected override string Name => Loc.T("ПЕНАЛЬТИ", "PENALTIES"); protected override string About => Loc.T("на воротах бабушка. ей не жаль", "grandma is in goal. no mercy"); protected override float SignY => 5.4f;
        const float Gz = 4.2f, Bz = -2.6f, Hw = 2.45f, Hh = 2.35f; readonly Body _baba; readonly Transform _ball, _net, _cow; float _gx, _cx; bool _aim; int _shot; Vector2 _want;
        public override bool At(float x, float z) => Mathf.Abs(x - O.x) < 2.4f && z > O.z - 5.2f && z < O.z; public override Vector3 Out => W(0, 0, -5.4f);

        public PenaltyGig(Round g, LevelItem e) : base(g, e)
        {
            var m = new MeshB(); m.Mat(Tx.Grass); Bits.Floor(m, O.x - 5.2f, O.x + 5.2f, O.y + 0.05f, O.z - 6, O.z + 8.5f, G.Track.Q(0x8FCB5E)); m.Mat(Tx.None); void Ln(float x0, float x1, float z0, float z1) => m.Quad(W(x0, 0.075f, z0), W(x0, 0.075f, z1), W(x1, 0.075f, z1), W(x1, 0.075f, z0), G.Track.Q(0xF6F9F4)); Ln(-4.6f, 4.6f, Gz - 0.05f, Gz + 0.05f); Ln(-3.5f, 3.5f, 0.6f, 0.7f); Ln(-3.5f, -3.4f, 0.6f, Gz); Ln(3.4f, 3.5f, 0.6f, Gz); m.Cyl(W(0, 0.05f, Bz), W(0, 0.08f, Bz), 0.13f, 0.13f, 0.004f, G.Track.Q(0xF6F9F4), 14);
            m.Mat(Tx.Paint); for (int s = -1; s <= 1; s += 2) { m.Cyl(W(s * Hw, 0, Gz), W(s * Hw, Hh, Gz), 0.07f, 0.07f, 0.01f, Color.white, 12); m.Cyl(W(s * Hw, 0.05f, Gz + 1.5f), W(s * Hw, Hh, Gz + 0.3f), 0.035f, 0.035f, 0.005f, Palette.Hex(0xC9D2DC), 7); } m.Cyl(W(-Hw, Hh, Gz), W(Hw, Hh, Gz), 0.07f, 0.07f, 0.01f, Color.white, 12); m.Mat(Tx.None); for (int s = -1; s <= 1; s += 2) { Slots.Put(m, "hoarding", W(s * 1.35f, 0, Gz + 3.6f), 90, 1.05f); Slots.Put(m, "bench", W(s * 4.3f, 0, 0.8f), s * -90); Slots.Put(m, "street_lamp", W(s * 4.8f, 0, Gz + 2.4f), s > 0 ? 180 : 0); } Kit.Obj("pitch", Root, m.ToMesh("pitch"), Kit.Clay);
            var n = new MeshB(); var c = Color.white; c.a = 0.55f; for (int i = 0; i <= 16; i++) { float x = Mathf.Lerp(-Hw, Hw, i / 16f); n.Quad(new Vector3(x - 0.011f, 0, 1.5f), new Vector3(x - 0.011f, Hh, 0.3f), new Vector3(x + 0.011f, Hh, 0.3f), new Vector3(x + 0.011f, 0, 1.5f), c); } for (int i = 0; i <= 8; i++) { float k = i / 8f, z = Mathf.Lerp(1.5f, 0.3f, k), y = Hh * k; n.Quad(new Vector3(-Hw, y - 0.011f, z), new Vector3(-Hw, y + 0.011f, z), new Vector3(Hw, y + 0.011f, z), new Vector3(Hw, y - 0.011f, z), c); } _net = Kit.Obj("net", Root, n.ToMesh("net"), Kit.Flat, W(0, 0, Gz), false).transform;
            _ball = Kit.Obj("football", Root, Ball.Model, Kit.Clay, W(0, 0.3f, Bz)).transform; _ball.localScale = Vector3.one * 0.26f; _baba = Baba(Root); _baba.tr.position = W(0, 0, Gz - 0.35f); _baba.tr.rotation = Quaternion.Euler(0, 180, 0); _baba.Scale = 1.08f; _baba.Play(Clip.Idle, 0); _cow = Models.Put("cow", Root, W(0, 0, Gz - 0.9f), 90, 0.95f).transform; _cow.gameObject.SetActive(false); Fan(2, -4.2f, 2.4f, 110); Fan(3, 4.2f, 2.0f, -110); Fan(4, 3.9f, 3.2f, -120);
        }
        public static Body Baba(Transform root) { var b = new Body(root, Palette.Hex(0xFFD3B5), 1); if (!b.Costume("baba")) b.Wear(0xD96AA7, 0x7A4FA0); Hats.Own(b, Hat.Scarf, "baba"); Kit.Obj("face", b.HeadT, Mamalyga.Game.Face.Plain(1), Kit.Clay, Vector3.zero, false); return b; }
        public override void Tick() { base.Tick(); if (Near) { if (!Playing) { _gx = Mathf.Sin(Clock.Now * 1.3f) * 0.8f; _baba.tr.position = W(_gx, 0, Gz - 0.35f); } _baba.Tick(Clock.Dt); } }
        void Behind(bool cut = false) => C.Shot(W(0.75f, 2.05f, -7.3f), W(0, 1.05f, Gz), W(0.45f, 1.9f, -6.9f), W(0, 1.05f, Gz), 53, 51, 4, cut, 6);

        public override IEnumerator Play()
        {
            Playing = true; H.Scale = Mathf.Min(H.Scale, 1.15f); yield return Arrive(0, -4.7f, 7.8f, 2.0f); G.Hud.Say("goal_in", 3); C.Shot(W(-1.1f, 1.3f, 1.4f), W(0, 1.35f, Gz), W(0.8f, 1.15f, 2.1f), W(0, 1.4f, Gz), 48, 44, 1.3f); _baba.Play(Clip.Bang, 0.2f); _baba.LookTilt = 6; yield return 1.2f; int goals = 0, coins = 0; const int N = 5;
            for (int i = 0; i < N; i++)
            {
                bool gold = i == N - 1, two = i == 2; _shot = i; _ball.position = W(0, 0.3f, Bz); _ball.localScale = Vector3.one * (gold ? 0.33f : 0.26f); H.tr.position = W(-0.55f, 0, Bz - 1.9f); H.tr.rotation = Quaternion.Euler(0, 14, 0); H.Play(Clip.Idle, 0.2f); _baba.Play(Clip.Idle, 0.2f); _baba.FlipX = 0; _baba.Wobble = Vector2.zero; _cow.gameObject.SetActive(two); if (two) { Sfx.Play("moo", 0.7f); G.Hud.Say("goal_cow", 3); } if (gold) G.Hud.Big(Loc.T("ЗОЛОТОЙ МЯЧ ×3", "GOLDEN BALL ×3"), Ui.Gold); Behind(i == 0); G.Hud.Chip("⚽ " + goals + "/" + N); Teach(Gesture.Up); _aim = true; Scene = i == 2 ? "cow" : i == 0 ? "aim" : ""; float t = 0, spd = 1.5f + 0.35f * i, amp = 0.55f + 0.22f * i; Vector2 d = Vector2.zero; float power = 0; bool grip = false; Vector2 s0 = Vector2.zero;
                while (true)
                {
                    t += Clock.Dt; _gx = amp * Mathf.Sin(t * spd); _baba.tr.position = W(_gx, 0.05f * Mathf.Abs(Mathf.Sin(t * 7)), Gz - 0.35f); if (two) { _cx = -1.5f * Mathf.Sin(t * 1.3f); _cow.position = W(_cx, 0, Gz - 0.9f); _cow.rotation = Quaternion.Euler(0, Mathf.Cos(t * 1.3f) < 0 ? 90 : -90, 3 * Mathf.Sin(t * 9)); } if (gold) Fx.Spark(_ball.position, 1, Ui.Gold, 2, 0.08f);
                    if (Touch1.Down) { grip = true; s0 = Touch1.Pos; } if (grip && (Touch1.Up || Touch1.Held && (Touch1.Pos - s0).magnitude > Screen.width * 0.34f)) { d = (Touch1.Pos - s0) / Screen.width; if (d.magnitude > 0.07f && d.y > 0.02f) { power = d.magnitude; break; } grip = false; } yield return null;
                }
                _aim = false; Learned(0.34f); float tx = Mathf.Clamp(d.x / Mathf.Max(0.05f, d.y) * 3.1f, -3.6f, 3.6f), ty = Mathf.Clamp(0.35f + power * 4.4f, 0.35f, 2.9f); yield return Go(-0.16f, Bz - 0.55f, 6.5f); H.Play(Clip.Kick, 0.05f, 1.3f, true); yield return Wait(0.12f); Sfx.Play("punch", 0.9f, 1.2f); Haptics.Medium(); C.Punch(4); Fx.Dust(W(0, 0, Bz), 8, 3);
                bool read = G.R.Chance(0.36f + 0.08f * i); float dive = read ? Mathf.Clamp(tx, -2.1f, 2.1f) : Mathf.Clamp(-tx * 0.7f, -2.1f, 2.1f), g0 = _gx; if (Mathf.Abs(tx) < 0.6f && !read) dive = G.R.Sign * 1.7f; float sd = Mathf.Sign(dive - g0); var a = _ball.position; var b = W(tx, ty, Gz + 0.1f); t = 0; bool caught = false, cow = false; _baba.Play(Clip.Leap, 0.1f); Clock.Slow(0.55f, 0.35f);
                C.Shot(W(1.25f, 1.75f, -3.6f), W(tx * 0.5f, 1.2f, Gz), W(tx * 0.35f + 0.55f, 1.35f, -0.6f), W(tx * 0.65f, 1.2f, Gz), 52, 46, 0.55f, false, 9); const float T = 0.52f;
                while (t < T) { t += Clock.Dt; float k = Mathf.Min(1, t / T), kd = Ease.Out((t - 0.13f) / 0.34f); _gx = Mathf.Lerp(g0, dive, Mathf.Clamp01(kd)); _baba.tr.position = W(_gx, 0.7f * Mathf.Sin(Mathf.Clamp01(kd) * Mathf.PI * 0.6f), Gz - 0.35f); _baba.Wobble = new Vector2(-sd * 62 * Mathf.Clamp01(kd), 0); _ball.position = Vector3.Lerp(a, b, k) + new Vector3(d.x * 1.6f * Mathf.Sin(k * Mathf.PI), 0.35f * Mathf.Sin(k * Mathf.PI), 0); _ball.Rotate(new Vector3(900, 200, 0) * Clock.Dt, Space.World); if (two && k > 0.8f && Mathf.Abs(_ball.position.x - O.x - _cx) < 1.15f && ty < 1.25f) { cow = true; break; } yield return null; }
                bool wide = !cow && (Mathf.Abs(tx) > Hw - 0.12f || ty > Hh - 0.1f); caught = cow || !wide && Mathf.Abs(_gx - tx) < 0.78f && ty < 2.15f; var at = _ball.position;
                if (wide) { G.Hud.Say("goal_wide", 3); H.Feel(Mood.Sad, 1.4f); t = 0; while (t < 0.6f) { t += Clock.Dt; _ball.position = at + new Vector3(tx * 0.9f, 1.4f, 9) * t; yield return null; } Sfx.Play("crack", 0.8f, 1.2f); H.Play(Clip.Sad, 0.15f); }
                else if (caught) { if (cow) { Sfx.Play("moo", 1, 1.3f); _cow.rotation *= Quaternion.Euler(0, 0, 14); } else _baba.Play(Clip.Cheer, 0.12f); Sfx.Play("thud", 0.9f); Sfx.Play("bad", 0.5f); C.Shake(0.4f); G.Hud.Say(cow ? "goal_cow" : "goal_save", 3); Fx.Spark(at, 14, Color.white, 5); H.Play(Clip.Sad, 0.15f); t = 0; while (t < 0.7f) { t += Clock.Dt; float k = t / 0.7f; _ball.position = Vector3.Lerp(at, W(tx * 0.5f, 0.3f, 0.6f), k) + Vector3.up * (0.7f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 1.5f))); if (!cow) { _baba.Wobble = Vector2.Lerp(_baba.Wobble, Vector2.zero, Ease.K(10, Clock.Dt)); _baba.tr.position = W(_gx, 0, Gz - 0.35f); } yield return null; } }
                else
                {
                    goals++; int c = (gold ? 12 : 4) + (ty > 1.75f ? 2 : 0); coins += c; G.Hud.Big(gold ? Loc.T("ЗОЛОТО!", "GOLD!") : Loc.T("ГОЛ!", "GOAL!"), Ui.Gold); Sfx.Play("win", 0.7f, 1 + 0.05f * goals); Sfx.Play("whistle", 0.7f); C.Shake(0.5f); Haptics.Heavy(); Fx.Confetti(at + Vector3.up * 0.6f, gold ? 60 : 28, 6, 1); if (i % 2 == 0) G.Hud.Say("goal_ok", 3); H.Play(Clip.Cheer, 0.1f); H.Feel(Mood.Happy, 1.5f); foreach (var f in Fans) f.Play(Clip.Cheer, 0.1f, 1, true); Scene = "goal"; t = 0;
                    while (t < 0.85f) { t += Clock.Dt; float q = Mathf.Exp(-4 * t) * Mathf.Sin(t * 20); _net.localScale = new Vector3(1, 1, 1 + 0.5f * q); _ball.position = Vector3.Lerp(at, W(tx, 0.27f, Gz + 0.75f), Ease.Out(t * 2)); _baba.Wobble = Vector2.Lerp(_baba.Wobble, new Vector2(-sd * 80, 0), Ease.K(8, Clock.Dt)); _baba.tr.position = Vector3.Lerp(_baba.tr.position, W(_gx, 0.1f, Gz - 0.35f), Ease.K(8, Clock.Dt)); yield return null; } _net.localScale = Vector3.one;
                }
                G.Hud.Chip("⚽ " + goals + "/" + N); yield return 0.12f;
            }
            G.Hud.Chip(null); G.Hud.Gest(Gesture.None); _cow.gameObject.SetActive(false); _baba.Wobble = Vector2.zero; _baba.tr.position = W(0.9f, 0, -2.4f); _baba.tr.rotation = Quaternion.Euler(0, 200, 0); _baba.Play(goals >= 3 ? Clip.Wave : Clip.Cheer, 0); H.tr.position = W(-0.45f, 0, -2.7f); H.tr.rotation = Quaternion.Euler(0, 170, 0); H.Play(goals >= 3 ? Clip.Cheer : Clip.Sad, 0); if (goals == N) G.App.Give(Feat.Striker); G.Hud.Say(goals >= 3 ? "goal_win" : "goal_lose", 3); Scene = "end";
            C.Shot(W(1.9f, 1.3f, -7.9f), W(0.35f, 1.15f, -2.5f), W(0.4f, 1.45f, -8.2f), W(0.3f, 1.2f, -2.5f), 52, 49, 1.9f); Pay(goals, goals + " " + Loc.T("из ", "of ") + N, 0.09f * goals, 3 + coins, W(0.2f, 2.75f, -2.7f)); yield return 1.8f;
        }
        public override Act Bot(out Vector2 at) { float k = _gx > 0 ? -0.55f : 0.55f; if (_shot == 2) k = -Mathf.Sign(_cx + 0.01f) * 0.58f; at = new Vector2(k, 1); return _aim ? Act.Swipe : Act.None; }
        public override IEnumerator Leave() { H.tr.position = Out; return base.Leave(); }
    }

    // ===================================================================== напёрстки: следи за горшком, а не за руками
    public sealed class ShellsGig : FunGig
    {
        protected override string Sign => "🍲"; protected override string Name => Loc.T("ГОРШОЧКИ", "THREE POTS"); protected override string About => Loc.T("мамалыга под одним. честно-честно", "mamalyga is under one. honest"); protected override float SignY => 5.6f;
        readonly Transform[] _pot = new Transform[3]; readonly Transform _mama; readonly Body _man; int _under; bool _ask; const float Ty = 0.96f, Tz = 0.5f; public override bool At(float x, float z) => Mathf.Abs(x - O.x) < 2.2f && z > O.z - 3.4f && z < O.z + 0.4f; public override Vector3 Out => W(0, 0, -4.2f);
        Vector3 Spot(int i) => W((i - 1) * 0.98f, Ty, Tz);

        public ShellsGig(Round g, LevelItem e) : base(g, e)
        {
            var m = new MeshB(); Slots.Put(m, "stall_fruit", W(-1.9f, 0, 4.2f), 0, 1.05f); Slots.Put(m, "stall_parcels", W(1.95f, 0, 4.4f), 0, 1.05f); Slots.Put(m, "market_umbrella", W(E.Side * 2.7f, 0, 1.4f), 0, 1.1f); Slots.Put(m, "barrel_wood", W(-E.Side * 2.4f, 0, 0.9f)); Slots.Put(m, "crate", W(-E.Side * 2.7f, 0, 2.0f), 20); Slots.Put(m, "bush", W(-E.Side * 3.4f, 0, 3.0f));
            m.Mat(Tx.Wood, -1, 0.8f, true); for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) m.Box(W(sx * 1.45f, 0.42f, Tz + sz * 0.42f), new Vector3(0.12f, 0.84f, 0.12f), 0.02f, Palette.Hex(0x8A5F38), 1); m.Box(W(0, 0.88f, Tz), new Vector3(3.3f, 0.09f, 1.25f), 0.03f, Palette.Hex(0xA87646), 1); m.Mat(Tx.Cloth); m.Box(W(0, 0.935f, Tz), new Vector3(3.36f, 0.03f, 1.31f), 0.01f, Palette.Hex(0xB3303C), 1); for (int i = 0; i < 12; i++) m.Box(W(-1.54f + i * 0.28f, 0.80f, Tz - 0.66f), new Vector3(0.27f, 0.26f, 0.02f), 0, i % 2 == 0 ? Palette.Hex(0xB3303C) : Palette.Hex(0xF2E6D0)); m.Mat(Tx.None); Kit.Obj("table", Root, m.ToMesh("table"), Kit.Clay);
            new Label(Root, Loc.T("УГАДАЙ — ТВОЯ", "GUESS IT, KEEP IT"), W(0, 4.35f, 3.2f), 0.46f, Color.white, Palette.Hex(0x8E1B28), 0.3f, false, 2); var pot = new MeshB(); pot.Mat(Tx.Leather); pot.Lathe(Vector3.zero, new[] { new Vector2(0.40f, 0), new Vector2(0.41f, 0.05f), new Vector2(0.36f, 0.07f), new Vector2(0.40f, 0.24f), new Vector2(0.33f, 0.46f), new Vector2(0.17f, 0.56f), new Vector2(0, 0.58f) }, Palette.Hex(0xC46A34), 24, new[] { Palette.Hex(0x8A4420), Palette.Hex(0xA95428), Palette.Hex(0xA95428), Palette.Hex(0xC46A34), Palette.Hex(0xCE7A42), Palette.Hex(0xB9622F), Palette.Hex(0xB9622F) }); pot.Mat(Tx.None); pot.Torus(new Vector3(0, 0.30f, 0), 0.392f, 0.018f, Palette.Hex(0xFFE2B0), 24, 6); pot.Ball(new Vector3(0, 0.60f, 0), 0.055f, Palette.Hex(0xA95428), 9); var pm = pot.ToMesh("clay-pot");
            for (int i = 0; i < 3; i++) _pot[i] = Kit.Obj("clay-pot", Root, pm, Kit.Clay, Spot(i)).transform; _mama = Kit.Obj("prize", Root, Dish.Coin, Kit.Clay, Spot(1)).transform; _mama.localScale = Vector3.one * 0.5f; _man = Round.MakeLad(Root, 1, 1.12f); _man.tr.position = W(0, 0, Tz + 1.25f); _man.tr.rotation = Quaternion.Euler(0, 180, 0); Solid(0, 0.6f, 1.7f, 0.9f); Solid(0, 4.4f, 3.8f, 1.2f);
        }
        public override void Tick() { base.Tick(); if (!Near) return; if (!Playing) { _man.Play(Clip.Wave); for (int i = 0; i < 3; i++) _pot[i].position = Spot(i) + Vector3.up * (0.16f * Mathf.Max(0, Mathf.Sin(Clock.Now * 2 - i * 1.1f))); } _man.Tick(Clock.Dt); }
        void Reach(Vector3 a, Vector3 b) { bool f = a.x < b.x; _man.ReachTo(f ? 1 : 0, a + Vector3.up * 0.55f, new Vector3(f ? 1 : -1, -1, 0.3f)); _man.ReachTo(f ? 0 : 1, b + Vector3.up * 0.55f, new Vector3(f ? -1 : 1, -1, 0.3f)); }
        void Table(bool cut = false) => C.Shot(W(0.14f, 3.35f, -5.7f), W(0, 1.12f, Tz), W(-0.10f, 3.1f, -5.4f), W(0, 1.15f, Tz), 54, 52, 8, cut, 5);
        IEnumerator Lift(int pot, float up, float dur) { var a = Spot(_at[pot]); float t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / dur); _pot[pot].position = a + new Vector3(0, up * Mathf.Sin(t * Mathf.PI * 0.5f), 0.10f * t); _pot[pot].rotation = Quaternion.Euler(-24 * t, 0, 0); yield return null; } }
        IEnumerator Down(int pot, float up, float dur) { var a = Spot(_at[pot]); float t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / dur); _pot[pot].position = a + new Vector3(0, up * (1 - t * t), 0.10f * (1 - t)); _pot[pot].rotation = Quaternion.Euler(-24 * (1 - t), 0, 0); yield return null; } Sfx.Play("thud", 0.4f, 1.6f); }
        readonly int[] _at = { 0, 1, 2 }; // где сейчас стоит каждый горшок

        public override IEnumerator Play()
        {
            Playing = true; H.Scale = Mathf.Min(H.Scale, 1.15f); yield return Arrive(-1.75f, -1.2f, 7.8f, 2.6f); yield return Face(H, 48); H.Play(Clip.Stand, 0.15f); G.Hud.Say("pots_in", 3); _man.Play(Clip.Stand, 0.2f); Table(); int won = 0, coins = 0; const int Max = 6; for (int i = 0; i < 3; i++) { _at[i] = i; _pot[i].position = Spot(i); }
            while (won < Max)
            {
                _under = G.R.Int(0, 3); var home = Spot(_at[_under]); _mama.gameObject.SetActive(true); _mama.position = home; G.Hud.Chip("🍲 " + (won + 1)); yield return Lift(_under, 0.75f, 0.2f); Sfx.Play("coin", 0.7f); Fx.Spark(home + Vector3.up * 0.2f, 10, Ui.Gold, 3); yield return Wait(won == 0 ? 0.65f : 0.4f); yield return Down(_under, 0.75f, 0.16f); _mama.gameObject.SetActive(false); Scene = "mix";
                int swaps = 3 + won; float dur = Mathf.Max(0.17f, 0.42f - 0.05f * won); int la = -1, lb = -1; for (int s = 0; s < swaps; s++)
                {
                    int a, b; do { a = G.R.Int(0, 3); b = (a + G.R.Int(1, 3)) % 3; } while (a == la && b == lb || a == lb && b == la); la = a; lb = b; var pa = Spot(_at[a]); var pb = Spot(_at[b]); float t = 0, side = s % 2 == 0 ? 1 : -1; Sfx.Play("whoosh", 0.35f, 1.3f + 0.1f * won); while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / dur); float k = Ease.InOut(t), arc = 0.42f * Mathf.Sin(t * Mathf.PI); _pot[a].position = Vector3.Lerp(pa, pb, k) + new Vector3(0, 0, arc * side); _pot[b].position = Vector3.Lerp(pb, pa, k) - new Vector3(0, 0, arc * side); Reach(_pot[a].position, _pot[b].position); H.Look = Mathf.Lerp(-10, 10, k); yield return null; } (_at[a], _at[b]) = (_at[b], _at[a]);
                }
                _man.Release(); _man.Play(Clip.MenuFidget_Shrug, 0.15f); if (_man.Current != Clip.MenuFidget_Shrug || !_man.Has(Clip.MenuFidget_Shrug)) _man.Play(Clip.Idle, 0.15f); Teach(Gesture.Tap); _ask = true; Scene = "ask"; int pick = -1; float q = 0; while (pick < 0) { q += Clock.Dt; for (int i = 0; i < 3; i++) _pot[i].localScale = Vector3.one * (1 + 0.05f * Mathf.Max(0, Mathf.Sin(q * 6 - _at[i] * 0.9f))); if (Touch1.Down && q > 0.15f) pick = Nearest(_pot, 0.3f, Vector3.up * 0.3f); yield return null; }
                _ask = false; Learned(0.34f); for (int i = 0; i < 3; i++) _pot[i].localScale = Vector3.one; Haptics.Light(); Sfx.Play("tap"); H.Punch(3); _mama.position = Spot(_at[_under]); _mama.gameObject.SetActive(true); if (won >= 3) { C.Punch(-6); Clock.Slow(0.5f, 0.35f); } yield return Lift(pick, 0.75f, 0.3f); bool ok = pick == _under;
                if (ok) { won++; int c = 2 + won * 2; coins += c; var at = Spot(_at[pick]); Fx.Text(at + new Vector3(0, 1.0f, -0.3f), "+" + c * G.CoinWorth + " " + Loc.Mama, Ui.Gold, 0.5f, 0.9f); Fx.Confetti(at + Vector3.up * 0.4f, 20, 4, 0.4f); Sfx.Play("good", 0.8f, 0.9f + 0.08f * won); Haptics.Medium(); H.Play(Clip.Cheer, 0.1f); H.Feel(Mood.Happy, 1); G.Hud.Say(won % 2 == 1 ? "pots_ok" : "good_eye", 2); _man.Play(Clip.HandsFace, 0.15f); yield return Wait(0.75f); H.Play(Clip.Stand, 0.15f); _man.Play(Clip.Stand, 0.15f); yield return Down(pick, 0.75f, 0.16f); }
                else { Sfx.Play("fail", 0.6f); Haptics.Heavy(); C.Shake(0.3f); G.Hud.Say("pots_bad", 3); H.Play(Clip.Sad, 0.15f); H.Feel(Mood.Sad, 2); _man.Play(Clip.Cheer, 0.15f); yield return Wait(0.35f); yield return Lift(_under, 0.75f, 0.22f); Scene = "lost"; yield return Wait(0.7f); break; }
            }
            G.Hud.Chip(null); G.Hud.Gest(Gesture.None); H.Look = 0; if (won >= 4) G.App.Give(Feat.Eye); if (won == Max) { G.Hud.Big(Loc.T("ГЛАЗ-АЛМАЗ!", "EAGLE EYE!"), Ui.Gold); _man.Play(Clip.Sad, 0.2f); } H.Play(won >= 2 ? Clip.Cheer : Clip.Sad, 0.15f); Scene = "end"; C.Shot(W(1.9f, 1.4f, -4.6f), W(-1.2f, 1.3f, -0.6f), W(0.8f, 1.6f, -5.2f), W(-0.9f, 1.35f, -0.4f), 50, 46, 1.9f); yield return Face(H, 160, 0.15f); Pay(won, won + " " + Loc.T("подряд", "in a row"), 0.08f + 0.07f * won, 3 + coins, H.HeadPos + new Vector3(0.7f, 0.75f, 0)); yield return 1.8f;
        }
        public override Act Bot(out Vector2 at) { at = Vector2.zero; if (!_ask) return Act.None; int k = G.St.Oops % 5 == 4 ? (_under + 1) % 3 : _under; at = Px(C, _pot[k].position + Vector3.up * 0.3f); return Act.Tap; }
        public override IEnumerator Leave() { H.tr.position = Out; H.Look = 0; return base.Leave(); }
    }
}
