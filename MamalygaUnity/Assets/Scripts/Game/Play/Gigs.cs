using System.Collections;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Подработка внизу у дороги. Строится вместе с уровнем — её видно с трассы ещё до прыжка. Войти можно и с дороги, и просто дойдя пешком.</summary>
    public abstract class Gig
    {
        protected readonly Round G; public readonly LevelItem E; public bool Skipped, Played, ToRoad; public readonly bool Beside; protected readonly Transform Root; protected readonly Vector3 O; protected Cam C => G.App.Cam; protected Body H => G.Hero;
        public Vector3 Landing => new Vector3(O.x, Track.GY, E.Z + 19.5f); protected readonly Places P; protected bool Playing;
        protected const float DoorDz = 33;

        public static Gig Make(Round g, LevelItem e, bool beside = false)
        {
            string id = beside ? "garage" : e.Gig == GigKind.Pvz ? "pvz" : e.Gig == GigKind.Bus ? "bus_stop" : e.Gig == GigKind.Baba ? "grandma_yard" : e.Gig == GigKind.Fish ? "pond" : e.Gig == GigKind.Beer ? "garage" : e.Gig == GigKind.Kvass ? "kvass" : "attraction"; string way = beside ? null : "turnoff"; Slots.Begin(id, way); var q = beside ? new BeerGig(g, e, true) : New(g, e); Slots.End(id, q.O, way, new Vector3(0, 0, e.Z), e.Side, 1, e.Len); return q;
        }
        static Gig New(Round g, LevelItem e) => e.Gig == GigKind.Pvz ? new PvzGig(g, e) : e.Gig == GigKind.Bus ? (Gig)new BusGig(g, e) : e.Gig == GigKind.Baba ? new BabaGig(g, e) : e.Gig == GigKind.Fish ? new FishGig(g, e) : e.Gig == GigKind.Beer ? new BeerGig(g, e, false) : e.Gig == GigKind.Crane ? new CraneGig(g, e) : e.Gig == GigKind.Race ? new RaceGig(g, e) : e.Gig == GigKind.Penalty ? new PenaltyGig(g, e) : e.Gig == GigKind.Shells ? new ShellsGig(g, e) : e.Gig == GigKind.Range ? new RangeGig(g, e) : e.Gig == GigKind.Bounce ? new BounceGig(g, e) : e.Gig == GigKind.Club ? new ClubGig(g, e) : e.Gig == GigKind.Rocket ? new RocketGig(g, e) : new KvassGig(g, e);
        /// <summary>Где герой оказывается после, и у какой точки начинается.</summary>
        public virtual Vector3 Out => W(0, 0, -3.4f); public virtual bool At(float x, float z) => Mathf.Abs(x - O.x) < 2.0f && z > O.z - 2.2f && z < O.z + 1.2f;
        protected void Solid(float x, float z, float w, float d) => G.Track.Solids.Add(new Track.Solid { X = O.x + x, Z = O.z + z, W = w, D = d });
        protected abstract string Sign { get; } /// <summary>Титр: название места и строчка под ним.</summary>
        protected abstract string Name { get; } protected abstract string About { get; } protected virtual float SignY => 7.6f; public abstract IEnumerator Play();

        protected Gig(Round g, LevelItem e, bool beside = false)
        {
            G = g; E = e; Beside = beside; O = new Vector3(e.Side * (beside ? 17.8f : 9.8f), Track.GY, e.Z + DoorDz); Root = new GameObject("gig").transform; Root.SetParent(g.Root, false); P = new Places(O, g.Track, g.Plan.District == District.Night); var m = new MeshB();
            if (beside) { g.Track.Lane(m, O.x - 3.4f, O.x + 3.4f, O.y + 0.045f, O.z - 6, O.z + 1); g.Track.Lane(m, O.x - e.Side * 5.6f - 2.2f, O.x - e.Side * 5.6f + 2.2f, O.y + 0.043f, O.z - 5, O.z - 3); }
            else
            {
                P.Street(m, e.Z - 4, O.z, e.Side); var r = new MeshB(); P.Turnoff(r, e.Z, e.Len, e.Side, out var board); if (Slots.Has("turnoff")) board = new Vector3(e.Side * (Track.W + 0.55f), 2.45f, e.Z - 7.56f); /* в наборе художника указатель стоит чуть раньше */ Kit.Obj("turnoff", Root, r.ToMesh("turnoff"), Kit.Clay); 
                new Label(Root, Sign, board + new Vector3(0, 0.12f, 0), 0.62f, Color.white, Palette.Hex(0x2466D8), 0.02f, false, 1); new Label(Root, Name, board + new Vector3(0, -0.36f, 0), 0.21f, Color.white, Palette.Hex(0x2466D8), 0.02f, false, 1, -0.98f);
                var w = new MeshB(); MeshB l0 = new MeshB(), l1 = new MeshB(); P.Festoon(w, l0, l1, e.Z, e.Len, e.Side); Kit.Obj("festoon", Root, w.ToMesh("festoon"), Kit.Clay); _lamps = new[] { Kit.Obj("lamps", Root, l0.ToMesh("lamps0"), Kit.Clay, Vector3.zero, false), Kit.Obj("lamps", Root, l1.ToMesh("lamps1"), Kit.Clay, Vector3.zero, false) }; // к месту ведут огни и дорожка мамалыги, а не стрелки
            }
            Kit.Obj("street", Root, m.ToMesh("street"), Kit.ClaySee);
        }
        public virtual IEnumerator Leave() { Playing = false; yield break; } public void Close() { Playing = false; H.Release(); H.Look = H.LookTilt = 0; Root.gameObject.SetActive(false); } public virtual void Invite() { }
        public virtual bool Near => O.z - G.Z < 78 && O.z - G.Z > -26; bool _on = true; readonly GameObject[] _lamps; public virtual void Tick() { bool nr = Near; if (nr != _on) { _on = nr; Root.gameObject.SetActive(nr); } if (!nr) return; if (_lamps != null) { int k = (int)(Clock.Now * 1.6f) % 2; _lamps[0].SetActive(k == 0); _lamps[1].SetActive(k == 1); } }

        protected Vector3 W(float x, float y, float z) => O + new Vector3(x, y, z);
        /// <summary>Герой бежит или идёт в точку (в координатах здания).</summary>
        protected IEnumerator Go(float x, float z, float speed, Clip clip = Clip.Run) => Walk(H, W(x, 0, z), speed, clip);
        protected static IEnumerator Walk(Body b, Vector3 to, float speed, Clip clip) { b.Play(clip, 0.12f, clip == Clip.Walk ? speed / 2.6f : 1); while (true) { var d = to - b.tr.position; d.y = 0; float step = speed * Clock.Dt; if (d.magnitude <= step + 0.02f) { b.tr.position = to; break; } b.tr.position += d.normalized * step; Turn(b, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 14); yield return null; } }
        protected static void Turn(Body b, float yaw, float rate) => b.tr.rotation = Quaternion.Slerp(b.tr.rotation, Quaternion.Euler(0, yaw, 0), Ease.K(rate, Clock.Dt));
        protected static IEnumerator Face(Body b, float yaw, float dur = 0.18f) { float t = 0; while (t < dur) { t += Clock.Dt; Turn(b, yaw, 20); yield return null; } b.tr.rotation = Quaternion.Euler(0, yaw, 0); }
        /// <summary>Приход на место, снятый как в кино: титр, проезд сбоку на уровне пояса мимо столбиков, склейка — и дом встаёт над героем. Пришёл пешком, до двери пара шагов — просто мягкий наезд.</summary>
        protected IEnumerator Arrive(float x, float z, float speed = 7.8f, float height = 2.6f)
        {
            G.Hud.Place(Name, About); float sd = E.Side, far = O.z + z - H.tr.position.z, t = 0; bool cut = false, deep = far > 8; H.Play(Clip.Run, 0.1f); var seq = new Seq(); seq.Start(Go(x, z, speed)); if (!deep) C.Shot(W(sd * 1.6f, 2.2f, -9.2f), W(0, height * 0.72f, -0.5f), W(sd * 0.5f, 2.7f, -8.4f), W(0, height * 0.66f, -0.5f), 54, 50, 1.4f, false, 5);
            while (true)
            {
                seq.Tick(); if (!seq.Busy) break; t += Clock.Dt; var p = H.tr.position; if (deep)
                {
                    float left = O.z + z - p.z; if (left > far * 0.52f) { C.Set(p + new Vector3(-sd * 2.9f, 1.15f, 1.9f - 1.1f * t), p + new Vector3(0, 0.98f, 0.5f), 50, 12); if (t <= Clock.Dt * 1.5f) C.Snap(); }
                    else { float k = Ease.InOut(1 - left / (far * 0.52f)); C.Set(p + new Vector3(sd * Mathf.Lerp(0.62f, 0.35f, k), Mathf.Lerp(0.75f, 1.9f, k), -Mathf.Lerp(3.4f, 4.6f, k)), new Vector3(O.x, O.y + Mathf.Lerp(height, height * 0.8f, k), O.z + 1), 62, 12); if (!cut) { cut = true; C.Snap(); Sfx.Play("whoosh", 0.35f, 0.7f); } }
                }
                yield return null;
            }
        }
        protected static IEnumerator Later(float t, IEnumerator e) { yield return t; yield return e; }
    }

    // ===================================================================== ПВЗ
    public sealed class PvzGig : Gig
    {
        protected override string Sign => "📦"; protected override string Name => Loc.T("ПВЗ", "PICKUP"); protected override string About => Loc.T("смена 24/8. очередь уже есть", "24/8 shift. there's a queue already"); readonly PvzShift _shift; readonly GameObject _cut; readonly Transform _front, _dl, _dr, _laser; readonly GameObject _scanner; readonly Body[] _cust; readonly GameObject[] _phone; readonly Transform[] _boxes = new Transform[3]; readonly Label[] _boxNum = new Label[3]; float _door; readonly GameObject _apron;
        static readonly Color Blue = Palette.Hex(0x2F7BF2); public int Step; public float LaserOffset; public Vector3 BoxPos(int i) => _boxes[i].position; public PvzOrder Order => _shift.Current;

        public PvzGig(Round g, LevelItem e) : base(g, e)
        {
            _shift = new PvzShift(g.Plan.Number, g.R); float d = 6.6f, dw = 1.85f, dh = 3.35f; var b = new MeshB(); var f = new MeshB(); P.Pvz(b, f); Kit.Obj("pvz", Root, b.ToMesh("pvz"), Kit.Clay); new Label(Root, "📦 " + Loc.T("ПВЗ", "PICKUP"), W(0.9f, 2.55f, d - 0.10f), 0.42f, Color.white, Blue, 0.05f, false, 1); new Label(Root, "📦", W(1.35f, 0.60f, 3.45f), 0.30f, Color.white, Blue, 0.02f, false, 1);
            _front = new GameObject("front").transform; _front.SetParent(Root, false); Kit.Obj("facade", _front, f.ToMesh("facade"), Kit.Clay); _cut = Kit.Obj("cut", Root, P.Cut(), Kit.Clay, Vector3.zero, false); _cut.SetActive(false); // прячется, когда камера внутри
            new Label(_front, Loc.T("ПВЗ", "PICKUP"), W(0, 4.72f, -0.52f), 1.15f, Color.white, Palette.Hex(0x1B55C8), 0.10f, false, 1, 3.1f); for (int s = -1; s <= 1; s += 2) new Label(_front, "📦", W(s * (dw + 1.24f), 2.42f, -0.29f), 0.86f, Color.white, Palette.Hex(0x2466D8), 0.16f, false, 1);
            _dl = Glass(-1, dw, dh); _dr = Glass(1, dw, dh);
            // коробки на полках
            for (int i = 0; i < 3; i++) { var m = new MeshB(); Bits.Parcel(m, Vector3.zero, new Vector3(0.78f, 0.56f, 0.5f), 0, i + 20); _boxes[i] = Kit.Obj("box", Root, m.ToMesh("box"), Kit.Clay, BoxHome(i)).transform; _boxNum[i] = new Label(_boxes[i], "", new Vector3(0, 0, -0.27f), 0.42f, Color.white, Palette.Hex(0x7A4A16), 0.34f, false, 2); }
            var sc = new MeshB(); var dk = Palette.Hex(0x232C4A); sc.Box(new Vector3(0, 0, 0.05f), new Vector3(0.11f, 0.12f, 0.30f), 0.04f, dk); sc.At(new Vector3(0, -0.12f, -0.03f), Quaternion.Euler(14, 0, 0)).Box(Vector3.zero, new Vector3(0.075f, 0.22f, 0.09f), 0.03f, dk); sc.Reset(); sc.Glow = 1; sc.Box(new Vector3(0, 0, 0.205f), new Vector3(0.085f, 0.07f, 0.02f), 0.01f, Palette.Hex(0xFF2B3D)); _scanner = Kit.Obj("scanner", Root, sc.ToMesh("scanner"), Kit.Clay, W(0.62f, 1.28f, 3.85f)); _scanner.transform.localRotation = Quaternion.Euler(0, 160, 0);
            var l = new MeshB(); var red = Palette.Hex(0xFF1F33); l.Quad(new Vector3(-0.42f, -0.013f, 0), new Vector3(-0.42f, 0.013f, 0), new Vector3(0.42f, 0.013f, 0), new Vector3(0.42f, -0.013f, 0), red); red.a = 0.30f; l.Quad(new Vector3(-0.42f, -0.055f, 0.002f), new Vector3(-0.42f, 0.055f, 0.002f), new Vector3(0.42f, 0.055f, 0.002f), new Vector3(0.42f, -0.055f, 0.002f), red); _laser = Kit.Obj("laser", Root, l.ToMesh("laser"), Kit.Flat, Vector3.zero, false).transform; _laser.gameObject.SetActive(false); _laser.GetComponent<MeshRenderer>().sortingOrder = 4;
            _cust = new Body[_shift.Orders.Count]; _phone = new GameObject[_cust.Length]; for (int i = 0; i < _cust.Length; i++) { _cust[i] = new Body(Root, RedView.Red, 0); _cust[i].Costume("client"); _cust[i].Scale = 1.12f + 0.08f * (i % 3); _cust[i].tr.position = W(0, 0, -30); _phone[i] = Kit.Obj("phone", Root, RedView.Phone(), Kit.Clay); _phone[i].SetActive(false); _cust[i].go.SetActive(false); }
            Solid(0, 3.7f, 4.4f, 3.7f); for (int i = 0; i < _cust.Length; i++) { Kit.Obj("face", _cust[i].HeadT, Mamalyga.Game.Face.Plain((i + 1) % 3), Kit.Clay, Vector3.zero, false); if (i > 0) Hats.Make(_cust[i], g.R.Pick(new[] { Hat.Cap, Hat.Bucket, Hat.Party, Hat.Ushanka, Hat.Cone })); }
            _apron = Vest(); _apron.SetActive(false);
        }
        /// <summary>Рабочий бейджик: на смене герой при деле.</summary>
        GameObject Vest() { var m = new MeshB(); m.Box(Vector3.zero, new Vector3(0.13f, 0.09f, 0.012f), 0.006f, Color.white); m.Box(new Vector3(0, 0.026f, 0.007f), new Vector3(0.13f, 0.035f, 0.004f), 0, Blue); m.Cyl(new Vector3(0, 0.045f, 0), new Vector3(0, 0.085f, -0.01f), 0.008f, 0.008f, 0.002f, Palette.Hex(0x22315F), 6); return Kit.Obj("badge", H.Bones[B.Chest], m.ToMesh("badge"), Kit.Clay, new Vector3(0.085f, 0.035f, 0.178f)); }
        Vector3 BoxHome(int i) => W(-1.68f, 0.28f + (2 - i) * 0.82f + 0.33f, 6.02f);
        Transform Glass(int s, float dw, float dh) { var g = new MeshB(); var c = Kit.Pal.Gate; c.a = 0.30f; float w = dw - 0.05f; g.Quad(new Vector3(-w * 0.5f, 0.1f, 0), new Vector3(-w * 0.5f, dh - 0.1f, 0), new Vector3(w * 0.5f, dh - 0.1f, 0), new Vector3(w * 0.5f, 0.1f, 0), c); var t = Kit.Obj("glass", _front, g.ToMesh("glass"), Kit.Flat, W(s * dw * 0.5f, 0, -0.1f), false).transform; var r = new MeshB(); r.Box(new Vector3(-s * (w * 0.5f - 0.03f), dh * 0.5f, 0), new Vector3(0.07f, dh - 0.12f, 0.07f), 0.02f, Kit.Tone(1)); Kit.Obj("frame", t, r.ToMesh("frame"), Kit.Clay); return t; }

        public override void Tick()
        {
            base.Tick(); float goal = Playing && Vector3.Distance(H.tr.position, O) < 7 ? 1 : 0; _door = Mathf.MoveTowards(_door, goal, Clock.Dt * 3.2f); float o = 1.55f * Ease.InOut(_door); _dl.localPosition = W(-0.925f - o, 0, -0.1f); _dr.localPosition = W(0.925f + o, 0, -0.1f); foreach (var c in _cust) if (c.go.activeInHierarchy) c.Tick(Clock.Dt);
        }
        void View(int v)
        {
            if (v == 0) C.Shot(W(-0.35f, 2.80f, -4.5f), W(0.02f, 1.32f, 4.5f), W(0.30f, 2.55f, -3.9f), W(0.02f, 1.34f, 4.5f), 54, 52, 6, false, 4.5f); // общий план: стеллаж, стойка, клиент
            else if (v == 1) C.Shot(W(-0.10f, 1.92f, -0.8f), W(0.10f, 1.72f, 5), W(0.22f, 1.97f, -0.2f), W(0.10f, 1.73f, 5), 53, 50, 5, false, 6); // код
            else C.Shot(W(-1.12f, 1.76f, 1.45f), W(-1.58f, 1.48f, 6), W(-1.36f, 1.68f, 1.75f), W(-1.60f, 1.48f, 6), 54, 53, 5, false, 6); // полка
        }

        public override IEnumerator Play()
        {
            Playing = true; foreach (var c in _cust) c.go.SetActive(true); var seq = new Seq(); yield return Arrive(0, -0.6f, 8.2f, 3.0f); Sfx.Play("notif", 0.6f);
            G.Hud.Say("pvz_in", 3); G.App.Give(Feat.Pvz); _apron.SetActive(true); View(0); seq.Start(Go(-0.35f, 3.9f, 6)); float t = 0; while (seq.Busy) { seq.Tick(); t += Clock.Dt; if (t > 0.28f && !_inside) { _inside = true; _cut.SetActive(true); Front(false); } yield return null; }
            yield return Go(0.62f, 4.95f, 5); seq.Start(Enter(0)); yield return Face(H, 180, 0.16f); H.Play(Clip.Stand, 0.12f);
            // взял сканер
            t = 0; while (t < 0.22f) { t += Clock.Dt; H.ReachTo(1, _scanner.transform.position, Vector3.down, Mathf.Min(1, t * 6)); seq.Tick(); yield return null; } _held = true; Sfx.Play("tap"); Sfx.Play("beep", 0.4f, 1.3f);
            for (int i = 0; i < _cust.Length; i++)
            {
                while (seq.Busy) { seq.Tick(); HoldScanner(0); yield return null; } var o = _shift.Current; var c = _cust[i]; G.Hud.Say(o.Hello, 2);
                yield return Scan(i, o, c); yield return Pick(i, o, c, seq);
            }
            _held = false; H.Release(); _scanner.transform.position = W(0.62f, 1.28f, 3.85f); H.Play(Clip.Cheer, 0.15f); C.Shot(W(-1.0f, 1.25f, 0.9f), W(0.55f, 1.55f, 4.9f), W(1.25f, 1.75f, 1.1f), W(0.62f, 1.62f, 4.9f), 54, 48, 1.3f); int pw = G.St.AddPower(0.22f * _shift.Orders.Count, 4); Fx.Text(H.HeadPos + new Vector3(0, 0.45f, -0.5f), "+" + pw + " 💪", Ui.Gold, 0.9f, 1.3f); Fx.Confetti(H.HeadPos, 50, 6, 1); Sfx.Play("win", 0.7f); Haptics.Medium(); H.Feel(Mood.Happy, 2); yield return 1.0f;
        }
        public override Vector3 Out => W(0, 0, -2.6f);
        /// <summary>Шторка: вышел на улицу, фасад снова на месте.</summary>
        public override IEnumerator Leave()
        {
            G.App.Iris(false, 0.2f); yield return 0.24f; Playing = false; _apron.SetActive(false); _cut.SetActive(false); Front(true); foreach (var c in _cust) c.go.SetActive(false); foreach (var b in _boxes) b.position = W(0, -20, 0);
            H.tr.position = Out; H.tr.rotation = Quaternion.Euler(0, 180, 0); H.Release(); H.Play(Clip.Idle, 0); C.Set(new Vector3(O.x, Track.GY + 6.2f, Out.z - 7.6f), new Vector3(O.x, Track.GY + 0.9f, Out.z + 2.4f), 56, 5); C.Snap(); G.App.Iris(true, 0.25f); G.Hud.Say("shift_end", 3);
        }
        /// <summary>Фасад, когда камера внутри, остаётся только тенью; модель художника лежит ребёнком под своей деталью, поэтому обходим всех.</summary>
        void Front(bool on) { foreach (var r in _front.GetComponentsInChildren<MeshRenderer>(true)) { if (on) { if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; } else if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; } foreach (Transform c in _front) { var r = c.GetComponentInChildren<MeshRenderer>(true); if (!r || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) c.gameObject.SetActive(on); } }
        bool _held, _inside; void HoldScanner(float aim) { if (!_held) return; var p = H.tr.position + new Vector3(-0.34f, 1.22f + 0.16f * aim, -0.44f); H.ReachTo(1, p, new Vector3(-0.6f, -1, 0.2f)); _scanner.transform.position = H.HandT(1).position + new Vector3(0, 0.05f, -0.07f); _scanner.transform.rotation = Quaternion.Euler(-4, 184, 0); }

        IEnumerator Enter(int i) { var c = _cust[i]; c.tr.position = W(-0.9f, 0, -6.2f); c.tr.rotation = Quaternion.identity; yield return Walk(c, W(-0.42f, 0, 2.45f), 7.5f, Clip.Walk); c.Play(Clip.Stand, 0.15f); c.Look = 0; }

        IEnumerator Scan(int i, PvzOrder o, Body c)
        {
            var ph = _phone[i]; ph.SetActive(true); bool nape = o.Quirk == PvzQuirk.Forehead; float s = nape ? 0.95f : o.Quirk == PvzQuirk.Tiny ? 0.85f : 1.25f, t = 0, amp = 0.40f; View(1); G.Hud.Gest(Gesture.None); bool hint = false; Step = 1; float speed = 2.3f + 0.35f * i + Mathf.Min(1, G.Plan.Number * 0.05f);
            while (true)
            {
                t += Clock.Dt; Vector3 at; if (nape) { at = c.HeadPos + new Vector3(0, 0.02f, -0.31f * c.Scale); ph.transform.localScale = new Vector3(s, s * 0.62f, s); c.Play(Clip.Stand); c.LookTilt = 14; }
                else { float up = Ease.Back(Mathf.Min(1, t * 4)); var j = o.Quirk == PvzQuirk.Shaky ? new Vector3(Mathf.Sin(t * 9) * 0.07f, Mathf.Sin(t * 5.3f) * 0.13f, 0) : new Vector3(0, Mathf.Sin(t * 2) * 0.012f, 0); at = c.tr.position + new Vector3(0.50f, Mathf.Lerp(0.9f, 1.78f, up), -0.16f) + j; ph.transform.localScale = Vector3.one * s; c.ReachTo(1, at + new Vector3(0.02f, -0.26f * s, 0.06f), new Vector3(1, -0.6f, 0), new Vector3(-0.1f, 1, 0), Vector3.back); }
                ph.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 0, nape ? 0 : -5)); HoldScanner(1); if (t > 0.35f) { float ly = Mathf.Sin((t - 0.35f) * speed) * amp; _laser.gameObject.SetActive(true); _laser.position = new Vector3(at.x, at.y + 0.02f * s + ly, at.z - 0.10f); LaserOffset = ly / 0.17f; if (!hint) { hint = true; G.Hud.Gest(Gesture.Tap, 2); } }
                if (t > 0.45f && Touch1.Down) { if (PvzShift.Scan(LaserOffset, out bool perfect)) { _perfect = perfect; break; } Sfx.Play("error", 0.8f); C.Shake(0.3f); G.Hud.Say("scan_bad", 3); Haptics.Light(); c.Punch(2); } yield return null;
            }
            Sfx.Play("beep"); Haptics.Medium(); G.App.Learn(2, 0.5f); G.Hud.Gest(Gesture.None); G.Hud.Say(_perfect ? "scan_best" : "scan_ok", 3); if (_perfect) Clock.Slow(0.35f, 0.35f); Fx.Spark(ph.transform.position + Vector3.back * 0.2f, 14, Palette.Hex(0x57E08A), 4); C.Punch(-5); _laser.gameObject.SetActive(false); c.Punch(3); Step = 0; yield return 0.42f; c.LookTilt = 0;
        }
        bool _perfect;

        IEnumerator Pick(int i, PvzOrder o, Body c, Seq seq)
        {
            for (int b = 0; b < 3; b++) { _boxes[b].position = BoxHome(b); _boxes[b].localScale = Vector3.one; _boxes[b].rotation = Quaternion.identity; _boxNum[b].Set(o.Boxes[b].ToString()); }
            _phone[i].SetActive(false); c.Release(); float t = 0;
            while (true)
            {
                View(2); G.Hud.Chip("📦 №" + o.Number); G.Hud.Gest(Gesture.Tap, 3); Step = 2; int pick = -1; t = 0;
                while (pick < 0)
                {
                    t += Clock.Dt; HoldScanner(0); for (int b = 0; b < 3; b++) { float k = 1 + 0.06f * Mathf.Max(0, Mathf.Sin(t * 6 - b * 0.9f)); _boxes[b].localScale = Vector3.one * k; } if (Touch1.Down && t > 0.25f) { float best = Screen.width * 0.42f; for (int b = 0; b < 3; b++) { var sp = C.C.WorldToScreenPoint(_boxes[b].position); float d = (new Vector2(sp.x, sp.y) - Touch1.Pos).magnitude; if (d < best) { best = d; pick = b; } } } yield return null;
                }
                Step = 0; Sfx.Play("pop"); Haptics.Light(); G.App.Learn(3, 0.5f); G.Hud.Gest(Gesture.None); G.Hud.Chip(null); var box = _boxes[pick]; box.localScale = Vector3.one * 1.12f; View(0); _held = false; H.Release(); _scanner.transform.position = W(0.62f, 1.28f, 3.85f);
                yield return Go(-1.05f, 5.05f, 6.5f); H.Play(Clip.Stand, 0.08f); yield return Face(H, -30, 0.08f); var from = box.position; t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.18f); box.position = Vector3.Lerp(from, Carry(H), t); Moves.Hold(H, box.position, 0.40f, t); yield return null; }
                seq.Start(Go(0.62f, 4.95f, 6)); while (seq.Busy) { seq.Tick(); Carried(H, box); yield return null; } yield return FaceCarry(180, box); bool ok = _shift.Give(pick);
                if (!ok)
                {
                    G.Hud.Say("box_bad", 3); Sfx.Play("bad", 0.8f); Haptics.Medium(); c.Punch(4); t = 0; while (t < 0.55f) { t += Clock.Dt; c.Look = Mathf.Sin(t * 26) * 34; Carried(H, box); yield return null; } c.Look = 0; H.Release(); from = box.position; t = 0; var home = BoxHome(pick); while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.32f); box.position = Vector3.Lerp(from, home, t) + Vector3.up * (1.2f * t * (1 - t) * 4 * 0.5f); box.rotation = Quaternion.Euler(0, 360 * t, 0); yield return null; } Sfx.Play("thud", 0.5f); H.Play(Clip.Stand, 0.1f); _held = true; continue;
                }
                // отдал: через плечо клиента, с медленным наездом — видно обоих и коробку между ними
                C.Shot(W(0.80f, 1.92f, -0.5f), W(-0.10f, 1.32f, 4.6f), W(0.55f, 1.76f, 0), W(-0.06f, 1.34f, 4.5f), 56, 51, 1.3f); Clock.Slow(0.6f, 0.3f);
                from = box.position; t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.32f); box.position = Vector3.Lerp(from, Carry(c), Ease.InOut(t)) + Vector3.up * (1.2f * t * (1 - t)); Moves.Hold(c, box.position, 0.40f, t); Moves.Hold(H, box.position, 0.40f, 1 - t); yield return null; } H.Release();
                int coins = _shift.CoinReward(_perfect); G.AddCoins(coins); G.St.Served++; Sfx.Play("good", 0.8f); Haptics.Medium(); Fx.Text(c.HeadPos + new Vector3(0, 1.35f, 0), "+" + coins * G.CoinWorth + " " + Loc.Mama, Ui.Gold, 0.85f, 1.1f); Fx.Confetti(box.position + Vector3.up * 0.4f, 16, 4, 0.4f); G.Hud.Say(i == _cust.Length - 1 ? o.Bye : "box_ok", 3); H.Punch(2); c.Punch(3);
                seq.Start(Gone(c, box)); if (i + 1 < _cust.Length) seq.Start(Later(0.25f, Enter(i + 1))); seq.Start(Back()); if (i + 1 == _cust.Length) while (seq.Busy) { seq.Tick(); yield return null; } yield break;
            }
        }
        IEnumerator Back() { yield return Go(0.62f, 4.95f, 5); yield return Face(H, 180, 0.1f); H.Play(Clip.Stand, 0.1f); _held = true; }
        IEnumerator Gone(Body c, Transform box) { var w = Walk(c, W(-1.9f, 0, 1.4f), 4.4f, Clip.Walk); while (Step1(w)) { Carried(c, box); yield return null; } w = Walk(c, W(-1.5f, 0, -8), 6, Clip.Walk); while (Step1(w)) { Carried(c, box); yield return null; } c.Release(); box.position = W(0, -20, 0); }
        static bool Step1(IEnumerator e) => e.MoveNext();
        static Vector3 Carry(Body b) => b.tr.position + b.tr.forward * (0.44f * b.Scale) + Vector3.up * (0.92f * b.Scale);
        static void Carried(Body b, Transform box) { box.position = Carry(b) + Vector3.up * (0.02f * Mathf.Sin(b.Time * 12)); box.rotation = b.tr.rotation; Moves.Hold(b, box.position, 0.40f); }
        IEnumerator FaceCarry(float yaw, Transform box) { H.Play(Clip.Stand, 0.1f); float t = 0; while (t < 0.16f) { t += Clock.Dt; Turn(H, yaw, 22); Carried(H, box); yield return null; } }
    }

    // ===================================================================== остановка: «НЕ ТРОГАЙ ЭКРАН»
    public sealed class BusGig : Gig
    {
        protected override string Sign => "🚌"; protected override string Name => Loc.T("ОСТАНОВКА", "BUS STOP"); protected override string About => Loc.T("автобус через 2 метра", "next bus in 2 meters"); protected override float SignY => 6.0f; readonly Transform _bus; public float Left = 5; static float BusK => Slots.Has("bus") ? 6.2f / Mathf.Max(1, Slots.Size("bus").x) : 4; static float Roof => (Slots.Has("bus") ? Slots.Top("bus") : 0.685f) * BusK; public bool Waiting; Transform _ui;
        public BusGig(Round g, LevelItem e) : base(g, e)
        {
            var b = new MeshB(); P.Stop(b); Kit.Obj("stop", Root, b.ToMesh("stop"), Kit.Clay);
            new Label(Root, Loc.T("ОСТАНОВКА", "BUS STOP"), W(0, 3.85f, 0.2f), 0.46f, Color.white, Palette.Hex(0x1B55C8), 0.16f, false, 1); new Label(Root, Loc.T("автобус\nчерез 2 метра", "next bus\nin 2 meters"), W(1.18f, 2.02f, 1.72f), 0.125f, Palette.Hex(0x2B3440), Palette.Hex(0x2B3440), 0.01f, false, 1, 0.86f);
            Solid(0, 1.9f, 2.0f, 0.2f); _bus = Kit.Obj("bus", Root, Places.Bus(), Kit.Clay, W(0, 0, -2)).transform; _bus.localScale = Vector3.one * BusK; _bus.localRotation = Quaternion.Euler(0, e.Side > 0 ? 180 : 0, 0); _bus.gameObject.SetActive(false);
        }
        public override IEnumerator Play()
        {
            Playing = true; yield return Arrive(0, -0.4f);
            C.Shot(W(0.9f, 2.7f, -8.2f), W(0, 1.75f, 1), W(-0.1f, 2.4f, -7.7f), W(0, 1.95f, 1), 54, 53, 6.5f, false, 4); yield return Go(0, 0.55f, 4, Clip.Walk); yield return Face(H, 180); H.Play(Clip.Sit, 0.2f, via: false); H.tr.position = W(0, 0.18f, 1.05f);
            G.Hud.Gest(Gesture.Release); float t = 0; while (Touch1.Held && t < 4) { t += Clock.Udt; yield return null; } G.Hud.Gest(Gesture.None); G.Hud.Say("bus_wait", 3);
            _ui = Ui.Group(Ui.Root, Vector2.zero, "bus-ui"); Ui.Stroke(_ui, Loc.T("НЕ ТРОГАЙ ЭКРАН", "DON'T TOUCH THE SCREEN"), new Vector2(0, Ui.Top - 225), 92, Color.white, Palette.Hex(0xC2334C), 60, 1000); var num = Ui.Stroke(_ui, "5", new Vector2(0, Ui.Top - 390), 230, Ui.Gold, Ui.Ink, 60); bool ok = true; int shown = 5, trap = 0; Left = 5; Waiting = true; t = 0;
            while (Left > 0)
            {
                Left -= Clock.Dt; t += Clock.Dt; int n = Mathf.CeilToInt(Left); if (n != shown && n > 0) { shown = n; num.Set(n.ToString()); Sfx.Play("tap", 1, 0.8f); H.Punch(1); } float p = 1 + 0.25f * Mathf.Max(0, 1 - Mathf.Repeat(t, 1) * 4); num.tr.localScale = new Vector3(p, p, 1); H.LookTilt = Mathf.Sin(t * 3) * 6;
                if (trap == 0 && t > 0.9f) { trap++; Trap(Loc.T("НАЖМИ МЕНЯ", "PRESS ME"), new Vector2(0, -520), Ui.Green); Sfx.Play("notif"); } if (trap == 1 && t > 2.1f) { trap++; Trap(Loc.T("БЕСПЛАТНО!", "FREE!"), new Vector2(-220, -160), Ui.Red); Sfx.Play("horn", 0.5f); } if (trap == 2 && t > 3.2f) { trap++; Trap(Loc.T("НУ ОДИН РАЗИК", "JUST ONE TIME"), new Vector2(160, 160), Palette.Hex(0x9B5CFF)); Sfx.Play("boing"); }
                if (Touch1.Down) { ok = false; break; } yield return null;
            }
            Waiting = false; Ui.Destroy(_ui); if (!ok) { Sfx.Play("fail", 0.7f); G.Hud.Say("bus_fail", 4); G.App.Give(Feat.BusFail); H.Feel(Mood.Sad, 3); H.tr.position = W(0, 0, 0.3f); H.Play(Clip.Sad, 0.2f); C.Shake(0.4f); int c = G.St.AddPower(0.05f, 1); Fx.Text(H.HeadPos + new Vector3(0, 0.6f, 0), "+" + c + Loc.T(" за попытку", " for trying"), Color.white, 0.6f, 1.3f); yield return 1.5f; yield break; }
            ToRoad = true; Sfx.Play("win", 0.8f); G.Hud.Say("bus_ok", 4); G.App.Give(Feat.Bus); H.Feel(Mood.Happy, 3); int pw = G.St.AddPower(0.6f, 6); G.AddCoins(15); H.tr.position = W(0, 0, 0.3f); H.Play(Clip.Cheer, 0.1f); Fx.Confetti(H.HeadPos, 60, 7, 2); Fx.Text(H.HeadPos + new Vector3(0, -0.75f, -0.8f), "+" + pw + " 💪  +" + 15 * G.CoinWorth + " " + Loc.Mama, Ui.Gold, 0.62f, 1.4f); Haptics.Heavy();
            // автобус: влетает со стороны двора, клюёт носом, герой прыгает на крышу — и увозят его задним ходом
            float sd = E.Side, shake = 0; void At_(float x, float nose) { _bus.position = W(sd * x, 0.03f * Mathf.Abs(Mathf.Sin(shake)), -2); _bus.rotation = Quaternion.Euler(0, sd > 0 ? 180 : 0, nose); } yield return 0.5f; _bus.gameObject.SetActive(true); At_(13, 0); Sfx.Play("horn"); C.Shot(W(-sd * 2.7f, 0.95f, -7.6f), W(sd * 2.2f, 1.5f, -1.5f), W(-sd * 1.9f, 1.25f, -7.9f), W(sd * 0.2f, 1.9f, -1.6f), 60, 56, 1.0f);
            t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.85f); shake = t * 40; At_(13 * (1 - Ease.Out(t)), -5 * Mathf.Sin(Mathf.Clamp01((t - 0.55f) / 0.45f) * Mathf.PI)); if (t > 0.5f && t - Clock.Dt / 0.85f <= 0.5f) { Sfx.Play("whoosh", 0.9f, 0.6f); C.Shake(0.45f); Fx.Dust(W(-sd * 2, 0, -3), 14, 5); Haptics.Medium(); } yield return null; }
            shake = 0; At_(0, 0); var a = H.tr.position; H.Play(Clip.Tuck, 0.1f); Sfx.Play("jump"); Clock.Slow(0.45f, 0.45f); C.Shot(W(-sd * 1.9f, 1.25f, -7.9f), W(0, 2.2f, -1.6f), W(-sd * 1.2f, 1.7f, -8.4f), W(0, 3.3f, -2), 56, 54, 0.7f, false, 8);
            t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.55f); H.tr.position = Vector3.Lerp(a, W(0, Roof, -2), t) + Vector3.up * (4 * 1.5f * t * (1 - t)); H.tr.rotation = Quaternion.Euler(0, 180, 0); H.FlipX = 360 * Ease.InOut(t); yield return null; } H.FlipX = 0; H.Play(Clip.Cheer, 0.08f); H.Punch(6); Sfx.Play("thud"); C.Shake(0.5f); Haptics.Heavy(); Fx.Dust(W(0, Roof, -2), 8, 3);
            t = 0; while (t < 0.45f) { t += Clock.Dt; float q = Mathf.Sin(t / 0.45f * Mathf.PI * 2) * (1 - t / 0.45f); _bus.localScale = new Vector3(BusK, BusK * (1 - 0.07f * q), BusK); H.tr.position = W(0, Roof * (1 - 0.07f * q), -2); yield return null; } _bus.localScale = Vector3.one * BusK;
            H.Play(Clip.Stumble, 0.15f); Sfx.Play("horn", 0.8f, 1.2f); t = 0; int bp = 0; while (t < 1.15f) { t += Clock.Dt; if ((int)(t / 0.35f) >= bp) { bp++; Sfx.Play("beep", 0.5f, 0.8f); } shake = t * 34; float x = 4.6f * t * t; At_(x, 0); H.tr.position = _bus.position + Vector3.up * Roof; C.Set(W(sd * (x * 0.25f - 1.6f), 2.4f, -8.6f), H.tr.position + new Vector3(0, 0.1f, 0), 56, 9); G.App.Fade = Mathf.Clamp01((t - 0.8f) / 0.32f); yield return null; }
        }
        void Trap(string s, Vector2 at, Color c) { var g = Ui.Group(_ui, at, "trap"); Ui.Rect(g, new Vector2(0, -14), new Vector2(560, 160), 50, Color.Lerp(c, Color.black, 0.35f), 64); Ui.Rect(g, Vector2.zero, new Vector2(560, 160), 50, Color.Lerp(c, Color.white, 0.25f), c, 65); Ui.Stroke(g, s, new Vector2(0, 4), 74, Color.white, Color.Lerp(c, Color.black, 0.4f), 66, 520); Tween.Go(6, k => { if (g) { float t = k * 6, p = Ease.Back(Mathf.Min(1, t * 4)) * (1 + 0.06f * Sfx.Beat); g.localScale = new Vector3(p, p, 1); g.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 13) * 3); } }); }
        public override IEnumerator Leave() { H.tr.position = Out; H.LookTilt = 0; return base.Leave(); }
    }

    // ===================================================================== квас: держи — льётся, отпусти на черте
    public sealed class KvassGig : Gig
    {
        protected override string Sign => "🥤"; protected override string Name => Loc.T("КВАС", "KVASS"); protected override string About => Loc.T("бочка с 1987 года. квас тоже", "the barrel is from 1987. so is the kvass"); protected override float SignY => 6.4f; readonly Drink _liq; readonly Transform _stream, _lo, _hi; readonly Transform _glass; public float Level, Target; public bool Pouring; const float GH = 1.5f; readonly Vector3 _gp;
        public KvassGig(Round g, LevelItem e) : base(g, e)
        {
            var b = new MeshB(); P.Kvass(b); Kit.Obj("kvass", Root, b.ToMesh("kvass"), Kit.Clay); new Label(Root, Loc.T("КВАС", "KVASS"), W(0, 4.12f, 0.84f), 0.86f, Color.white, Palette.Hex(0x9A4A00), 0.24f, false, 1);
            Solid(0, 1.6f, 1.8f, 1.2f); Solid(0, -0.9f, 1.2f, 0.45f); _gp = W(0, 0.92f, -0.9f); _glass = new GameObject("glass").transform; _glass.SetParent(Root, false); _glass.localPosition = _gp; _liq = new Drink(_glass, 0.425f, 0.475f, GH, Palette.Hex(0x9A4E18), Palette.Hex(0xFFE9C4)); var st = new MeshB(); st.Cyl(new Vector3(0, -1, 0), Vector3.zero, 0.05f, 0.05f, 0.004f, Palette.Hex(0xC0702A), 8); _stream = Kit.Obj("stream", _glass, st.ToMesh("stream"), Kit.Clay, new Vector3(0, 1.62f, 0)).transform;
            var gl = new MeshB(); var c = Color.white; c.a = 0.24f; gl.Lathe(Vector3.zero, new[] { new Vector2(0.44f, 0), new Vector2(0.49f, GH) }, c, 24); c.a = 0.6f; gl.Torus(new Vector3(0, GH, 0), 0.49f, 0.02f, c, 24, 6); Kit.Obj("cup", _glass, gl.ToMesh("cup"), Kit.Flat, Vector3.zero, false); _lo = Mark(); _hi = Mark(); _stream.gameObject.SetActive(false); SetLevel(0); _lo.gameObject.SetActive(false); _hi.gameObject.SetActive(false);
        }
        Transform Mark() { var m = new MeshB(); m.Glow = 1; m.Torus(Vector3.zero, 0.52f, 0.026f, Palette.Hex(0x35C977), 26, 8); return Kit.Obj("mark", _glass, m.ToMesh("mark"), Kit.Clay).transform; }
        static float Yl(float l) => 0.075f + 1.32f * l; void SetLevel(float l, float tilt = 0) { Level = l; _liq.Set(l, tilt); }
        public override IEnumerator Play()
        {
            Playing = true; yield return Arrive(-1.1f, -2.6f);
            C.Set(W(-0.1f, 2.7f, -7.9f), W(-0.14f, 1.95f, 0), 50, 5); yield return Go(-1.18f, -1.0f, 4, Clip.Walk); yield return Face(H, 130); H.Play(Clip.Stand, 0.15f); int good = 0; const int N = 3;
            for (int i = 0; i < N; i++)
            {
                SetLevel(0); Target = G.R.Range(0.50f, 0.84f); float tol = 0.085f - 0.012f * i; _lo.localPosition = new Vector3(0, Yl(Target - tol), 0); _hi.localPosition = new Vector3(0, Yl(Target + tol), 0); _lo.gameObject.SetActive(true); _hi.gameObject.SetActive(true); G.Hud.Gest(Gesture.Hold, 4); Pouring = true; float t = 0; while (Touch1.Held && t < 1.5f) { t += Clock.Dt; yield return null; }
                while (!Touch1.Down) { H.LookTilt = Mathf.Sin(Clock.Now * 4) * 4; yield return null; } float sp = 0.52f + 0.14f * i; _stream.gameObject.SetActive(true); G.Hud.Gest(Gesture.Release, 4); float gl = 0;
                while (Touch1.Held && Level < 1.06f) { SetLevel(Level + sp * Clock.Dt); float len = 1.62f - Yl(Level); _stream.localScale = new Vector3(1 + 0.15f * Mathf.Sin(Clock.Now * 40), Mathf.Max(0.05f, len), 1); if ((gl -= Clock.Dt) < 0) { gl = 0.09f; Sfx.Play("gulp", 0.35f, 0.7f + Level); } yield return null; }
                _stream.gameObject.SetActive(false); Pouring = false; G.App.Learn(4, 0.67f); G.Hud.Gest(Gesture.None); float e = Mathf.Abs(Level - Target); bool ok = e <= tol; if (ok) { good++; if (e < tol * 0.4f) Clock.Slow(0.35f, 0.4f); C.Punch(-5); int c = e < tol * 0.4f ? 8 : 5; G.AddCoins(c); int pw = G.St.AddPower(0.10f, 2); Sfx.Play("good"); Haptics.Medium(); Fx.Text(_gp + new Vector3(0, 0.85f, -0.4f), "+" + pw + " 💪  +" + c * G.CoinWorth + " " + Loc.Mama, Ui.Gold, 0.52f, 1); Fx.Confetti(_gp + Vector3.up * 1.6f, 22, 5, 0.5f); G.Hud.Say("kvass_ok", 3); } else { Sfx.Play("bad", 0.7f); G.Hud.Say("kvass_bad", 3); if (Level > 1) { Fx.Spark(_gp + Vector3.up * GH, 26, Palette.Hex(0xC0702A), 5, 0.14f); C.Shake(0.4f); } }
                _lo.gameObject.SetActive(false); _hi.gameObject.SetActive(false); yield return Swig(); C.Set(W(-0.1f, 2.7f, -7.9f), W(-0.14f, 1.95f, 0), 50, 3);
            }
            _lo.gameObject.SetActive(false); _hi.gameObject.SetActive(false); H.LookTilt = 0; if (good > 0) { G.Mutate(Mut.Belly); H.Play(Clip.Cheer, 0.15f); Fx.Text(H.HeadPos + new Vector3(0.6f, 0.6f, 0), good == N ? Loc.T("МАСТЕР КВАСА!", "KVASS MASTER!") : Loc.T("НАПИЛСЯ", "REFRESHED"), Color.white, 0.7f, 1.2f); Sfx.Play(good == N ? "win" : "boing", 0.8f); } yield return 0.8f; if (good == N) { G.Mutate(Mut.Drunk); G.App.Give(Feat.Kvass); }
        }
        /// <summary>Огромный стакан берут двумя руками и пьют до дна: край у губ, квас доходит до края и убывает.</summary>
        IEnumerator Swig()
        {
            const float T = 2.0f, S = 0.50f; float l0 = Level, t = 0; int gulp = 0; bool back = false; H.Play(Clip.Stand, 0.15f); Vector3 h = H.HeadPos, fw = H.tr.forward, rt = H.tr.right; C.Shot(h + fw * 2.9f - rt * 1.3f + Vector3.up * 0.1f, h - Vector3.up * 0.25f, h + fw * 2.4f - rt * 0.9f + Vector3.up * 0.2f, h - Vector3.up * 0.15f, 48, 44, T, false, 5);
            while (t < T)
            {
                t += Clock.Dt; if (!back && t > 1.56f) { back = true; C.Set(W(-0.1f, 2.6f, -7.4f), W(-0.14f, 1.95f, 0), 50, 3); C.Snap(); } /* стакан едет на стол — уже общий план */ float take = Ease.InOut(t / 0.36f), k = Ease.InOut((t - 0.18f) / 0.36f) * (1 - Ease.InOut((t - 1.55f) / 0.40f)), d = Mathf.Clamp01((t - 0.52f) / 0.98f), lv = l0 * (1 - d), put = Ease.InOut((t - 1.62f) / 0.36f), s = Mathf.Lerp(1, S, take * (1 - put)), tilt = Mathf.Lerp(6, Cup.Pour(lv, 0.47f, GH), Ease.InOut((t - 0.40f) / 0.3f)) * k; var q = H.tr.rotation * Quaternion.Euler(-tilt, 0, 0);
                var chest = H.tr.position + fw * (0.52f * H.Scale) + Vector3.up * (0.62f * H.Scale); var at = Cup.Mouth(H) - q * new Vector3(0, GH * s, -0.48f * s); var p = Vector3.Lerp(Vector3.Lerp(_gp, chest, take * (1 - put)), at, k); _glass.localScale = Vector3.one * s; _glass.SetPositionAndRotation(p, Quaternion.Slerp(Quaternion.identity, q, take * (1 - put))); SetLevel(lv, tilt); Moves.Hold(H, p + q * new Vector3(0, GH * s * 0.42f, 0) - fw * (0.10f * H.Scale), 0.46f * s, take * (1 - put)); H.LookTilt = Mathf.Lerp(0, -4 - tilt * 0.36f, k) + (d > 0 && d < 1 ? 1.5f * Mathf.Sin(d * Mathf.PI * 8) : 0); if (d > 0 && (int)(d * 5) + 1 > gulp && d < 1) { gulp++; Sfx.Play("gulp", 0.7f, 0.85f + 0.05f * gulp); H.Punch(1.2f); } yield return null;
            }
            H.Release(); H.LookTilt = 0; _glass.position = _gp; _glass.localScale = Vector3.one; _glass.rotation = Quaternion.identity; H.Play(Clip.Stand, 0.15f); H.Feel(Mood.Happy, 1);
        }
        public override Vector3 Out => W(-1.2f, 0, -3.6f); public override bool At(float x, float z) => Mathf.Abs(x - O.x) < 2.2f && z > O.z - 2.9f && z < O.z + 0.4f;
        public override IEnumerator Leave() { H.LookTilt = 0; return base.Leave(); }
    }
}
