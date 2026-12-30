using System.Collections;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Двор: свободная прогулка джойстиком под пальцем, вход в подработки, батут обратно на дорогу.</summary>
    public sealed partial class Round
    {
        Vector2 _joy, _vel; float _roamT; Gig _auto; bool _roamSaid; public const float WalkSpeed = 7.6f;

        /// <summary>Прыжок с дороги: у съезда — на улицу к двери, в любом другом месте — просто вниз.</summary>
        IEnumerator LeapCo(int side, LevelItem e)
        {
            Gig gig = null; if (e != null) foreach (var g in Gigs) if (g.E == e && !g.Beside) gig = g; _drunkT = 0; _yaw = 0; var a = new Vector3(X, Mathf.Max(0, Y), Z); Vector3 b; if (gig != null) { b = gig.Landing; b.z = Mathf.Max(b.z, Z + 10); } else { float bx = side * (Track.W + 3.6f), bz = Z + 7; Track.Push(ref bx, ref bz, 0.6f); b = new Vector3(bx, Track.GY, bz); }
            float t = 0, dur = gig != null ? 0.98f : 0.84f; Hero.Play(Clip.Leap, 0.1f); Clock.Slow(0.42f, gig != null ? 0.75f : 0.5f); Sfx.Play("whoosh"); Hud.Say("leap", 4, 0.8f); Haptics.Medium(); Hero.Feel(Mood.Shock, 1.6f); bool said = false; St.Roams++;
            while (t < 1)
            {
                t = Mathf.Min(1, t + Clock.Dt / dur); var p = Vector3.Lerp(a, b, t); p.y = Mathf.Lerp(a.y, b.y, t) + 4 * 2.3f * t * (1 - t); X = p.x; Y = p.y; Z = p.z; if (t > 0.45f && !said) { said = true; Hud.Say("leap2", 4, 1.1f); } if (t > 0.72f) Hero.Play(Clip.Fall, 0.15f); Hero.tr.SetPositionAndRotation(p, Quaternion.Euler(0, Mathf.Lerp(side * 40, 0, t), 0));
                C.Set(new Vector3(Mathf.Lerp(X, a.x, 0.45f), Mathf.Max(p.y + 5.2f, 3.6f), Z - 7.6f), p + new Vector3(side * 0.4f, -0.6f, 4.5f), 56, 6); yield return null;
            }
            yield return Drop(b, gig);
        }
        IEnumerator FallCo(LevelItem gap)
        {
            _drunkT = 0; _yaw = 0; var a = new Vector3(X, Y, Z); var b = new Vector3(Mathf.Clamp(X, -2.6f, 2.6f), Track.GY, Mathf.Clamp(Z + 2.4f, gap.Z + 1.4f, gap.Z + gap.Len - 1.4f)); float t = 0; Hero.Play(Clip.Fall, 0.1f); Hero.Feel(Mood.Shock, 1.4f); Sfx.Play("whoosh", 0.8f, 0.8f); St.Roams++;
            while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.62f); var p = Vector3.Lerp(a, b, t); p.y = Mathf.Lerp(a.y, b.y, t * t); X = p.x; Y = p.y; Z = p.z; Place(); C.Set(new Vector3(X * 0.6f, p.y + 6.6f, Z - 6.4f), p + new Vector3(0, 0, 2.4f), 56, 5); yield return null; } yield return Drop(b, null);
        }
        IEnumerator Drop(Vector3 b, Gig gig)
        {
            X = b.x; Y = b.y; Z = b.z; Hero.Play(Clip.Land, 0.04f); Hero.Punch(6); Fx.Dust(b, 14, 5); Sfx.Play("thud"); C.Shake(0.8f); Haptics.Heavy(); yield return 0.2f; ToRoam(gig);
        }
        void ToRoam(Gig auto) { State = Mode.Roam; _roamT = 0; _auto = auto; _vel = Vector2.zero; Vy = 0; _ground = true; _air2 = false; _joy = Touch1.Pos; Speed = 0; Hero.FlipX = 0; if (auto != null) Hud.Say("why", 2); else if (!_roamSaid) { _roamSaid = true; Hud.Say("roam", 2); } Hud.Gest(Gesture.Stick, 12); }

        void Roam(float dt)
        {
            if (dt <= 0) return; _roamT += dt; float rad = Screen.width * 0.14f; if (Touch1.Down) { _joy = Touch1.Pos; } var v = Vector2.zero; if (Touch1.Held) { var d = Touch1.Pos - _joy; if (d.magnitude > rad) { _joy = Touch1.Pos - d.normalized * rad; d = d.normalized * rad; } v = d / rad; if (v.magnitude < 0.16f) v = Vector2.zero; else App.Learn(12, dt * 0.7f); }
            Hud.Joy(Touch1.Held && v != Vector2.zero, _joy, Touch1.Pos); if (Touch1.Tap && Touch1.HeldTime < 0.22f && _roamT > 0.3f) Jump(); if (_auto != null) { if (v != Vector2.zero) _auto = null; else if (_roamT > 0.75f && !Touch1.Held) { Enter(_auto); return; } }
            _vel = Vector2.Lerp(_vel, v * WalkSpeed, Ease.K(12, dt)); X += _vel.x * dt; Z += _vel.y * dt; Track.Push(ref X, ref Z, 0.42f); Speed = _vel.magnitude;
            if (_ground) Y = Track.GY; else { _airT += dt; Vy -= Gravity * dt; Y += Vy * dt; if (_flip > 0) { _flip = Mathf.Max(0, _flip - _flipV * dt); Hero.FlipX = _flipAll - _flip; } if (Y <= Track.GY) { Y = Track.GY; Vy = 0; _ground = true; _airT = 0; _flip = 0; Hero.FlipX = 0; Hero.Punch(3); Fx.Dust(new Vector3(X, Y, Z), 5, 2); } }
            if (Speed > 0.4f) _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(_vel.x, _vel.y) * Mathf.Rad2Deg, Ease.K(13, dt)); else if (_roamT > 2.5f && !Touch1.Held) _yaw = Mathf.LerpAngle(_yaw, 180, Ease.K(2, dt)); Hero.Wobble = Vector2.Lerp(Hero.Wobble, Vector2.zero, Ease.K(8, dt)); Hero.SpinY = 0;
            if (!_ground) { if (_flip > 0) Hero.Play(Clip.Tuck, 0.08f); else if (Hero.Current != Clip.Jump) Hero.Play(Clip.Fall, 0.15f); } else if (Speed > 4.2f) Hero.Play(Clip.Run, 0.12f, Speed / 9f); else if (Speed > 0.5f) Hero.Play(Clip.Walk, 0.15f, Speed / 2.6f); else Hero.Play(Clip.Idle, 0.2f);
            CoinsTick(dt); foreach (var g in Gigs) if (!g.Played && g.At(X, Z) && _ground) { Enter(g); return; } if (_roamT > 14 && _seen.Add("back" + St.Roams)) Hud.Say("roam_back", 1);
            bool high = false; var cp = new Vector3(X * 0.97f, Track.GY + 6.2f, Z - 7.6f); foreach (var s in Track.Solids) if (s.D > 1.5f && Mathf.Abs(cp.x - s.X) < s.W + 0.8f && cp.z < s.Z + s.D + 0.8f && Z > s.Z - s.D) { high = true; break; } if (high) cp = new Vector3(X, Track.GY + 13.5f, Z - 4.6f); C.Set(cp, new Vector3(X, Track.GY + 0.9f, Z + (high ? 0.8f : 2.4f)), 56, 5);
        }
        /// <summary>Уткнулся в корову — чуть отскочил.</summary>
        public void PushBack(float dx, float dz) { var d = new Vector2(dx, dz); if (d.sqrMagnitude < 0.01f) d = Vector2.up; _vel = -d.normalized * 6; Hero.Punch(2); }

        void Enter(Gig g) { _auto = null; Active = g; g.Played = true; if (!g.Beside) g.E.Used = true; State = Mode.Gig; Speed = 0; Hero.FlipX = 0; Hero.Wobble = Vector2.zero; Hud.Joy(false, _joy, _joy); Hud.Gest(Gesture.None); Seq.Start(GigCo(g)); }
        IEnumerator GigCo(Gig g)
        {
            yield return g.Play(); if (g.ToRoad) { App.Iris(false, 0.28f); yield return 0.32f; g.Close(); Active = null; yield return ReturnCo(); yield break; }
            yield return g.Leave(); Hero.Release(); Hero.Look = Hero.LookTilt = 0; X = g.Out.x; Y = Track.GY; Z = g.Out.z; _yaw = 180; Place(); Active = null; ToRoam(null); foreach (var o in Gigs) if (o != g && o.E == g.E && !o.Played) o.Invite();
        }
        /// <summary>Батут закидывает обратно на дорогу, чуть дальше, чем был.</summary>
        public void UseTramp(Vector3 p) { if (State != Mode.Roam) return; State = Mode.Leap; Hud.Joy(false, _joy, _joy); Hud.Gest(Gesture.None); Seq.Start(TrampCo(p)); }
        IEnumerator TrampCo(Vector3 p)
        {
            Hero.Punch(-9); Hero.Play(Clip.Jump, 0.05f, 1, true); Sfx.Play("spring"); Sfx.Play("whoosh", 0.8f); Haptics.Heavy(); Hud.Say("tramp", 3); Hero.Feel(Mood.Happy, 1.5f); Fx.Dust(p, 12, 5); var a = new Vector3(p.x, Track.GY + 0.3f, p.z); var b = new Vector3(Mathf.Clamp(p.x, -1.7f, 1.7f), 0, Plan.SafeReturn(p.z + 3)); Rejoin(b.z); float t = 0; _yaw = 0;
            while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 1.15f); var q = Vector3.Lerp(a, b, t); q.y = Mathf.Lerp(a.y, 0, t) + 4 * 6.4f * t * (1 - t); X = q.x; Y = q.y; Z = q.z; Hero.FlipX = t < 0.85f ? 720 * Ease.InOut(t / 0.85f) : 0; Hero.Play(t < 0.8f ? Clip.Tuck : Clip.Fall, 0.1f); Place(); C.Set(new Vector3(X * 0.6f, Mathf.Max(q.y + 4.2f, 4.5f), Z - 8.4f), q + new Vector3(0, -0.4f, 4.2f), 57, 5); yield return null; }
            yield return Touchdown(b);
        }
        /// <summary>С неба на дорогу: автобус довёз как смог.</summary>
        IEnumerator ReturnCo()
        {
            Hero.Release(); Z = Plan.SafeReturn(Z + 6); X = TX = 0; Rejoin(Z); float t = 0; Hero.Play(Clip.Fall, 0); Hero.Look = Hero.LookTilt = 0; _yaw = 0; Y = 11; Place(); C.Set(new Vector3(0, 7.4f, Z - 7.4f), new Vector3(0, 0.7f, Z + 5.8f), 55, 9); C.Snap(); App.Iris(true, 0.3f); Sfx.Play("whoosh", 0.7f); while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.6f); Y = Mathf.Lerp(11, 0, t * t); Place(); yield return null; } yield return Touchdown(new Vector3(0, 0, Z));
        }
        void Rejoin(float z) { foreach (var g in _gates) { if (!g.Passed && g.Item.Z < z - 1) g.Miss(); if (g.Item.Z < z + 14) g.Seen = true; } foreach (var g in _gaps) if (g.Kind == ItemKind.Hang && g.Z + g.Len < z) g.Used = true; }
        IEnumerator Touchdown(Vector3 b) { X = TX = b.x; Y = 0; Z = b.z; Vy = 0; _ground = true; _flip = 0; Hero.FlipX = 0; Hero.Play(Clip.Land, 0.03f); Hero.Punch(7); Fx.Dust(b, 16, 5); Sfx.Play("thud"); Sfx.Play("boing", 0.5f); C.Shake(0.9f); Haptics.Heavy(); Place(); yield return 0.26f; State = Mode.Run; Speed = 4; _relT = 0; _iceV = 0; Hero.Play(Clip.Run, 0.15f); Hud.Say("back", 2); }
    }
}
