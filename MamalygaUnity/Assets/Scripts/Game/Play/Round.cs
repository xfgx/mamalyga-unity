using System.Collections;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public enum Mode { Ready, Run, Hang, Leap, Roam, Gig, Cannon, Flight, Result, Dead }

    /// <summary>Один забег. Здесь — состояние, кадр, камера и изменения героя; Round.Run — дорога, Round.Roam — двор и подработки, Round.Scenes — вис, пушка, танец.</summary>
    public sealed partial class Round
    {
        public readonly App App; public readonly LevelPlan Plan; public readonly RunState St; public readonly Track Track; public readonly Yard Yard; public readonly Hud Hud; public readonly Adhd Adhd; public readonly Seq Seq = new Seq(); public readonly Rng R;
        public Mode State = Mode.Ready; public readonly Body Hero; public float X, Y, Z, TX, Speed, Vy; readonly Transform _root; public Transform Root => _root;
        readonly List<GateView> _gates = new List<GateView>(); readonly List<RedView> _reds = new List<RedView>(); readonly List<CoinView> _coins = new List<CoinView>(); readonly List<SpinnerView> _spins = new List<SpinnerView>(); readonly List<LevelItem> _gaps = new List<LevelItem>(); readonly List<Obst> _obs = new List<Obst>(); public readonly List<Gig> Gigs = new List<Gig>();
        readonly Label _power; int _shownPower = -1; float _powerPop, _hurtT, _drunkT, _lagT, _backT, _slipT, _slowT, _flatT, _rideT, _ghostT, _moonT; public float KickT; public Gig Active; public readonly Cannon Cannon; Cam C => App.Cam; float _yaw, _stepPh; int _coinsFrame, _jumpsFrame; GameObject _glasses, _hat, _mutHat; int _more; readonly Palette _pal; float _bend;
        public IReadOnlyList<GateView> Gates => _gates; public IReadOnlyList<RedView> Reds => _reds; public IReadOnlyList<CoinView> CoinViews => _coins; public IReadOnlyList<SpinnerView> Spins => _spins; public IReadOnlyList<Obst> Obstacles => _obs; public IReadOnlyList<LevelItem> Gaps => _gaps;
        public int Mult; public int Payout; public bool OnRoad => State == Mode.Run && Y > -0.5f; public Gig Gig => Active ?? (Gigs.Count > 0 ? Gigs[0] : null); Transform _coinRoot;
        public float Gravity => _moonT > 0 ? Mathf.Min(12, Plan.Gravity) : Plan.Gravity; public int CoinWorth => Plan.Law == Law.Gold ? 2 : 1;

        public Round(App app, LevelPlan plan)
        {
            App = app; Plan = plan; R = new Rng(plan.Seed * 13 + plan.Number * 101); _root = new GameObject("game").transform; _root.SetParent(app.transform, false); _pal = Palette.For(plan.District); if (plan.Law == Law.Gold) _pal.Gate = Palette.Hex(0xFFB81F); Kit.Apply(_pal, C.C); _coinRoot = new GameObject("coins").transform; _coinRoot.SetParent(_root, false);
            St = new RunState(LevelGenerator.StartPower(app.Save.powerLvl)); Track = new Track(_root, plan); Hero = new Body(_root, Color.white); Dress(app.Save.skin); if (plan.Law == Law.BigHeads) Hero.MutGoal[0] = 1.6f;
            foreach (var it in plan.Items) switch (it.Kind)
                {
                    case ItemKind.Gates: _gates.Add(new GateView(_root, it)); break; case ItemKind.Red: _reds.Add(new RedView(_root, it, St.Power, plan, R)); break; case ItemKind.Spinner: _spins.Add(new SpinnerView(_root, it)); break; case ItemKind.Hang: case ItemKind.Bridge: _gaps.Add(it); break;
                    case ItemKind.Coins: foreach (var p in CoinView.Lay(it, plan.Gravity)) AddCoin(p); break; case ItemKind.Cannon: Cannon = new Cannon(this, it.Z); break;
                    case ItemKind.Exit: { var g = Gig.Make(this, it); Gigs.Add(g); if (g is PvzGig) Gigs.Add(Gig.Make(this, it, true)); break; }
                    default: { var o = Obst.Make(this, it); if (o != null) _obs.Add(o); break; }
                }
            foreach (var g in Gigs) if (!g.Beside) Trail(g);
            _power = new Label(_root, "", Vector3.zero, 0.82f, Color.white, Palette.Hex(0x1A5FD0), 0.36f, false, 4); Hud = new Hud(new Captions(R), plan, app); Yard = new Yard(this); Adhd = new Adhd(this, _root, R); Hud.Show(false);
            for (int i = 0; i < app.Save.crewLvl; i++) AddLad(); _yaw = 180; Hero.Play(Clip.Idle, 0); Place(); Look(true); Tick();
        }
        /// <summary>Приглашение вместо стрелок: дорожка мамалыги плавно уходит с полосы на мостки и повисает дугой до самого двора.</summary>
        void Trail(Gig g) { var e = g.E; float s = e.Side; for (int i = 0; i < 6; i++) { float k = i / 5f; AddCoin(new Vector3(s * Mathf.Lerp(1.0f, Track.W + 0.45f, k * k * (3 - 2 * k)), 0, e.Z - 4.6f + i * 1.7f)); } var a = new Vector3(s * (Track.W + 0.45f), 0, e.Z + 4); var b = g.Landing; for (int i = 1; i <= 5; i++) { float t = i / 6.2f; var p = Vector3.Lerp(a, b, t); p.y = Mathf.Lerp(0, b.y, t) + 4 * 2.3f * t * (1 - t); AddCoin(p); } }
        public CoinView AddCoin(Vector3 p) { var c = new CoinView(_coinRoot, p, Plan.Law == Law.Gold ? 1.35f : 1); _coins.Add(c); return c; }
        public void Dress(int skin) { var d = SkinCatalog.All[skin]; Hero.Dress(d); if (_hat) Object.Destroy(_hat); _hat = Hats.Own(Hero, d.Hat, d.Id); }
        public void Destroy() { Seq.Clear(); Hud.Destroy(); Adhd.Destroy(); Fx.Clear(); Clock.Reset(); Kit.Bend(0, 0, 0); Object.Destroy(_root.gameObject); Slots.Sweep(); }

        public string Music => Plan.Law == Law.Disco ? "dance" : Plan.District == District.Village || Plan.District == District.Market ? "music_village" : Plan.District == District.Night || Plan.District == District.Space ? "music_night" : "music";
        public void Begin() { State = Mode.Run; _yaw = 180; _relT = -1.8f; Hud.Show(true); Hud.Gest(Gesture.Hold, 0); Hero.Play(Clip.Run, 0.12f); Speed = 5; Hud.Say("start", 2); Hero.Punch(3); Sfx.Play("whoosh", 0.7f); Hud.Title(LevelGenerator.Name(Plan.District), LevelGenerator.Name(Plan.Law)); App.Give(Feat.Step); Sfx.Track(Music); if (_lads.Count > 0) App.Give(Feat.Crew); }

        /// <summary>Нет ли впереди важного на ближайшие метры (чтобы задания не мешали выбору).</summary>
        public bool Clear(float ahead) { foreach (var i in Plan.Items) if (i.Kind != ItemKind.Coins && i.Kind != ItemKind.Red && !(i.Kind == ItemKind.Exit && i.Used) && i.Z + i.Len > Z - 2 && i.Z < Z + ahead) return false; return true; }
        public void AddCoins(int n) { St.Coins += n * CoinWorth; App.Task(TaskKind.Coins, n); }
        public int Visited; float _idle; /// <summary>Сколько мест посетил за забег.</summary>
        void Loiter(float dt) { if (State != Mode.Run && State != Mode.Roam || Mathf.Abs(Speed) > 0.4f || Phoning) { _idle = 0; return; } _idle += dt; if (_idle < 1) return; _idle -= 1; App.Task(TaskKind.Stand); }

        // ================================================================= кадр
        float _rise;
        public void Tick()
        {
            float dt = Clock.Dt, z0 = Z, x0 = X; _coinsFrame = _jumpsFrame = 0; Timers(dt); if (State == Mode.Run) Run(dt); else if (State == Mode.Roam) Roam(dt); Seq.Tick(); if (State == Mode.Run || State == Mode.Flight || State == Mode.Roam) Fx.Drift = new Vector3(State == Mode.Roam ? X - x0 : 0, 0, Mathf.Clamp(Z - z0, -2, 2));
            if (_rise < 1) { _rise = State == Mode.Ready ? 0 : Mathf.Min(1, _rise + dt * 2.2f); foreach (var g in _gates) g.Rise(_rise); foreach (var r in _reds) r.Hidden = _rise <= 0; }
            foreach (var g in _gates) if (g.Item.Z > Z - 8 && g.Item.Z < Z + 80) g.Tick(Z); bool calm = _danceT > 0 || _ghostT > 0; foreach (var r in _reds) r.Tick(Z, X, St.Power, calm, _danceT > 0); foreach (var c in _coins) c.Tick(Z); foreach (var s in _spins) s.Tick(); foreach (var o in _obs) o.Tick(dt); foreach (var g in Gigs) g.Tick(); Cannon.Tick(); Track.Tick(Z); Yard.Tick();
            Missions(dt); Adhd.Tick(); if (State == Mode.Run || State == Mode.Ready || State == Mode.Hang || State == Mode.Roam) Place(); LadsTick(dt); PhoneTick(dt); Hero.Tick(dt); Number(dt); if (State == Mode.Run || State == Mode.Ready) Look(false); Hud.Tick(St.Coins, Z / Plan.Length); Fx.Tick(); Bending(dt);
        }
        void Timers(float dt)
        {
            _hurtT -= dt; _drunkT -= dt; _backT -= dt; _slipT -= dt; _slowT -= dt; KickT -= dt; _moonT -= dt; if (_flatT > 0) { _flatT -= dt; Hero.Flat = Mathf.Clamp01(_flatT * 5); if (_flatT <= 0) { Hero.Flat = 0; Hero.Punch(-8); Sfx.Play("boing"); Hero.Play(Clip.Run, 0.1f); } } if (_ghostT > 0) { _ghostT -= dt; bool vis = _ghostT < 0 || _ghostT < 1 && (int)(_ghostT * 12) % 2 == 0; Hero.Skin = vis; } DanceTick(dt); RideTick(dt); FeverTick(dt); Loiter(dt);
        }
        /// <summary>Мир изгибается только на дороге: повороты и холмы плавно сменяются по ходу.</summary>
        void Bending(float dt)
        {
            float k = State == Mode.Run || State == Mode.Hang ? Mathf.Clamp01((Plan.Length - Z - 12) / 40) : State == Mode.Ready ? 0 : 0; _bend = Mathf.MoveTowards(_bend, k, dt * (k > _bend ? 0.8f : 2.5f)); float a = Z * Plan.BendFreq; Kit.Bend(Plan.BendX * Mathf.Sin(a + 0.6f) * _bend, Plan.BendY * (0.55f + 0.45f * Mathf.Cos(a * 0.8f)) * _bend, C.C.transform.position.z);
        }

        // ================================================================= телефон в руке
        GameObject _phone; float _ph; bool _phSaid; public bool Phoning => App.Phone.Open && (State == Mode.Run || State == Mode.Roam || State == Mode.Ready);
        /// <summary>Правая рука держит телефон сбоку от головы (так его видно и со спины), взгляд — в экран, под ноги не смотрит никто.</summary>
        void PhoneTick(float dt)
        {
            bool hand = Phoning && _danceT <= 0 && _rideT <= 0 && _flatT <= 0 && _flip <= 0 && !Up; if (Phoning && !_phSaid && State != Mode.Ready) { _phSaid = true; Hud.Say("phone", 1); } if (!Phoning) _phSaid = false; float was = _ph; _ph = Mathf.MoveTowards(_ph, hand ? 1 : 0, Mathf.Max(dt, Clock.Udt) * 5); if (_ph <= 0) { if (was > 0) { Hero.Hands[1].On = false; Hero.LookTilt = 0; Hero.Look = 0; if (_phone) _phone.SetActive(false); } return; }
            if (!_phone) { _phone = Kit.Obj("phone", _root, RedView.Player(), Kit.Clay); } _phone.SetActive(_ph > 0.35f); float s = Hero.Scale; var t = Hero.tr; var at = t.TransformPoint(new Vector3(0.66f, 1.22f, 0.24f)); Hero.ReachTo(1, at, t.rotation * new Vector3(0.7f, -1, -0.1f), Ease.InOut(_ph)); Hero.LookTilt = 9 * _ph; Hero.Look = 34 * _ph;
            _phone.transform.localScale = Vector3.one * (0.80f * s); _phone.transform.position = Hero.HandT(1).position + t.rotation * new Vector3(0, 0.20f, 0.02f) * s; _phone.transform.rotation = t.rotation * Quaternion.Euler(24, 20, -8);
        }
        void Place() { Hero.tr.position = new Vector3(X, Y + RideY, Z); Hero.tr.rotation = Quaternion.Euler(0, _yaw + (_backT > 0 ? 180 : 0), 0); if (_rideT > 0 && _scoot) _scoot.transform.SetPositionAndRotation(new Vector3(X, Y + (_mount > 0 ? RideY - Mounts[_mount].seat : 0), Z), Quaternion.Euler(_mount > 0 && _ground ? 7 * Mathf.Sin(Clock.Now * 12) : 0, _yaw, 0)); }
        void Number(float dt)
        {
            if (St.Power != _shownPower) { if (_shownPower >= 0) _powerPop = 1; _shownPower = St.Power; _power.Set(St.Power.ToString()); if (!St.Dead) Grow(); } _powerPop = Mathf.MoveTowards(_powerPop, 0, dt * 3.5f); Kit.See(new Vector3(X, Y + 0.9f, Z), State == Mode.Roam || State == Mode.Leap); bool on = State == Mode.Run || State == Mode.Hang || State == Mode.Leap; _power.Active = on; if (!on) { Fx.Avoid = new Vector3(0, -99, 0); return; }
            float s = (1 + 0.45f * Ease.InOut(_powerPop)) * Mathf.Clamp(Vector3.Distance(C.C.transform.position, Hero.HeadPos) / 10.5f, 0.4f, 1.3f); _power.tr.position = Hero.HeadPos + new Vector3(0, (0.62f + 0.28f * (Hero.MutGoal[0] - 1) + (_hat || _mutHat ? 0.22f : 0)) * Hero.Scale + 0.12f, 0); _power.tr.rotation = C.C.transform.rotation; _power.tr.localScale = new Vector3(s, s, s); Fx.Avoid = _power.tr.position;
        }
        float _sizeMut = 1; void Grow() { float k = Mathf.Log(Mathf.Max(1, St.Power), 2) / 8f; Hero.Scale = Mathf.Clamp((0.92f + 0.42f * k) * _sizeMut, 0.62f, 1.75f); }

        /// <summary>За героем кто-то гонится: камера отъезжает. Ставится заново каждый кадр.</summary>
        public bool Chase; float _chase;
        /// <summary>Камера трассы: высоко сзади, дорога заполняет экран, герой в нижней трети — ракурс ролика. В меню смотрит герою в лицо.</summary>
        void Look(bool snap)
        {
            if (State == Mode.Ready) { App.MenuCam(C, new Vector3(X, 0, Z), snap); return; } float side = 0; var e = Track.ExitAt(Z, 16); if (e != null) side = e.Side * 1.5f * Mathf.Clamp01((Z - e.Z + 16) / 12); float s = Mathf.Lerp(1, Hero.Scale, 0.5f), over = Mathf.Clamp(_over, 0, 1) * Mathf.Sign(TX) * 0.9f, still = Mathf.Clamp01((_stopT - 1.2f) / 1.5f), up = Mathf.Max(0, Y);
            Vector3 p = new Vector3(X * 0.55f + side * 0.4f + over, Mathf.Lerp(6.7f * s, 4.4f * s, still) + up * 0.62f, Z - Mathf.Lerp(7.6f, 6.2f, still) * s - up * 0.35f), l = new Vector3(X * 0.42f + side + over, 0.8f + up * 0.55f, Z + Mathf.Lerp(6.4f, 2.4f, still)); float fov = _rideT > 0 ? 63 : 55; C.Roll = Mathf.Clamp(-_vx * 0.28f, -2.4f, 2.4f); { float bz = 0; foreach (var r in _reds) if (r.Item.Boss && !r.Done && r.Pos.z > Z) bz = Mathf.Max(bz, Mathf.Clamp01((20 - r.Pos.z + Z) / 16)); if (bz > 0) { float k = Ease.InOut(bz); p += new Vector3(X * 0.25f + 0.9f * k, -2.3f * k * s, 1.5f * k); l.y += 0.55f * k; fov -= 4 * k; } } /* перед тренером камера опускается к плечу */ if (_lead > 0) { float k = Ease.InOut(1 - _lead / _leadAll); _lead -= Clock.Dt; p = Vector3.Lerp(new Vector3(X + 1.5f, 0.85f, Z - 3.1f * s), p, k); l = Vector3.Lerp(new Vector3(X, 1.25f * s, Z + 3), l, k); fov = Mathf.Lerp(48, fov, k); }
            _chase = Mathf.MoveTowards(_chase, Chase ? 1 : 0, Clock.Dt * 1.5f); Chase = false; if (_chase > 0) { float k = Ease.InOut(_chase); p = Vector3.Lerp(p, new Vector3(X * 0.45f, 9.6f * s, Z - 14.2f * s), k); l = Vector3.Lerp(l, new Vector3(X * 0.4f, 0.4f, Z + 1.4f), k); } // сзади катится шар — камера отъезжает, чтобы его было видно
            C.Set(p, l, fov, _lead > 0 ? 14 : 9); if (snap) C.Snap();
        }

        // ================================================================= изменения героя
        public void Mutate(Mut m)
        {
            switch (m)
            {
                case Mut.Glasses: if (!_glasses) _glasses = Hats.Glasses(Hero); break; case Mut.Buff: Hero.MutGoal[3] = 1.55f; break; case Mut.Belly: Hero.MutGoal[4] = Mathf.Min(2.6f, Hero.MutGoal[4] + 0.9f); break; case Mut.BigHead: Hero.MutGoal[0] = 1.65f; break; case Mut.BigHands: Hero.MutGoal[1] = 2.5f; break; case Mut.Feet: case Mut.BigFeet: Hero.MutGoal[2] = 2.1f; break; case Mut.LongNeck: Hero.MutGoal[5] = 0.55f; break;
                case Mut.Giant: _sizeMut = 1.3f; Grow(); break; case Mut.Tiny: _sizeMut = 0.68f; Grow(); break; case Mut.Crown: TopHat(Hat.Crown); break; case Mut.Pigeon: TopHat(Hat.Pigeon); Sfx.Play("coo"); break; case Mut.Drunk: _drunkT = 4.5f; Hero.Feel(Mood.Dizzy, 4); break; case Mut.Lag: _lagT = 1.5f; Sfx.Play("error", 0.6f); break; case Mut.Backwards: _backT = 5; break; case Mut.Jelly: Hero.JellyAmp = 0.13f; Sfx.Play("boing"); break;
                case Mut.FakeWin: Adhd.FakeWin(); break; case Mut.Ad: if (!App.Save.calm) Adhd.Ad(); break; case Mut.Ball: Adhd.Ball(); break; case Mut.Party: Fx.Confetti(Hero.HeadPos + Vector3.up, 60, 8, 2); Sfx.Play("horn", 0.7f); break; case Mut.MoreGates: More(); break;
                case Mut.Dance: StartDance(6.4f); break; case Mut.Flock: Adhd.Flock(); break; case Mut.Ghost: _ghostT = 6; Hero.Skin = false; Sfx.Play("whoosh", 0.6f, 0.7f); break; case Mut.Crew: AddLad(); AddLad(); Hud.Say("crew", 3); App.Give(Feat.Crew); break; case Mut.Moon: _moonT = 9; Launch(9, false); break; case Mut.Chat: Adhd.Chat(); break; case Mut.Errors: Adhd.Errors(); break; case Mut.Flips: Launch(10.5f, true); break;
                case Mut.Random: { var pool = new[] { Mut.BigHead, Mut.BigHands, Mut.BigFeet, Mut.LongNeck, Mut.Belly, Mut.Jelly, Mut.Backwards, Mut.Crown }; int n = R.Int(2, 4); for (int i = 0; i < n; i++) Mutate(R.Pick(pool)); break; }
            }
        }
        void TopHat(Hat h) { if (_mutHat) Object.Destroy(_mutHat); if (_hat) _hat.SetActive(false); _mutHat = Hats.Make(Hero, h); Hero.Punch(3); }
        public void DropHat() { if (_mutHat) { Object.Destroy(_mutHat); _mutHat = null; } if (_hat) _hat.SetActive(true); Hero.Punch(3); }
        /// <summary>«Ещё ворота»: впереди вырастает новая пара, если есть место.</summary>
        void More()
        {
            if (_more >= 3) return; float z = Z + 10.5f; foreach (var i in Plan.Items) if (i.Kind != ItemKind.Coins && !(i.Kind == ItemKind.Exit && i.Used) && i.Z + i.Len > z - 5 && i.Z < z + 4) return; _more++;
            var ids = new[] { "more", "nothing", "sock_l", "sock_r", "left", "right", "jelly", "feet" }; string a = R.Pick(ids), b; do b = R.Pick(ids); while (b == a); var it = new LevelItem { Kind = ItemKind.Gates, Z = z, L = GateCatalog.Offer(a, St.Power * 0.6f, R), R = GateCatalog.Offer(b, St.Power * 0.6f, R) }; var g = new GateView(_root, it); _gates.Add(g); Tween.Go(0.35f, k => { if (g.tr) g.tr.localScale = new Vector3(1, Mathf.Max(0.02f, Ease.Back(k)), 1); }); Sfx.Play("boing", 0.7f);
        }

        // ================================================================= пацаны рядом: каждый один раз заступится
        sealed class Lad { public Body B; public Vector3 P, V; public bool Off; public float T, Yaw; }
        LevelItem _hang; readonly List<Lad> _lads = new List<Lad>(); static readonly int[] LadBody = { 0xFFC9A3, 0xF0B48A, 0xFFD9BC }, LadShirt = { 0x35C977, 0xFFC62E, 0xF2F2F2 }, LadShorts = { 0x22315F, 0x22315F, 0x2F5BE8 }; public int Lads { get { int n = 0; foreach (var l in _lads) if (!l.Off) n++; return n; } }
        public static Body MakeLad(Transform root, int i, float scale = 1) { var b = new Body(root, Palette.Hex(LadBody[i % 3]), 1); if (!b.Costume("lad" + (i % 3 + 1))) b.Wear(LadShirt[i % 3], LadShorts[i % 3]); Kit.Obj("face", b.HeadT, Face.Plain(2), Kit.Clay, Vector3.zero, false); Hats.Own(b, i % 3 == 0 ? Hat.Cap : i % 3 == 1 ? Hat.Bucket : Hat.Ushanka, "lad" + (i % 3 + 1)); b.Scale = scale; return b; }
        public void AddLad() { int n = Lads; if (n >= 4) return; var l = new Lad { B = MakeLad(_root, _lads.Count, 0.92f), P = new Vector3(X, 0, Z - 3) }; l.B.Play(Clip.Run, 0); _lads.Add(l); }
        void LadsTick(float dt)
        {
            int i = 0; bool on = State == Mode.Run || State == Mode.Hang; foreach (var l in _lads)
            {
                if (l.Off) { l.T += dt; if (l.T > 2) { if (l.B.go.activeSelf) l.B.go.SetActive(false); continue; } l.V.y -= 22 * dt; l.P += l.V * dt; l.B.FlipX += 500 * dt; l.B.tr.position = l.P; l.B.Tick(dt); continue; }
                if (l.B.go.activeSelf != on) { l.B.go.SetActive(on); if (on) l.P = new Vector3(X, 0, Z - 4); } if (!on) continue; bool hang = State == Mode.Hang && _hang != null; float k = i % 2 == 0 ? -1 : 1, yaw; Vector3 goal; LevelItem over = null; float m0 = l.P.z;
                if (hang) goal = new Vector3(Mathf.Clamp(X + k * (1.35f + 0.75f * (i / 2)), -Track.W + 0.4f, Track.W - 0.4f), 0, _hang.Z + _hang.Len + 1.15f + 0.45f * (i / 2)); // герой повис — пацаны уже на том краю и болеют за него
                else { goal = new Vector3(Mathf.Clamp(X + k * (1.15f + 0.35f * (i / 2)), -Track.W + 0.4f, Track.W - 0.4f), 0, Z - 1.5f - 0.9f * (i / 2) - 0.4f * (i % 2)); foreach (var g in _gaps) if (goal.z > g.Z - 3.5f && goal.z < g.Z + g.Len) { if (g.Kind == ItemKind.Bridge) { float c = g.N > 1 && Mathf.Abs(X + g.X) < Mathf.Abs(X - g.X) ? -g.X : g.X; goal.x = c + k * 0.25f; goal.z = Z - 1.5f - 1.05f * i; } else if (goal.z > g.Z && _ground) goal.z = g.Z + g.Len + 0.5f; } }
                i++; l.P.x = Mathf.Lerp(l.P.x, goal.x, Ease.K(7, dt)); l.P.z = hang ? Mathf.MoveTowards(l.P.z, goal.z, 16 * dt) : Mathf.Lerp(l.P.z, goal.z, Ease.K(11, dt)); foreach (var g in _gaps) if (l.P.z > g.Z && l.P.z < g.Z + g.Len && !(g.Kind == ItemKind.Bridge && Track.OnPlank(g, l.P.x))) over = g; // над пустотой не бегают, её перепрыгивают
                float u = over == null ? 0 : (l.P.z - over.Z) / over.Len; l.P.y = 4 * Mathf.Min(1.7f, 0.22f * (over?.Len ?? 0)) * u * (1 - u); bool there = hang && l.P.z > goal.z - 0.1f, still = Mathf.Abs(l.P.z - m0) < 1.6f * dt; yaw = there ? 180 + k * 12 : Mathf.Clamp((goal.x - l.P.x) * 30, -40, 40); l.Yaw = Mathf.LerpAngle(l.Yaw, yaw, Ease.K(12, dt)); l.B.tr.position = l.P; l.B.tr.rotation = Quaternion.Euler(0, l.Yaw, 0);
                if (over != null) l.B.Play(Clip.Jump, 0.1f); else if (there) l.B.Play(i % 2 == 0 ? Clip.Cheer : Clip.Wave, 0.2f); else if (_danceT > 0) { l.B.Play(Clip.Kazachok, 0.2f); l.B.Time = Sfx.BeatTime * 0.5f; } else l.B.Play(!still && Mathf.Abs(Speed) > 2 ? Clip.Run : Clip.Wave, 0.2f); l.B.Tick(dt);
            }
        }
        /// <summary>Пацан закрывает собой: красный улетает, пацан тоже.</summary>
        bool LadSaves(RedView r) { foreach (var l in _lads) if (!l.Off && l.B.go.activeSelf) { l.Off = true; l.P = r.Pos; l.V = new Vector3(l.P.x > X ? 5 : -5, 9, 9); l.B.Play(Clip.Thrown, 0.05f); Knock(r, 1); Hud.Say("crew_hit", 3); return true; } return false; }
    }
}
