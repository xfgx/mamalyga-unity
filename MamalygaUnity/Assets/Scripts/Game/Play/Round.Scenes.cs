using System.Collections;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Сцены: внезапный танец, вис на краю, полёт из пушки (или с ноги) и финальный «не снимай».</summary>
    public sealed partial class Round
    {
        // ================================================================= внезапный танец
        float _danceT; int _danceHits, _combo; GameObject _disco; static readonly Clip[] Moves5 = { Clip.Kazachok, Clip.Floss, Clip.Robot, Clip.Twist, Clip.Bang, Clip.DanceA }; public bool Dancing => _danceT > 0; public int DanceHits => _danceHits;
        public void StartDance(float sec)
        {
            if (State != Mode.Run || _flatT > 0) return; if (_danceT > 0) { _danceT = Mathf.Max(_danceT, sec); return; } _danceT = sec; _danceHits = _combo = 0; St.Dances++; _rev = false; _backT = _lagT = 0; Sfx.Track("dance"); Sfx.Play("whistle", 0.6f); Hud.Say("dance", 4, 1.5f); Hero.Feel(Mood.Happy, sec); App.Give(Feat.Dance); Fx.Confetti(Hero.HeadPos, 40, 7); Haptics.Medium(); Hud.Gest(Gesture.Tap, 14);
            if (!_disco) { var q = new MeshB(); q.Cyl(new Vector3(0, 0.95f, 0), new Vector3(0, 9, 0), 0.02f, 0.02f, 0.004f, Palette.Hex(0x22315F), 5); q.Glow = 0.4f; for (int a = 0; a < 9; a++) for (int b = 0; b < 16; b++) { float la = (a - 4) * 20 * Mathf.Deg2Rad, lo = b * 22.5f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(lo) * Mathf.Cos(la), Mathf.Sin(la), Mathf.Sin(lo) * Mathf.Cos(la)); q.At(d * 0.95f, Quaternion.LookRotation(d)).Box(Vector3.zero, new Vector3(0.34f * Mathf.Cos(la) + 0.02f, 0.30f, 0.04f), 0, (a * 5 + b * 3) % 4 == 0 ? Color.white : (a + b) % 3 == 0 ? Palette.Hex(0xFFB3E6) : Palette.Hex(0xC9D6EA)); } q.Reset(); _disco = Kit.Obj("disco", _root, q.ToMesh("disco"), Kit.Clay); } _disco.SetActive(true);
        }
        void DanceTick(float dt)
        {
            if (_danceT <= 0) return; _danceT -= dt; if (State != Mode.Run) { StopDance(); return; } float bt = Sfx.BeatTime * 0.5f; int i = (int)bt; float f = App.Save.calm ? 0 : Ease.InOut((bt - i) * 3); var a = Palette.Disco[(i + 3) & 3]; var b = Palette.Disco[i & 3]; Kit.Apply(Palette.Mix(_pal, App.Save.calm ? Palette.Disco[0] : Palette.Mix(a, b, f), 0.8f), C.C); // цвет меняется раз в 0,8 с — плавно, без мигания
            float drop = Ease.Back(Mathf.Clamp01((6.4f - _danceT) * 1.6f)); _disco.transform.position = new Vector3(X * 0.4f + 1.4f, Mathf.Lerp(11, 4.3f, drop), Z + 4.6f); _disco.transform.rotation = Quaternion.Euler(0, Clock.Now * 80, 0); if (_danceT <= 0) StopDance();
        }
        void StopDance() { _danceT = 0; if (_disco) _disco.SetActive(false); Sfx.Track(Music); Kit.Apply(_pal, C.C); if (State == Mode.Run) { Hud.Say("dance_end", 2); if (_danceHits >= 8) Fx.Text(Hero.HeadPos + Vector3.up, Loc.T("ЗВЕЗДА ТАНЦПОЛА!", "STAR OF THE FLOOR!"), Ui.Gold, 1, 1.2f); Hero.Play(Clip.Run, 0.15f); } Hud.Gest(Gesture.None); }
        void DancePose(float dt) { int k = (int)(Sfx.BeatTime / 4) % Moves5.Length; Hero.Play(Moves5[k], 0.14f); Hero.Time = Sfx.BeatTime * 0.5f; _yaw = Mathf.LerpAngle(_yaw, 180 + 24 * Mathf.Sin(Sfx.BeatTime * Mathf.PI * 0.25f), Ease.K(9, dt)); Hero.Wobble = Vector2.Lerp(Hero.Wobble, Vector2.zero, Ease.K(8, dt)); Hero.SpinY = 0; }
        /// <summary>Тап в такт — мамалыга. Мимо — просто смешно.</summary>
        void Beat()
        {
            App.Learn(14, 0.34f); float f = Sfx.BeatTime % 1; bool ok = Sfx.FreeBeat || Mathf.Min(f, 1 - f) < 0.3f; Hero.Punch(ok ? 5 : 2); if (!ok) { _combo = 0; Sfx.Play("pop", 0.4f, 0.7f); return; } _danceHits++; App.Task(TaskKind.Beats); _combo++; AddCoins(1); Sfx.Play("clink", 0.5f, 1 + 0.05f * Mathf.Min(_combo, 10)); Haptics.Light(); C.Punch(2); Fx.Spark(Hero.HeadPos, 8, new[] { Ui.Gold, Ui.Cyan, Palette.Hex(0xFF6FC4) }[_danceHits % 3], 6, 0.15f); if (_combo % 4 == 0) Fx.Text(Hero.HeadPos + Vector3.up, Loc.T("В ТАКТ ×", "ON BEAT ×") + _combo, Ui.Gold, 0.9f, 0.6f);
        }

        // ================================================================= вис
        public int HangTaps; public float HangLeft;
        IEnumerator HangCo(LevelItem h)
        {
            float z0 = Z, x0 = X, yy = Mathf.Max(-1, Y), z1 = h.Z + h.Len - 0.27f, s = Hero.Scale, yh = -1.62f * s, t = 0; Hud.Say("hang", 2); _yaw = 0; Hero.Play(Clip.Leap, 0.08f); Sfx.Play("whoosh"); Hero.Punch(-4); Hero.Feel(Mood.Shock, 4); TX = Mathf.Clamp(TX, -Track.W + 0.9f, Track.W - 0.9f); float x1 = TX, arc = Mathf.Clamp((z1 - z0) / 7, 0.2f, 1);
            while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / (0.62f * Mathf.Max(0.45f, arc))); Z = Mathf.Lerp(z0, z1, t); X = Mathf.Lerp(x0, x1, t); Y = Mathf.Lerp(yy, yh, t) + 4 * 1.5f * arc * t * (1 - t); if (t > 0.7f && Hero.Current != Clip.Hang) Hero.Play(Clip.Hang, 0.1f); C.Set(new Vector3(X * 0.6f, 4.2f, Z - 7.2f), new Vector3(X, -0.4f, Z + 1.5f), 54, 7); yield return null; }
            Sfx.Play("thud"); C.Shake(0.45f); Haptics.Medium(); Hud.Gest(Gesture.Tap, 1); HangTaps = 0; HangLeft = 3.1f; float up = 0;
            while (HangLeft > 0)
            {
                HangLeft -= Clock.Dt; up = Mathf.MoveTowards(up, 0, Clock.Dt * 1.5f); if (Touch1.Down) { HangTaps++; App.Learn(1, 0.2f); up = 0.42f; Hero.Play(Clip.PullUp, 0.04f, 1, true); int p = HangTaps <= 12 ? St.AddPower(0.03f, 1) : 0; if (p > 0) Fx.Text(Hero.HeadPos + new Vector3(Fx.R(-0.5f, 0.5f), 0.7f, 0), "+" + p, Color.white, 0.95f, 0.6f); Sfx.Play("pop", 0.8f, 0.8f + 0.06f * Mathf.Min(HangTaps, 14)); Haptics.Light(); C.Punch(2); }
                if (Hero.Current == Clip.PullUp && Hero.Time > 0.45f) Hero.Play(Clip.Hang, 0.12f); s = Hero.Scale; Y = -1.62f * s + up * s; Hands(z1); C.Set(new Vector3(X * 0.5f + 1.5f, 2.0f, Z - 7.0f), new Vector3(X, -0.85f, Z), 52, 5); yield return null;
            }
            Hud.Gest(Gesture.None); Hud.Say(HangTaps > 2 ? "hang_done" : "miss", 2); Hero.Release(); Hero.Play(Clip.Climb, 0.12f); Sfx.Play("whoosh", 0.8f); float y0 = Y; t = 0; while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.42f); Y = Mathf.Lerp(y0, 0, Ease.Out(t * 1.15f)) + 0.5f * Mathf.Sin(t * Mathf.PI); Z = Mathf.Lerp(z1, z1 + 1.3f, t * t); yield return null; }
            Y = 0; Vy = 0; _ground = true; TX = X; Hero.Play(Clip.Run, 0.12f); Speed = 6; _relT = 0; State = Mode.Run; Fx.Dust(new Vector3(X, 0, Z), 8); Sfx.Play("thud", 0.6f);
        }
        void Hands(float z1) { for (int i = 0; i < 2; i++) { float k = i == 0 ? -1 : 1; Hero.ReachTo(i, new Vector3(X + k * (0.40f + 0.12f * (Hero.MutGoal[0] - 1)) * Hero.Scale, 0.06f, z1 + 0.10f), new Vector3(k, -0.3f, -0.5f), 1); } }

        // ================================================================= финиш
        IEnumerator CannonCo()
        {
            Hud.Say(Cannon.Kick ? "kick" : "cannon", 2); _yaw = 0; float z0 = Z, x0 = X, y0 = Mathf.Max(0, Y), t = 0; Hero.Play(Clip.Run, 0.1f); while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.45f); Z = Mathf.Lerp(z0, Cannon.Base.z - 2.2f, t); X = Mathf.Lerp(x0, 0, t); Y = Mathf.Lerp(y0, 0, t); Place(); Cannon.LookAim(C, 5); yield return null; } Y = 0; float s0 = Hero.Scale; var from = Hero.tr.position; t = 0;
            if (Cannon.Kick) // встал на отметку спиной к ноге. это была ошибка
            { Hero.Scale = Mathf.Min(1.25f, s0); while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.4f); var p = Vector3.Lerp(from, Cannon.Muzzle, t); p.y += 4 * 0.9f * t * (1 - t); Hero.tr.position = p; Cannon.LookAim(C, 5); yield return null; } Hero.Play(Clip.Stand, 0.12f); Hero.Punch(4); Hero.Feel(Mood.Shock, 5); Sfx.Play("thud", 0.6f); Cannon.Punch(); yield return Cannon.Aim(); }
            else
            { Hero.Play(Clip.Tuck, 0.1f); Sfx.Play("whoosh"); while (t < 1) { t = Mathf.Min(1, t + Clock.Dt / 0.55f); var p = Vector3.Lerp(from, Cannon.Muzzle, t); p.y += 4 * 1.5f * t * (1 - t); Hero.FlipX = 360 * t; Hero.Scale = Mathf.Lerp(s0, s0 * 0.75f, t); Hero.tr.position = p; Cannon.LookAim(C, 5); yield return null; } Hero.FlipX = 0; Hero.go.SetActive(false); Sfx.Play("boing"); Cannon.Punch(); Haptics.Medium(); yield return Cannon.Aim(); }
            Hero.Scale = s0; Hero.go.SetActive(true); State = Mode.Flight; yield return Cannon.Fly(); State = Mode.Result; if (Mult >= 10) App.Give(Feat.Mult10); if (Mult == 1) App.Give(Feat.Mult1); yield return Finale();
        }

        /// <summary>Финальный танец крупным планом: ладони перед лицом, как в ролике.</summary>
        IEnumerator Finale()
        {
            var p = Hero.tr.position; Hero.tr.rotation = Quaternion.Euler(0, 180, 0); Hero.FlipX = 0; if (Hero.Scale > 1.35f) Hero.Scale = 1.35f; Hero.MutGoal[0] = Mathf.Min(1.08f, Hero.MutGoal[0]); Hero.MutGoal[1] = Mathf.Max(1.6f, Hero.MutGoal[1]); Hero.Play(Clip.Cheer, 0.2f); Hero.Feel(Mood.Happy, 999); App.ShowResult(); float t = 0, s = Hero.Scale; bool shame = false; Fx.Confetti(p + new Vector3(0, 3, -1), 70, 8, 3); var set = new[] { Clip.DanceA, Clip.DanceB, Clip.Floss, Clip.Kazachok, Clip.Twist, Clip.Robot }; int o = R.Int(0, set.Length);
            while (true) { t += Clock.Dt; float bt = Sfx.BeatTime * 0.5f; int n = t < 1.3f ? 0 : 1 + (int)((t - 1.3f) / 4), ph = n == 0 ? 0 : (n - 1) % 3; if (n > 0 && ph == 0) { if (!shame) { shame = true; Hud.CaptionsOnly(Ui.Top - 330); Hud.Say("shame", 5); } Hero.Play(Clip.HandsFace, 0.25f); Hero.Time = bt; Moves.Shame(Hero, bt); } else if (n > 0) { Hero.Release(); Hero.Play(set[(o + n) % set.Length], 0.25f); Hero.Time = bt; } C.Set(p + new Vector3(0.25f * Mathf.Sin(t * 0.7f), 2.15f * s, -4.1f * s), p + new Vector3(0, 0.62f * s, 0), 50, 5); yield return null; }
        }
    }
}
