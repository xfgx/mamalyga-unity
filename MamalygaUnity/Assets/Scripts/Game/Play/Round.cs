using System.Collections;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public enum Mode { Ready, Run, Hang, Leap, Gig, Cannon, Flight, Result, Dead }

    /// <summary>Один забег: бег, ворота, красные, съезд на подработку, вис, пушка и танец.</summary>
    public sealed class Round
    {
        public readonly App App; public readonly LevelPlan Plan; public readonly RunState St; public readonly Track Track; public readonly Hud Hud; public readonly Adhd Adhd; public readonly Seq Seq = new Seq(); public readonly Rng R;
        public Mode State = Mode.Ready; public readonly Body Hero; public float X, Y, Z, TX, Speed; readonly Transform _root; public Transform Root => _root;
        readonly List<GateView> _gates = new List<GateView>(); readonly List<RedView> _reds = new List<RedView>(); readonly List<CoinView> _coins = new List<CoinView>(); readonly List<SpinnerView> _spins = new List<SpinnerView>(); readonly List<LevelItem> _hangs = new List<LevelItem>();
        readonly Label _power; int _shownPower = -1; float _powerPop, _hurtT, _drunkT, _lagT, _backT; public readonly Gig Gig; public readonly Cannon Cannon; Cam C => App.Cam; float _yaw, _stepPh; int _coinsFrame; GameObject _glasses, _hat, _mutHat; bool _saidGate; int _more; bool _saidExit;
        public IReadOnlyList<GateView> Gates => _gates; public IReadOnlyList<RedView> Reds => _reds; public IReadOnlyList<CoinView> CoinViews => _coins; public IReadOnlyList<SpinnerView> Spins => _spins;
        public int Mult; public int Payout; public float HeroMinDist = 99;

        public Round(App app, LevelPlan plan)
        {
            App = app; Plan = plan; R = new Rng(plan.Seed * 13 + plan.Number * 101); _root = new GameObject("game").transform; _root.SetParent(app.transform, false); Kit.Apply(Palette.ForLevel(plan.Number), C.C);
            St = new RunState(LevelGenerator.StartPower(app.Save.powerLvl)); Track = new Track(_root, plan); Hero = new Body(_root, Color.white); Dress(app.Save.skin);
            foreach (var it in plan.Items) switch (it.Kind)
                {
                    case ItemKind.Gates: _gates.Add(new GateView(_root, it)); break; case ItemKind.Red: _reds.Add(new RedView(_root, it, St.Power)); break; case ItemKind.Spinner: _spins.Add(new SpinnerView(_root, it)); break; case ItemKind.Hang: _hangs.Add(it); break;
                    case ItemKind.Coins: for (int i = 0; i < it.N; i++) _coins.Add(new CoinView(_root, new Vector3(it.X, 0, it.Z + i * 1.75f))); break;
                    case ItemKind.Exit: Gig = Gig.Make(this, it); break; case ItemKind.Cannon: Cannon = new Cannon(this, it.Z); break;
                }
            _power = new Label(_root, "", Vector3.zero, 0.82f, Color.white, Palette.Hex(0x1A5FD0), 0.36f, false, 4); Hud = new Hud(new Captions(R), plan.Number, app.Pause); Adhd = new Adhd(this, _root, R); Hud.Show(false);
            Hero.Play(Clip.Idle, 0); Place(); Look(true); Tick();
        }
        public void Dress(int skin) { var d = SkinCatalog.All[skin]; Hero.Color = new Color(d.R, d.G, d.B); if (_hat) Object.Destroy(_hat); _hat = Hats.Make(Hero, d.Hat); }
        public void Destroy() { Seq.Clear(); Hud.Destroy(); Adhd.Destroy(); Fx.Clear(); Clock.Reset(); Object.Destroy(_root.gameObject); }

        public void Begin() { State = Mode.Run; Hud.Show(true); Hero.Play(Clip.Run, 0.12f); Speed = 5; Hud.Say("start", 2); Hero.Punch(3); Sfx.Play("whoosh", 0.7f); }

        /// <summary>Нет ли впереди важного на ближайшие метры (чтобы задания не мешали выбору).</summary>
        public bool Clear(float ahead) { foreach (var i in Plan.Items) if ((i.Kind == ItemKind.Gates || i.Kind == ItemKind.Hang || i.Kind == ItemKind.Cannon || (i.Kind == ItemKind.Exit && !i.Used)) && i.Z > Z - 2 && i.Z < Z + ahead) return false; return true; }
        public void AddCoins(int n) { St.Coins += n; }

        // ================================================================= кадр
        public void Tick()
        {
            float dt = Clock.Dt, z0 = Z; _coinsFrame = 0; if (State == Mode.Run) Run(dt); Seq.Tick(); if (State == Mode.Run || State == Mode.Flight) Fx.Drift = new Vector3(0, 0, Mathf.Clamp(Z - z0, 0, 2));
            foreach (var g in _gates) if (g.Item.Z > Z - 8 && g.Item.Z < Z + 80) g.Tick(Z); foreach (var r in _reds) r.Tick(Z, X, St.Power); foreach (var c in _coins) c.Tick(Z); foreach (var s in _spins) s.Tick(); Gig?.Tick(); Cannon.Tick();
            Missions(dt); Adhd.Tick(); if (State == Mode.Run || State == Mode.Ready || State == Mode.Hang) Place(); Hero.Tick(dt); Number(dt); if (State == Mode.Run || State == Mode.Ready) Look(false); Hud.Tick(St.Coins, Z / Plan.Length); Fx.Tick();
        }

        void Place() { Hero.tr.position = new Vector3(X, Y, Z); Hero.tr.rotation = Quaternion.Euler(0, _yaw + (_backT > 0 ? 180 : 0), 0); }
        void Number(float dt)
        {
            if (St.Power != _shownPower) { if (_shownPower >= 0) _powerPop = 1; _shownPower = St.Power; _power.Set(St.Power.ToString()); if (!St.Dead) Grow(); } _powerPop = Mathf.MoveTowards(_powerPop, 0, dt * 3.5f); bool on = State == Mode.Run || State == Mode.Ready || State == Mode.Hang || State == Mode.Leap; _power.Active = on; if (!on) return;
            float s = (1 + 0.45f * Ease.InOut(_powerPop)) * Mathf.Clamp(Vector3.Distance(C.C.transform.position, Hero.HeadPos) / 10.5f, 0.4f, 1.3f); _power.tr.position = Hero.HeadPos + new Vector3(0, (0.62f + 0.28f * (Hero.MutGoal[0] - 1)) * Hero.Scale + 0.12f, 0); _power.tr.rotation = C.C.transform.rotation; _power.tr.localScale = new Vector3(s, s, s);
        }
        float _sizeMut = 1; void Grow() { float k = Mathf.Log(Mathf.Max(1, St.Power), 2) / 8f; Hero.Scale = Mathf.Clamp((0.92f + 0.42f * k) * _sizeMut, 0.62f, 1.75f); }

        /// <summary>Камера трассы: высоко сзади, дорога заполняет экран, герой в нижней трети — ракурс ролика.</summary>
        void Look(bool snap)
        {
            float side = 0; var e = Track.Exit; if (e != null && !e.Used && Z > e.Z - 16 && Z < e.Z + e.Len) side = e.Side * 1.5f * Mathf.Clamp01((Z - e.Z + 16) / 12); float s = Mathf.Lerp(1, Hero.Scale, 0.5f);
            if (State == Mode.Ready) C.Set(new Vector3(1.5f, 2.6f, Z - 5.6f), new Vector3(0.12f, 0.62f, Z + 1.2f), 52, 5); else C.Set(new Vector3(X * 0.55f + side * 0.4f, 7.4f * s + Y * 0.5f, Z - 7.4f * s), new Vector3(X * 0.42f + side, 0.7f, Z + 5.8f), 55, 9); if (snap) C.Snap();
        }

        // ================================================================= бег
        void Run(float dt)
        {
            float max = LevelGenerator.Speed * (_hurtT > 0 ? 0.45f : 1); if (_lagT > 0) { _lagT -= dt; max *= (int)(Clock.Now * 5) % 2 == 0 ? 0.05f : 1.8f; Speed = max; } else Speed = Mathf.MoveTowards(Speed, max, dt * 22); _hurtT -= dt; _drunkT -= dt; _backT -= dt;
            float dx = Touch1.Held && !Clock.Paused ? Touch1.Dx : 0; TX += dx * Track.W * 2 * 1.45f; var e = Track.Exit; bool zone = e != null && !e.Used && Z > e.Z && Z < e.Z + e.Len; float lim = Track.W - 0.42f; TX = Mathf.Clamp(TX, zone && e.Side < 0 ? -Track.W - 1.4f : -lim, zone && e.Side > 0 ? Track.W + 1.4f : lim);
            float px = X, goal = TX + (_drunkT > 0 ? Mathf.Sin(Clock.Now * 4.2f) * 0.75f * Mathf.Min(1, _drunkT) : 0); X = Mathf.Lerp(X, goal, Ease.K(16, dt)); if (!zone) X = Mathf.Clamp(X, -lim, lim); Z += Speed * dt; float vx = dt > 0 ? (X - px) / dt : 0; _yaw = Mathf.Lerp(_yaw, Mathf.Clamp(vx * 5.5f, -38, 38), Ease.K(12, dt)); Hero.Wobble = new Vector2(Mathf.Lerp(Hero.Wobble.x, Mathf.Clamp(-vx * 2.2f, -16, 16) + (_drunkT > 0 ? Mathf.Sin(Clock.Now * 6) * 12 : 0), Ease.K(10, dt)), 0);
            float st = Hero.Time * Clips.RunRate / Mathf.PI; if ((int)st != (int)_stepPh && Hero.Current == Clip.Run && Speed > 6) Fx.Dust(new Vector3(X, 0, Z - 0.1f), 2, 0.7f, 0.5f); _stepPh = st; if (Hero.Current == Clip.Stumble && _hurtT <= 0) Hero.Play(Clip.Run, 0.2f);
            Exits(e, zone); GatesTick(); RedsTick(); CoinsTick(); foreach (var s in _spins) if (s.Item.Z > Z - 4 && s.Item.Z < Z + 4 && s.Hits(X, Z)) { s.Cool = 1.2f; int d = St.HitSpinner(); Fx.Text(Hero.HeadPos + Vector3.up, "–" + d, Palette.Hex(0xFF8A98), 1.1f, 0.9f, null); Ouch("spinner"); }
            int debt = St.CollectDebt(Z); if (debt > 0) { Fx.Text(Hero.HeadPos + Vector3.up, "КРЕДИТ –" + debt, Palette.Hex(0xFF8A98), 0.9f, 1.3f); Hud.Say("debt", 2); Sfx.Play("bad", 0.8f); C.Shake(0.4f); }
            foreach (var h in _hangs) if (!h.Used && Z >= h.Z - 0.5f) { h.Used = true; State = Mode.Hang; Seq.Start(HangCo(h)); return; }
            if (Z >= Plan.Length - 1) { State = Mode.Cannon; Hud.Hint(null); Seq.Start(CannonCo()); }
        }
        void Ouch(string say) { _hurtT = 0.55f; Hero.Play(Clip.Stumble, 0.05f, 1, true); Hero.Punch(4); Sfx.Play("punch"); C.Shake(0.7f); Haptics.Heavy(); Hud.Say(say, 2); if (Hero != null) Fx.Spark(Hero.HeadPos, 10, Color.white, 5); }

        void Exits(LevelItem e, bool zone)
        {
            if (e == null || e.Used) return; if (!_saidExit && Z > e.Z - 13) { _saidExit = true; Hud.Say(e.Gig == GigKind.Pvz ? "exit_pvz" : e.Gig == GigKind.Bus ? "exit_bus" : "exit_kvass", 2); Hud.Hint(e.Side < 0 ? "« ПРЫГАЙ!" : "ПРЫГАЙ! »"); }
            if (_saidExit && Z > e.Z + e.Len) { Hud.Hint(null); e.Used = true; Gig.Skip(); return; } if (zone && X * e.Side > Track.W - 0.12f) { e.Used = true; Hud.Hint(null); State = Mode.Leap; Seq.Start(LeapCo(e)); }
        }

        void GatesTick()
        {
            for (int i = 0; i < _gates.Count; i++)
            {
                var g = _gates[i]; if (g.Passed) continue; float d = g.Item.Z - Z; if (d < 21 && !g.Seen) { g.Seen = true; bool lg = g.Item.L.Def.Good, rg = g.Item.R.Def.Good, my = g.Item.L.Def.Op == GateOp.Mystery || g.Item.R.Def.Op == GateOp.Mystery; Hud.Say(my ? "mystery" : lg && rg ? "two_good" : !lg && !rg ? "two_bad" : "good_bad", 1); }
                if (d > 0.1f) continue; int side = X < 0 ? 0 : 1; g.Pick(side); Enter(side == 0 ? g.Item.L : g.Item.R, g.Item.Z);
            }
        }
        void Enter(GateOffer o, float z)
        {
            int delta = St.ApplyGate(o, z); var at = Hero.HeadPos + new Vector3(0, 0.9f, 0); bool good = delta >= 0; Fx.Text(at, delta == 0 ? "НИЧЕГО" : (o.Def.Op == GateOp.Mul ? "×" + o.Value : (good ? "+" : "–") + Mathf.Abs(delta)), good ? Color.white : Palette.Hex(0xFF8A98), 1.1f, 1.0f); Sfx.Play(good ? "good" : "bad", 0.8f); Hero.Punch(good ? 5 : -4); C.Punch(good ? 5 : -3); if (good) Haptics.Medium(); else { Haptics.Heavy(); C.Shake(0.35f); } if (o.Def.Op == GateOp.Mul) Fx.Confetti(Hero.HeadPos, 26, 6);
            Hud.Say(o.Def.Say, 2); Mutate(o.Def.Mut); _saidGate = true;
        }

        public void Mutate(Mut m)
        {
            switch (m)
            {
                case Mut.Glasses: if (!_glasses) _glasses = Hats.Glasses(Hero); break; case Mut.Buff: Hero.MutGoal[3] = 1.55f; break; case Mut.Belly: Hero.MutGoal[4] = Mathf.Min(2.6f, Hero.MutGoal[4] + 0.9f); break; case Mut.BigHead: Hero.MutGoal[0] = 1.65f; break; case Mut.BigHands: Hero.MutGoal[1] = 2.5f; break; case Mut.BigFeet: Hero.MutGoal[2] = 2.1f; break; case Mut.LongNeck: Hero.MutGoal[5] = 0.55f; break;
                case Mut.Giant: _sizeMut = 1.3f; Grow(); break; case Mut.Tiny: _sizeMut = 0.68f; Grow(); break; case Mut.Crown: TopHat(Hat.Crown); break; case Mut.Pigeon: TopHat(Hat.Pigeon); Sfx.Play("coo"); break; case Mut.Drunk: _drunkT = 4.5f; break; case Mut.Lag: _lagT = 1.5f; Sfx.Play("error", 0.6f); break; case Mut.Backwards: _backT = 5; break; case Mut.Jelly: Hero.JellyAmp = 0.13f; Sfx.Play("boing"); break;
                case Mut.FakeWin: Adhd.FakeWin(); break; case Mut.Ad: if (!App.Save.calm) Adhd.Ad(); break; case Mut.Ball: Adhd.Ball(); break; case Mut.Party: Fx.Confetti(Hero.HeadPos + Vector3.up, 60, 8, 2); Sfx.Play("horn", 0.7f); break; case Mut.MoreGates: More(); break;
                case Mut.Random: { var pool = new[] { Mut.BigHead, Mut.BigHands, Mut.BigFeet, Mut.LongNeck, Mut.Belly, Mut.Jelly, Mut.Backwards, Mut.Crown }; int n = R.Int(2, 4); for (int i = 0; i < n; i++) Mutate(R.Pick(pool)); break; }
            }
        }
        void TopHat(Hat h) { if (_mutHat) Object.Destroy(_mutHat); if (_hat) _hat.SetActive(false); _mutHat = Hats.Make(Hero, h); Hero.Punch(3); }
        /// <summary>«Ещё ворота»: впереди вырастает новая пара, если есть место.</summary>
        void More()
        {
            if (_more >= 3) return; float z = Z + 10.5f; foreach (var i in Plan.Items) if (i.Kind != ItemKind.Coins && !i.Used && i.Z > z - 5 && i.Z < z + 4) return; var ex = Track.Exit; if (ex != null && !ex.Used && z > ex.Z - 4 && z < ex.Z + ex.Len) return; _more++;
            var ids = new[] { "more", "nothing", "sock_l", "sock_r", "left", "right", "jelly", "feet" }; string a = R.Pick(ids), b; do b = R.Pick(ids); while (b == a); var it = new LevelItem { Kind = ItemKind.Gates, Z = z, L = GateCatalog.Offer(a, St.Power * 0.6f, R), R = GateCatalog.Offer(b, St.Power * 0.6f, R) }; var g = new GateView(_root, it); _gates.Add(g); Tween.Go(0.35f, k => { if (g.tr) g.tr.localScale = new Vector3(1, Mathf.Max(0.02f, Ease.Back(k)), 1); }); Sfx.Play("boing", 0.7f);
        }

        void RedsTick()
        {
            foreach (var r in _reds)
            {
                if (r.Done) continue; float s = r.Body.Scale; if (Mathf.Abs(r.Pos.z - Z) > 0.55f + 0.3f * s || Mathf.Abs(r.Pos.x - X) > 0.36f * s + 0.32f * Hero.Scale) continue; int n = r.Item.N; var res = St.HitRed(n); var at = r.Pos + new Vector3(0, 1.4f * s, 0);
                if (res == HitResult.Won) { r.Throw(r.Pos.x >= X ? 1 : -1); Fx.Text(Hero.HeadPos + Vector3.up * 0.9f, "+" + Mathf.Max(1, (n + 3) / 4), Color.white, 0.85f, 0.7f); Fx.Spark(at, r.Item.Boss ? 26 : 12, Color.white, 7, 0.16f); Sfx.Play("punch", 1, r.Item.Boss ? 0.7f : 1.05f); C.Shake(r.Item.Boss ? 0.9f : 0.45f); C.Punch(4); Haptics.Medium(); Clock.Slow(r.Item.Boss ? 0.15f : 0.35f, r.Item.Boss ? 0.32f : 0.07f); Hud.Say("win_hit", r.Item.Boss ? 2 : 1); if (r.Item.Boss) { Fx.Confetti(at, 40, 8); AddCoins(5); } continue; }
                r.PassThrough(); Fx.Text(Hero.HeadPos + Vector3.up * 0.9f, "–" + Mathf.Max(1, (n + 1) / 2), Palette.Hex(0xFF8A98), 1.2f); if (res == HitResult.Dead) { Die(); return; } Ouch("hurt");
            }
        }
        void CoinsTick() { foreach (var c in _coins) { if (c.Taken || Mathf.Abs(c.Pos.z - Z) > 0.75f || Mathf.Abs(c.Pos.x - X) > 0.85f + 0.2f * Hero.Scale) continue; c.Taken = true; _coinsFrame++; AddCoins(1); Sfx.Coin(); Haptics.Light(); Fx.Spark(c.Pos + Vector3.up * 0.5f, 4, Ui.Gold, 3.4f, 0.10f); } }

        void Missions(float dt)
        {
            var m = Hud.Mission; if (m == null) return; if (State != Mode.Run) { Hud.EndMission(false); return; } m.Tick(dt, X / Track.W, Touch1.Held ? Touch1.Dx : 0, _coinsFrame); if (m.State == MissionState.Active) return; bool ok = m.State == MissionState.Done; Hud.EndMission(ok); if (ok) { St.Missions++; AddCoins(m.Reward); Fx.Text(Hero.HeadPos + Vector3.up * 1.2f, "+" + m.Reward + " 🌽", Ui.Gold, 1.1f, 1.1f); Fx.Confetti(Hero.HeadPos, 22, 6); Haptics.Medium(); } Hud.Say(ok ? "mission_ok" : "mission_fail", 1);
        }

        void Die()
        {
            State = Mode.Dead; Clock.Slow(0.25f, 0.5f); Hero.Play(Clip.Lie, 0.1f); Hero.Wobble = Vector2.zero; Sfx.Play("punch", 1, 0.8f); Haptics.Heavy(); C.Shake(1); Hud.Say("dead", 5, 2.4f); Hud.Hint(null); Fx.Dust(new Vector3(X, 0, Z), 10, 4); Seq.Start(DeadCo());
        }
        IEnumerator DeadCo() { C.Set(new Vector3(X + 1.6f, 4.4f, Z - 3.6f), new Vector3(X, 0.2f, Z + 0.6f), 50, 4); yield return 0.35f; Sfx.Play("fail", 0.8f); yield return 1.1f; App.ShowDead(); }

        // ================================================================= вис
        public int HangTaps; public float HangLeft;
        IEnumerator HangCo(LevelItem h)
        {
            float z0 = Z, x0 = X, z1 = h.Z + h.Len - 0.27f, s = Hero.Scale, yh = -1.62f * s, t = 0; Hud.Say("hang", 2); _backT = 0; _yaw = 0; Hero.Wobble = Vector2.zero; Hero.Play(Clip.Leap, 0.08f); Sfx.Play("whoosh"); Hero.Punch(-4); TX = Mathf.Clamp(TX, -Track.W + 0.9f, Track.W - 0.9f); float x1 = TX;
            while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.62f); Z = Mathf.Lerp(z0, z1, t); X = Mathf.Lerp(x0, x1, t); Y = Mathf.Lerp(0, yh, t) + 4 * 1.5f * t * (1 - t); if (t > 0.7f && Hero.Current != Clip.Hang) Hero.Play(Clip.Hang, 0.1f); C.Set(new Vector3(X * 0.6f, 4.2f, Z - 7.2f), new Vector3(X, -0.4f, Z + 1.5f), 54, 7); yield return null; }
            Sfx.Play("thud"); C.Shake(0.45f); Haptics.Medium(); Hud.Hint("ТАПАЙ!", true); HangTaps = 0; HangLeft = 3.1f; float up = 0;
            while (HangLeft > 0)
            {
                HangLeft -= Clock.Dt; up = Mathf.MoveTowards(up, 0, Clock.Dt * 1.5f); if (Touch1.Down) { HangTaps++; up = 0.42f; Hero.Play(Clip.PullUp, 0.04f, 1, true); int p = HangTaps <= 12 ? St.AddPower(0.03f, 1) : 0; if (p > 0) Fx.Text(Hero.HeadPos + new Vector3(Fx.R(-0.5f, 0.5f), 0.7f, 0), "+" + p, Color.white, 0.95f, 0.6f); Sfx.Play("pop", 0.8f, 0.8f + 0.06f * Mathf.Min(HangTaps, 14)); Haptics.Light(); C.Punch(2); }
                if (Hero.Current == Clip.PullUp && Hero.Time > 0.45f) Hero.Play(Clip.Hang, 0.12f); s = Hero.Scale; Y = -1.62f * s + up * s; Hands(z1); C.Set(new Vector3(X * 0.5f + 1.5f, 2.0f, Z - 7.0f), new Vector3(X, -0.85f, Z), 52, 5); yield return null;
            }
            Hud.Hint(null); Hud.Say(HangTaps > 2 ? "hang_done" : "miss", 2); Hero.Release(); Hero.Play(Clip.Climb, 0.12f); Sfx.Play("whoosh", 0.8f); float y0 = Y; t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.42f); Y = Mathf.Lerp(y0, 0, Ease.Out(t * 1.15f)) + 0.5f * Mathf.Sin(t * Mathf.PI); Z = Mathf.Lerp(z1, z1 + 1.3f, t * t); yield return null; }
            Y = 0; TX = X; Hero.Play(Clip.Run, 0.12f); Speed = 6; State = Mode.Run; Fx.Dust(new Vector3(X, 0, Z), 8); Sfx.Play("thud", 0.6f);
        }
        void Hands(float z1) { for (int i = 0; i < 2; i++) { float k = i == 0 ? -1 : 1; Hero.ReachTo(i, new Vector3(X + k * (0.40f + 0.12f * (Hero.MutGoal[0] - 1)) * Hero.Scale, 0.06f, z1 + 0.10f), new Vector3(k, -0.3f, -0.5f), 1); } }

        // ================================================================= прыжок с трассы и подработка
        IEnumerator LeapCo(LevelItem e)
        {
            _backT = 0; _drunkT = 0; _lagT = 0; _yaw = 0; var a = new Vector3(X, 0, Z); var b = Gig.Landing; b.z = Mathf.Max(b.z, Z + 10); float t = 0, yaw = 0; Hero.Wobble = Vector2.zero; Hero.Play(Clip.Leap, 0.1f); Clock.Slow(0.42f, 0.75f); Sfx.Play("whoosh"); Hud.Say("leap", 4, 0.8f); Haptics.Medium(); bool said = false;
            while (t < 1)
            {
                t = Mathf.Min(1, t + Clock.Dt / 0.98f); var p = Vector3.Lerp(a, b, t); p.y = Mathf.Lerp(0, b.y, t) + 4 * 2.3f * t * (1 - t); X = p.x; Y = p.y; Z = p.z; if (t > 0.45f && !said) { said = true; Hud.Say("leap2", 4, 1.1f); } if (t > 0.72f) Hero.Play(Clip.Fall, 0.15f); yaw = Mathf.Lerp(e.Side * 40, 0, t); Hero.tr.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
                C.Set(new Vector3(Mathf.Lerp(X, a.x, 0.45f), Mathf.Max(p.y + 5.2f, 3.6f), Z - 7.6f), p + new Vector3(e.Side * 0.4f, -0.6f, 4.5f), 56, 6); yield return null;
            }
            Hero.Play(Clip.Land, 0.04f); Hero.Punch(6); Fx.Dust(b, 14, 5); Sfx.Play("thud"); C.Shake(0.8f); Haptics.Heavy(); yield return 0.22f; State = Mode.Gig; Hud.Say("why", 2); yield return Gig.Play(); yield return ReturnCo(e);
        }
        IEnumerator ReturnCo(LevelItem e)
        {
            App.Iris(false, 0.28f); yield return 0.32f; Gig.Leave(); Hero.Release(); Z = e.ReturnZ; X = TX = 0; foreach (var g in _gates) if (g.Item.Z < Z - 1) g.Miss(); float t = 0; Hero.Play(Clip.Fall, 0); Hero.Look = 0; _yaw = 0; foreach (var g in _gates) if (g.Item.Z < Z + 24) g.Seen = true;
            Y = 11; Place(); C.Set(new Vector3(0, 7.4f, Z - 7.4f), new Vector3(0, 0.7f, Z + 5.8f), 55, 9); C.Snap(); App.Iris(true, 0.3f); Sfx.Play("whoosh", 0.7f); while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.6f); Y = Mathf.Lerp(11, 0, t * t); Place(); yield return null; }
            Y = 0; Hero.Play(Clip.Land, 0.03f); Hero.Punch(7); Fx.Dust(new Vector3(0, 0, Z), 16, 5); Sfx.Play("thud"); Sfx.Play("boing", 0.5f); C.Shake(0.9f); Haptics.Heavy(); Place(); yield return 0.28f; State = Mode.Run; Speed = 4; Hero.Play(Clip.Run, 0.15f); Hud.Say("back", 2);
        }

        // ================================================================= пушка
        IEnumerator CannonCo()
        {
            Hud.Say("cannon", 2); _backT = 0; _yaw = 0; Hero.Wobble = Vector2.zero; float z0 = Z, x0 = X, t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.45f); Z = Mathf.Lerp(z0, Cannon.Base.z - 2.2f, t); X = Mathf.Lerp(x0, 0, t); Place(); Cannon.LookAim(C, 5); yield return null; }
            Hero.Play(Clip.Tuck, 0.1f); Sfx.Play("whoosh"); t = 0; float s0 = Hero.Scale; var from = Hero.tr.position; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.55f); var p = Vector3.Lerp(from, Cannon.Muzzle, t); p.y += 4 * 1.5f * t * (1 - t); Hero.FlipX = 360 * t; Hero.Scale = Mathf.Lerp(s0, s0 * 0.75f, t); Hero.tr.position = p; Cannon.LookAim(C, 5); yield return null; }
            Hero.FlipX = 0; Hero.go.SetActive(false); Sfx.Play("boing"); Cannon.Punch(); Haptics.Medium(); yield return Cannon.Aim(); Hero.Scale = s0; Hero.go.SetActive(true); State = Mode.Flight; yield return Cannon.Fly(); State = Mode.Result; yield return Dance();
        }

        /// <summary>Финальный танец крупным планом: ладони перед лицом, как в ролике.</summary>
        IEnumerator Dance()
        {
            var p = Hero.tr.position; Hero.tr.rotation = Quaternion.Euler(0, 180, 0); Hero.FlipX = 0; if (Hero.Scale > 1.35f) Hero.Scale = 1.35f; Hero.MutGoal[0] = Mathf.Min(1.08f, Hero.MutGoal[0]); Hero.MutGoal[1] = Mathf.Max(1.75f, Hero.MutGoal[1]); Hero.Play(Clip.Cheer, 0.2f); App.ShowResult(); float t = 0, s = Hero.Scale; bool shame = false; Fx.Confetti(p + new Vector3(0, 3, -1), 70, 8, 3);
            while (true) { t += Clock.Dt; float bt = Sfx.BeatTime * 0.5f; int ph = t < 1.3f ? 0 : 1 + (int)((t - 1.3f) / 4) % 3; if (ph == 1) { if (!shame) { shame = true; Hud.CaptionsOnly(Ui.Top - 330); Hud.Say("shame", 5); } Hero.Play(Clip.HandsFace, 0.25f); Hero.Time = bt; Moves.Shame(Hero, bt); } else { Hero.Release(); if (ph == 2) { Hero.Play(Clip.DanceA, 0.25f); Hero.Time = bt; } if (ph == 3) { Hero.Play(Clip.DanceB, 0.25f); Hero.Time = bt; } } C.Set(p + new Vector3(0.25f * Mathf.Sin(t * 0.7f), 2.15f * s, -4.1f * s), p + new Vector3(0, 0.62f * s, 0), 50, 5); yield return null; }
        }
    }
}
