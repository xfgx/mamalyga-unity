using System.Collections;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Дорога. Держишь палец — бежит и слушается; отпустил — постоит и подумает; тап или смахивание вверх — прыжок, вниз — назад; упёрся в край — спрыгнул гулять.</summary>
    public sealed partial class Round
    {
        float _relT = 9, _stopT, _over, _edgeT, _fy, _iceV, _flip, _flipV, _flipAll, _said, _rainT, _rainFor, _airT; bool _rev, _air2, _ground = true, _stopSaid; readonly System.Collections.Generic.HashSet<object> _seen = new System.Collections.Generic.HashSet<object>(); GameObject _scoot;
        public bool Grounded => _ground; public float Stopped => _stopT; float Lim => Track.W - 0.42f; public bool Reversing => _rev;

        void Run(float dt)
        {
            if (dt <= 0) return; Input_(dt); bool go = !Phoning && (Touch1.Held || _relT < 0.38f); float max = LevelGenerator.Speed * (Plan.Law == Law.Late ? 1.18f : 1) * (_hurtT > 0 ? 0.45f : 1) * (_slowT > 0 ? 0.7f : 1) * (_danceT > 0 ? 0.55f : 1); if (_feverT > 0) max *= 1.16f; if (_rideT > 0) max = 17; if (_flatT > 0) max = 0;
            if (_lagT > 0) { _lagT -= dt; max *= (int)(Clock.Now * 5) % 2 == 0 ? 0.05f : 1.8f; if (go) Speed = max; } float goal = Up ? Phoning ? 0 : _beamTo > 0 ? 15 : LevelGenerator.FlySpeed : Phoning ? _ground ? 0 : Speed : go || _rideT > 0 ? (_rev ? -max * 0.72f : max) : 0; Speed = Mathf.MoveTowards(Speed, goal, dt * (goal == 0 ? 26 : 30));
            Steer(dt); float z0 = Z; Z = Mathf.Max(-12, Z + Speed * dt); Blocks(z0); Air(dt); if (State != Mode.Run) return; Stopping(dt, go); Pose(dt);
            if (Plan.Law == Law.MamaRain || _rainFor > 0) { _rainFor -= dt; if ((_rainT -= dt) < 0) { _rainT = _rainFor > 0 ? 0.13f : 0.42f; var c = AddCoin(new Vector3(R.Range(-3f, 3f), 11, Z + R.Range(9f, 24f))); c.Falling = true; } }
            Exits(); if (State != Mode.Run) return; GatesTick(); RedsTick(); if (State != Mode.Run) return; CoinsTick(dt); foreach (var s in _spins) if (s.Item.Z > Z - 4 && s.Item.Z < Z + 4 && Y < 1.2f && s.Hits(X, Z)) { s.Cool = 1.2f; Bump("spinner", X > s.Item.X ? 1 : -1); }
            int debt = St.CollectDebt(Z); if (debt > 0) { Fx.Text(Hero.HeadPos + Vector3.up, Loc.T("КРЕДИТ –", "LOAN –") + debt, Palette.Hex(0xFF8A98), 0.9f, 1.3f); Hud.Say("debt", 2); Sfx.Play("bad", 0.8f); C.Shake(0.4f); }
            if (Z >= Plan.Length - 1) { State = Mode.Cannon; EndFun(); Hud.Gest(Gesture.None); Seq.Start(CannonCo()); }
        }

        void Input_(float dt)
        {
            if (Clock.Paused) return; if (Up) { _fy = 0; _relT = -0.25f; return; } if (_danceT > 0) { if (Touch1.Down) Beat(); _fy = 0; _relT = 0; return; } if (Touch1.Down) { _fy = 0; } if (Touch1.Held) _relT = 0; else { _relT += dt; if (_rev && _relT > 0.15f) { _rev = false; } }
            _fy = _fy * Mathf.Exp(-9 * dt) + (Touch1.Held || Touch1.Up ? Touch1.Delta.y / Mathf.Max(1, Screen.height) : 0); bool up = _fy > 0.055f; if (Touch1.Tap && Touch1.HeldTime < 0.22f) { up = true; _relT = _stopT > 0.3f ? -0.1f : 0; }
            if (up) { _fy = 0; if (_rev) _rev = false; else Jump(); } else if (_fy < -0.075f && Touch1.Held) { _fy = 0; if (!_rev && _rideT <= 0) { _rev = true; Hud.Say("reverse", 1); App.Give(Feat.Reverse); Hero.Punch(2); } }
        }
        /// <summary>Прыжок; второй раз в воздухе — сальто.</summary>
        void Jump()
        {
            if (_flatT > 0) return; if (_ground || _airT < 0.09f) { Vy = Economy.JumpSpeed(App.Save.jumpLvl) * (Plan.Law == Law.Springs ? 1.35f : 1); _ground = false; _air2 = false; _airT = 1; Y = Mathf.Max(Y, State == Mode.Roam ? Track.GY : 0) + 0.02f; Hero.Play(Clip.Jump, 0.05f, 1, true); Hero.Punch(-4); Sfx.Play("jump", 0.7f); Fx.Dust(new Vector3(X, Y, Z), 5, 2.4f); }
            else if (!_air2) { _air2 = true; Vy = Mathf.Max(Vy, 5.4f); Flip(1, 0.42f); Sfx.Play("whoosh", 0.7f, 1.2f); Hud.Say("flip", 1); } else return; St.Jumps++; App.Task(TaskKind.Jumps); _jumpsFrame++; Haptics.Light(); App.Give(Feat.Jump); App.Learn(9); if (St.Jumps % 6 == 1) Hud.Say("jump", 0);
        }
        void Flip(int n, float dur) { App.Task(TaskKind.Flips); _flipAll = 360 * n; _flip = _flipAll; _flipV = _flipAll / dur; }
        /// <summary>Подбросить: батут на дороге, подарки ворот.</summary>
        public void Launch(float v, bool flips) { if (State != Mode.Run) return; Vy = v; Y = Mathf.Max(Y, 0.02f); _ground = false; _air2 = false; _airT = 1; float T = 2 * v / Gravity; Hero.Play(Clip.Jump, 0.05f, 1, true); if (flips) Flip(Mathf.Max(1, Mathf.RoundToInt(T / 0.62f)), T * 0.92f); Sfx.Play("spring", 0.9f); Haptics.Medium(); C.Punch(6); Hero.Punch(-6); Hero.Feel(Mood.Happy); Fx.Dust(new Vector3(X, 0, Z), 9, 4); }

        void Steer(float dt)
        {
            float dx = Touch1.Held && !Clock.Paused ? Touch1.Dx * (_slipT > 0 ? -0.5f : 1) : 0, px = X; TX = Mathf.Clamp(TX + dx * Track.W * 2 * 1.45f, -Lim - 1.25f, Lim + 1.25f); if (!Touch1.Held) TX = Mathf.MoveTowards(TX, Mathf.Clamp(TX, -Lim, Lim), dt * 6); _over = Mathf.Max(0, Mathf.Abs(TX) - Lim);
            float goal = Mathf.Clamp(TX, -Lim, Lim) + Mathf.Sign(TX) * Mathf.Min(0.34f, _over * 0.5f) + (_drunkT > 0 ? Mathf.Sin(Clock.Now * 4.2f) * 0.75f * Mathf.Min(1, _drunkT) : 0); goal = Mathf.Clamp(goal, -Lim - 0.34f, Lim + 0.34f);
            if (Plan.Law == Law.Ice || _slipT > 0) { _iceV += ((goal - X) * 46 - _iceV * 5.2f) * dt; X += _iceV * dt; if (Mathf.Abs(X) > Lim + 0.34f) { X = Mathf.Sign(X) * (Lim + 0.34f); _iceV *= -0.4f; } } else { X = Mathf.Lerp(X, goal, Ease.K(16, dt)); _iceV = (X - px) / dt; }
            _vx = (X - px) / dt; if (Mathf.Abs(dx) > 0.004f) App.Learn(0, 0.02f);
        }
        float _vx;
        /// <summary>Красным и стенам нет дела, что ты бежишь назад: в пустой разрыв спиной не упасть.</summary>
        void Blocks(float z0) { if (Speed >= 0 || !_ground) return; foreach (var g in _gaps) if (g.Kind == ItemKind.Hang && z0 >= g.Z + g.Len && Z < g.Z + g.Len + 0.25f) { Z = g.Z + g.Len + 0.25f; Speed = 0; } }

        /// <summary>Есть ли под ногами дорога; если нет — какой это разрыв.</summary>
        bool Floor(out LevelItem gap) { gap = null; foreach (var g in _gaps) if (Z > g.Z && Z < g.Z + g.Len) { if (g.Kind == ItemKind.Bridge && Track.OnPlank(g, X)) return true; gap = g; return false; } return true; }
        void Air(float dt)
        {
            if (AloftTick(dt)) return; foreach (var h in _gaps) if (h.Kind == ItemKind.Hang && !h.Used && _ground && Z >= h.Z - 0.5f && Z < h.Z + 1) { Hang(h); return; }
            bool floor = Floor(out var gap); if (_ground) { if (floor) { Y = 0; _airT = 0; return; } _ground = false; _airT = 0; Vy = 0; }
            _airT += dt; Vy -= Gravity * dt; Y += Vy * dt; if (_flip > 0) { _flip = Mathf.Max(0, _flip - _flipV * dt); Hero.FlipX = _flipAll - _flip; } if (Y > 0) return;
            if (floor) { Landed(); foreach (var h in _gaps) if (h.Kind == ItemKind.Hang && !h.Used && Z > h.Z + h.Len) { h.Used = true; Fx.Text(Hero.HeadPos + Vector3.up, Loc.T("ПЕРЕПРЫГНУЛ!", "CLEARED IT!"), Ui.Gold, 1, 1); AddCoins(5); Sfx.Play("good", 0.7f); Hero.Feel(Mood.Happy); } return; }
            if (gap.Kind == ItemKind.Hang) { Hang(gap); return; } if (Y < -0.35f) { State = Mode.Leap; Hud.Say("fall", 3); App.Give(Feat.Fall); EndFun(); Seq.Start(FallCo(gap)); }
        }
        void Hang(LevelItem h) { _hang = h; h.Used = true; State = Mode.Hang; EndFun(); Seq.Start(HangCo(h)); }
        void Landed() { bool hard = Vy < -11; if (Plan.Law == Law.Springs && Vy < -7) { Vy *= -0.52f; Y = 0.02f; _air2 = false; Hero.Punch(6); Sfx.Play("spring", 0.5f, 1.2f); Fx.Dust(new Vector3(X, 0, Z), 5, 3); Hero.Play(Clip.Jump, 0.05f, 1, true); return; } Y = 0; Vy = 0; _ground = true; _flip = 0; Hero.FlipX = 0; Hero.Punch(hard ? 6 : 3); Fx.Dust(new Vector3(X, 0, Z), hard ? 9 : 4, hard ? 4 : 2); Sfx.Play("thud", hard ? 0.6f : 0.25f, 1.2f); if (hard) { C.Shake(0.3f); Haptics.Light(); } }

        void Stopping(float dt, bool go)
        {
            if (go || !_ground || _danceT > 0 || Mathf.Abs(Speed) > 0.3f) { if (go) { _stopT = 0; _stopSaid = false; } return; } if (Phoning) { _stopT = Mathf.Min(_stopT + dt, 5); return; } _stopT += dt; if (_stopT > 0.9f && !_stopSaid) { _stopSaid = true; _said = 0; Hud.Say("stop", 1); App.Give(Feat.Stop); } if (_stopSaid && (_said += dt) > 5.5f) { _said = -3; Hud.Say("stop_long", 1); if (R.Chance(0.5f)) Adhd.Pigeon(); }
        }
        int _peek; float _peekT; // косится на место, мимо которого бежит
        void Pose(float dt)
        {
            _peekT -= dt; if (_ph <= 0) Hero.Look = Mathf.Lerp(Hero.Look, _peekT > 0 ? _peek * 42 : 0, Ease.K(8, dt));
            if (Up) { AloftPose(dt); return; } if (_danceT > 0) { DancePose(dt); return; }
            float tilt = Mathf.Clamp(-_vx * 2.2f, -16, 16); _yaw = Mathf.LerpAngle(_yaw, _rev && Speed < -1 ? 180 - Mathf.Clamp(_vx * 5.5f, -30, 30) : _stopT > 0.5f ? Mathf.MoveTowardsAngle(_yaw, 180, 400 * dt) : Mathf.Clamp(_vx * 5.5f, -38, 38), Ease.K(_stopT > 0.5f ? 7 : 12, dt)); Hero.Wobble = new Vector2(Mathf.Lerp(Hero.Wobble.x, (_rev ? -tilt : tilt) + (_drunkT > 0 ? Mathf.Sin(Clock.Now * 6) * 12 : 0), Ease.K(10, dt)), 0); Hero.SpinY = _slipT > 0 ? _slipT * 800 : Mathf.Lerp(Hero.SpinY, 0, Ease.K(14, dt));
            if (_flatT > 0 || KickT > 0) return; if (_rideT > 0) { Hero.Play(Clip.Ride, 0.1f); return; } if (!_ground) { if (_flip > 0) Hero.Play(Clip.Tuck, 0.08f); else if (Vy < -3 && Y > 0.9f) Hero.Play(Clip.Fall, 0.2f); else if (Hero.Current != Clip.Jump && Hero.Current != Clip.Fall) Hero.Play(Clip.Jump, 0.1f); return; }
            if (Hero.Current == Clip.Stumble && _hurtT > 0) return; float a = Mathf.Abs(Speed); bool edge = _over > 0.22f && _edgeT > 0.05f; if (edge) Hero.Play(Clip.Balance, 0.12f, Mathf.Max(0.5f, a / 10)); else if (a > 1.2f) Hero.Play(Clip.Run, 0.12f, Mathf.Clamp(a / LevelGenerator.Speed, 0.6f, 1.35f)); else Hero.Play(_stopT > 6 ? Clip.Sit : _stopT > 0.7f ? Clip.Stand : Clip.Idle, 0.2f);
            if (_stopT > 6) Hero.Feel(Mood.Sleepy, 0.3f); float st = Hero.Steps; if ((int)st != (int)_stepPh && Hero.Current == Clip.Run && a > 6) Fx.Dust(new Vector3(X, 0, Z - 0.1f), 2, 0.7f, 0.5f); _stepPh = st;
        }

        // ================================================================= край дороги: спрыгнуть можно почти везде
        static readonly string[] ExitSay = { "exit_pvz", "exit_bus", "exit_kvass", "exit_baba", "exit_fish", "exit_beer", "exit_crane", "exit_race", "exit_penalty", "exit_shells", "exit_range", "exit_bounce", "exit_club", "exit_rocket" };
        void Exits()
        {
            var e = Track.ExitAt(Z, 13); if (e != null && _seen.Add(e)) { Hud.Say(ExitSay[(int)e.Gig], 2); _peek = e.Side; _peekT = 1.5f; Hero.Feel(Mood.Shock, 0.7f); } foreach (var g in Gigs) if (!g.Skipped && !g.Beside && Z > g.E.Z + g.E.Len) { g.Skipped = true; Hud.Gest(Gesture.None); }
            int s = TX > 0 ? 1 : -1; var zone = Track.ExitAt(Z); bool door = zone != null && zone.Side == s; if (_over > (door ? 0.28f : 0.5f) && _ground && _rideT <= 0 && _flatT <= 0) { _edgeT += Clock.Dt; if (!door && _edgeT > 0.12f && _seen.Add("edge" + (int)(Z / 40))) Hud.Say("edge", 1); } else _edgeT = Mathf.MoveTowards(_edgeT, 0, Clock.Dt * 2);
            if (_edgeT > (door ? 0.03f : 0.42f) && (door || Z < Plan.Length - 14) && !Plan.InGap(Z, 1)) { State = Mode.Leap; EndFun(); Hud.Gest(Gesture.None); App.Learn(13); App.Give(Feat.LeapOff); Seq.Start(LeapCo(s, door ? zone : null)); }
        }

        // ================================================================= ворота, красные, мамалыга
        void GatesTick()
        {
            for (int i = 0; i < _gates.Count; i++)
            {
                var g = _gates[i]; if (g.Passed) continue; float d = g.Item.Z - Z; if (d < 21 && !g.Seen) { g.Seen = true; if (g.Item.L.Def.Op == GateOp.Mystery || g.Item.R.Def.Op == GateOp.Mystery) Hud.Say("mystery", 1); }
                if (d > 0.1f || d < -3) continue; if (Y > 2.55f) { g.Miss(); Hud.Say("miss", 2); continue; } int side = X < 0 ? 0 : 1; g.Pick(side); Enter(side == 0 ? g.Item.L : g.Item.R, g.Item.Z);
            }
        }
        void Enter(GateOffer o, float z)
        {
            int delta = St.ApplyGate(o, z); var at = Hero.HeadPos + new Vector3(0, 0.9f, 0); bool good = delta >= 0; Fx.Text(at, delta == 0 ? Loc.T("НИЧЕГО", "NOTHING") : (o.Def.Op == GateOp.Mul ? "×" + o.Value : (good ? "+" : "–") + Mathf.Abs(delta)), good ? Color.white : Palette.Hex(0xFF8A98), 1.1f, 1.0f); Sfx.Play(good ? "good" : "bad", 0.8f); Hero.Punch(good ? 5 : -4); C.Punch(good ? 5 : -3); Hero.Feel(good ? Mood.Happy : Mood.Sad); if (good) Haptics.Medium(); else { Haptics.Heavy(); C.Shake(0.35f); } if (o.Def.Op == GateOp.Mul) Fx.Confetti(Hero.HeadPos, 26, 6);
            Hud.Say(o.Def.Say, 2); Mutate(o.Def.Mut);
        }
        void RedsTick()
        {
            foreach (var r in _reds)
            {
                if (r.Done || Phoning) continue; float s = r.Body.Scale; if (Mathf.Abs(r.Pos.z - Z) > 0.55f + 0.3f * s || Mathf.Abs(r.Pos.x - X) > 0.36f * s + 0.32f * Hero.Scale) continue; int n = r.Item.N; var at = r.Pos + new Vector3(0, 1.4f * s, 0); if (_ghostT > 0 && !r.Item.Boss) continue;
                if (Y > 1.5f * s) { if (!r.Over) { r.Over = true; Hud.Say("over", 1); AddCoins(1); } continue; } if (_rideT > 0) { Knock(r, 1.1f); if (St.Knocked % 3 == 0) App.Give(Feat.Scooter); continue; }
                if (r.InDance) { r.Throw(r.Pos.x >= X ? 0.3f : -0.3f); Fx.Text(at, Loc.T("ДАЙ ПЯТЬ!", "HIGH FIVE!"), Ui.Gold, 0.8f, 0.8f); St.AddPower(0.02f, 1); AddCoins(1); Sfx.Play("clink", 0.6f); Haptics.Light(); continue; }
                if (Vy < -1.5f && Y > 0.5f * s && !r.Item.Boss) { Knock(r, 1.25f); Vy = 7.4f; Fx.Text(at, Loc.T("ПО ГОЛОВЕ!", "HEAD BOUNCE!"), Ui.Gold, 0.9f, 0.8f); Hero.Punch(-5); continue; }
                if (n > St.Power && !r.Item.Boss && LadSaves(r)) continue; var res = St.HitRed(n); if (res == HitResult.Won) App.Task(TaskKind.Knock);
                if (res == HitResult.Won) { r.Throw(r.Pos.x >= X ? 1 : -1); Fx.Text(Hero.HeadPos + Vector3.up * 0.9f, "+" + Mathf.Max(1, (n + 3) / 4), Color.white, 0.85f, 0.7f); Fx.Spark(at, r.Item.Boss ? 26 : 12, Color.white, 7, 0.16f); Sfx.Play("punch", 1, r.Item.Boss ? 0.7f : 1.05f); C.Shake(r.Item.Boss ? 0.9f : 0.45f); C.Punch(4); Haptics.Medium(); Clock.Slow(r.Item.Boss ? 0.15f : 0.35f, r.Item.Boss ? 0.32f : 0.07f); Hud.Say("win_hit", r.Item.Boss ? 2 : 1); Hero.Feel(Mood.Angry, 0.6f); if (r.Item.Boss) { Fx.Confetti(at, 40, 8); AddCoins(5); App.Give(Feat.Boss); } continue; }
                r.PassThrough(); Fx.Text(Hero.HeadPos + Vector3.up * 0.9f, "–" + Mathf.Max(1, (n + 1) / 2), Palette.Hex(0xFF8A98), 1.2f); if (res == HitResult.Dead) { Die(); return; } Ouch("hurt");
            }
        }
        /// <summary>Сшибить красного без оглядки на число: мяч, самокат, пацаны, прыжок на голову.</summary>
        public void Knock(RedView r, float pitch) { if (r.Done) return; r.Throw(r.Pos.x >= X ? 1 : -1); int d = Mathf.Min((r.Item.N + 3) / 4, Mathf.Max(1, St.Power / 8)); St.Power += Mathf.Max(1, d); St.Knocked++; App.Task(TaskKind.Knock); Fx.Spark(r.Pos + Vector3.up * 1.2f, 12, Color.white, 7, 0.16f); Sfx.Play("punch", 0.9f, pitch); C.Shake(0.35f); Haptics.Light(); }
        void CoinsTick(float dt)
        {
            float mag = Mathf.Max(Economy.MagnetRadius(App.Save.magnetLvl), _feverT > 0 ? 4.2f : 0); var me = new Vector3(X, Y + 0.3f, Z); foreach (var c in _coins)
            {
                if (c.Taken) continue; float dz = c.Pos.z - Z; if (dz > 5 || dz < -5) continue; if (mag > 0 && !c.Pulled && (c.Pos - me).magnitude < mag + 0.8f) { c.Pulled = true; c.Falling = false; } if (c.Pulled) c.Pos = Vector3.MoveTowards(c.Pos, me, (13 + Mathf.Abs(Speed)) * dt);
                if (Mathf.Abs(c.Pos.z - Z) > 0.75f || Mathf.Abs(c.Pos.x - X) > 0.85f + 0.2f * Hero.Scale || Mathf.Abs(c.Pos.y - me.y) > 1.35f) continue; c.Taken = true; _coinsFrame++; AddCoins(_feverT > 0 ? 2 : 1); FeverCoin(); if (Plan.Law == Law.Hungry) { Hero.MutGoal[4] = Mathf.Min(2.7f, Hero.MutGoal[4] + 0.022f); if (++_eaten % 3 == 0) St.Power++; } Sfx.Coin(); Haptics.Light(); Fx.Spark(c.Pos + Vector3.up * 0.5f, 4, Ui.Gold, 3.4f, 0.10f);
            }
        }
        int _eaten; public void Rain(float sec) { _rainFor = sec; Hud.Say("rain", 2); }

        void Missions(float dt)
        {
            var m = Hud.Mission; if (m == null || Phoning) return; if (State != Mode.Run || _danceT > 0) { Hud.EndMission(false); return; } m.Tick(dt, X / Track.W, Touch1.Held ? Touch1.Dx : 0, _coinsFrame, _jumpsFrame, Mathf.Abs(Speed)); if (m.State == MissionState.Active) return; bool ok = m.State == MissionState.Done; Hud.EndMission(ok); if (ok) { St.Missions++; App.Task(TaskKind.Missions); AddCoins(m.Reward); Fx.Text(Hero.HeadPos + Vector3.up * 1.2f, "+" + m.Reward * CoinWorth + " " + Loc.Mama, Ui.Gold, 1.1f, 1.1f); Fx.Confetti(Hero.HeadPos, 22, 6); Haptics.Medium(); } Hud.Say(ok ? "mission_ok" : "mission_fail", 1);
        }

        // ================================================================= неприятности
        public bool Safe => Phoning || Up || _feverT > 0 || _rideT > 0 || _ghostT > 0 || _danceT > 0 || _flatT > 0 || _hurtT > 0.2f;
        public void Bump(string say, int dir) { if (Safe) return; int d = St.Bump(); Fx.Text(Hero.HeadPos + Vector3.up, "–" + d, Palette.Hex(0xFF8A98), 1.1f, 0.9f); TX = Mathf.Clamp(X + dir * 1.5f, -Lim, Lim); Ouch(say); }
        void Ouch(string say) { _hurtT = 0.55f; Hero.Play(Clip.Stumble, 0.05f, 1, true); Hero.Punch(4); Hero.Feel(Mood.Shock); Sfx.Play("punch"); C.Shake(0.7f); Haptics.Heavy(); Hud.Say(say, 2); St.Oops++; Fx.Spark(Hero.HeadPos, 10, Color.white, 5); }
        public void Slip() { if (Safe) return; _slipT = 0.9f; Sfx.Play("splash", 0.8f); Hud.Say("puddle", 1); Hero.Feel(Mood.Dizzy); Haptics.Medium(); Fx.Spark(new Vector3(X, 0.1f, Z), 16, Palette.Hex(0xBDEBFF), 5, 0.13f); }
        public void Slow(float sec) => _slowT = sec;
        public void Flatten() { if (_flatT > 0 || State != Mode.Run || Phoning) return; EndFun(); int d = Mathf.Max(1, St.Power * 15 / 100); St.Power = Mathf.Max(1, St.Power - d); _flatT = 1.25f; Speed = 0; Y = 0; Vy = 0; _ground = true; Hero.FlipX = 0; Hero.Play(Clip.Flat, 0.03f); Hud.Say("flat", 3); Sfx.Play("splash", 0.8f, 0.6f); Sfx.Play("crack", 0.5f); C.Shake(1); Haptics.Heavy(); App.Give(Feat.Flat); Fx.Text(new Vector3(X, 1.6f, Z), "–" + d, Palette.Hex(0xFF8A98), 1.1f); }
        public void Ride(float sec, int mount = 0) { if (Up) return; _rideT = sec; if (_scoot && _mount != mount) { Object.Destroy(_scoot); _scoot = null; } _mount = mount; if (!_scoot) _scoot = Mount(mount, _root); _scoot.SetActive(true); Hero.Punch(-5); Hero.Feel(Mood.Happy, sec); Hud.Say(mount == 0 ? "scooter" : "mount", 3); if (mount > 0) App.Give(Feat.Rider); Sfx.Play(Mounts[mount].snd); Sfx.Play("whoosh", 0.8f); Haptics.Medium(); C.Punch(8); }
        void RideTick(float dt) { if (_rideT <= 0 || Phoning) return; _rideT -= dt; if (R.Chance(dt * 1.4f)) Sfx.Play(Mounts[_mount].snd, 0.5f, 1.1f); if (_ground) Fx.Spark(new Vector3(X, 0.15f, Z - 0.6f), 1, Color.white, 3); if (_rideT <= 0) { _scoot.SetActive(false); Hero.Punch(4); _hurtT = 0; } }
        /// <summary>Убрать всё временное: танец, самокат, сальто — перед сценой.</summary>
        void EndFun() { if (Up) Grounding(); if (_danceT > 0) StopDance(); if (_rideT > 0) { _rideT = 0; _scoot.SetActive(false); } _flip = 0; Hero.FlipX = 0; Hero.SpinY = 0; _backT = _lagT = _slipT = _edgeT = 0; _over = 0; _rev = false; Hero.Wobble = Vector2.zero; if (_flatT > 0) { _flatT = 0; Hero.Flat = 0; } if (_ghostT > 0) { _ghostT = 0; Hero.Skin = true; } _stopT = 0; }

        void Die()
        {
            State = Mode.Dead; EndFun(); Y = 0; Clock.Slow(0.25f, 0.5f); Hero.Play(Clip.Lie, 0.1f); Hero.Base = Mood.Dizzy; Sfx.Play("punch", 1, 0.8f); Haptics.Heavy(); C.Shake(1); Hud.Say("dead", 5, 2.4f); Hud.Gest(Gesture.None); App.Give(Feat.Dead); Fx.Dust(new Vector3(X, 0, Z), 10, 4); Place(); Seq.Start(DeadCo());
        }
        IEnumerator DeadCo() { C.Set(new Vector3(X + 1.6f, 4.4f, Z - 3.6f), new Vector3(X, 0.2f, Z + 0.6f), 50, 4); yield return 0.35f; Sfx.Play("fail", 0.8f); yield return 1.1f; App.ShowDead(); }
    }
}
