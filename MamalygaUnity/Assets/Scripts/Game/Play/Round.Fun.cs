using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>То, что ненадолго меняет сам бег: полёт на шарах, НЛО, лента, скачка верхом и «мамалыжный раж».</summary>
    public sealed partial class Round
    {
        // ================================================================= в воздухе: шары и НЛО
        float _flyTo, _beamTo; GameObject _balls; public bool Aloft => _flyTo > 0; public bool Beamed => _beamTo > 0; bool Up => _flyTo > 0 || _beamTo > 0;
        /// <summary>Подхватили шары: до отметки to палец держит высоту.</summary>
        public void Float(float to) { if (State != Mode.Run || Up || _flatT > 0) return; Calm_(); _flyTo = to; Vy = 6.5f; _ground = false; _airT = 1; if (!_balls) _balls = Kit.Obj("bunch", _root, Fly.Bunch, Kit.Clay); _balls.SetActive(true); Hud.Say("fly", 4); Hud.Gest(Gesture.Hold, 23); Hero.Punch(-5); Hero.Feel(Mood.Happy, 5); Sfx.Play("spring", 0.8f, 1.3f); Sfx.Play("whoosh", 0.7f); Haptics.Medium(); App.Give(Feat.Balloons); C.Punch(6); }
        /// <summary>Шар лопнул: летим дальше, но ниже.</summary>
        public void Pop() { if (_flyTo <= 0) return; Vy = -5.5f; Sfx.Play("pop", 1, 0.8f); Fx.Shards(new Vector3(X, Y + 3, Z), 1, 1, Palette.Hex(0xE0313C), 10); C.Shake(0.4f); Haptics.Medium(); Hud.Say("fly_pop", 3); St.Oops++; Hero.Feel(Mood.Shock, 1); }
        public bool Lift(float to) { if (State != Mode.Run || Up || _flatT > 0 || Phoning) return false; Calm_(); _beamTo = to; _ground = false; _airT = 1; Vy = 0; Hero.Feel(Mood.Shock, 3); Haptics.Medium(); C.Punch(6); App.Give(Feat.Taken); return true; }
        void Calm_() { if (_danceT > 0) StopDance(); if (_rideT > 0) { _rideT = 0; _scoot.SetActive(false); } _rev = false; _flip = 0; Hero.FlipX = 0; _drunkT = _lagT = _slipT = _backT = 0; }
        void Grounding() { _flyTo = _beamTo = 0; if (_balls) _balls.SetActive(false); Hero.Release(); Hero.SpinY = 0; Hero.LookTilt = 0; }
        /// <summary>Кадр полёта; истина — обычная физика не нужна.</summary>
        bool AloftTick(float dt)
        {
            if (!Up) return false; _ground = false; _airT = 1; if (Phoning) return true;
            if (_beamTo > 0) { Y = Mathf.Lerp(Y, 4.6f + 0.25f * Mathf.Sin(Clock.Now * 4), Ease.K(5, dt)); TX = Mathf.MoveTowards(TX, Mathf.Clamp(TX, -2.4f, 2.4f), dt * 6); if (Z >= _beamTo) { Grounding(); Vy = 1.5f; Sfx.Play("boing", 0.7f); Hud.Say("beam_out", 3); } return true; }
            Vy = Mathf.MoveTowards(Vy, Touch1.Held ? 5.2f : -4.6f, dt * 20); Y = Mathf.Clamp(Y + Vy * dt, 0.7f, 6.6f); if (Y <= 0.71f || Y >= 6.59f) Vy *= 0.3f; if (Z < _flyTo) return true; Fx.Shards(new Vector3(X, Y + 3, Z), 1.4f, 1, Palette.Hex(0xFFC62E), 16); Fx.Confetti(new Vector3(X, Y + 3, Z), 20, 5); Sfx.Play("pop", 1); Sfx.Play("pop", 0.7f, 1.3f); Haptics.Medium(); Grounding(); Vy = 2; return true;
        }
        void AloftPose(float dt)
        {
            Hero.Wobble = Vector2.Lerp(Hero.Wobble, new Vector2(Mathf.Clamp(-_vx * 3, -24, 24), 0), Ease.K(8, dt)); _yaw = Mathf.LerpAngle(_yaw, 0, Ease.K(8, dt)); if (_beamTo > 0) { Hero.Play(Clip.Thrown, 0.2f); Hero.SpinY += 260 * dt; return; }
            Hero.Play(Clip.Hang, 0.15f); float s = Hero.Scale; var knot = new Vector3(X, Y + 1.98f * s, Z + 0.05f); Hero.ReachTo(0, knot + new Vector3(-0.07f, -0.08f, 0), new Vector3(-1, -0.2f, 0)); Hero.ReachTo(1, knot + new Vector3(0.07f, 0, 0), new Vector3(1, -0.2f, 0)); _balls.transform.position = knot; _balls.transform.localScale = Vector3.one * (0.95f + 0.15f * s); _balls.transform.rotation = Quaternion.Euler(-6 - Speed * 0.8f, Clock.Now * 25, Mathf.Clamp(-_vx * 3, -20, 20));
        }

        /// <summary>Лента под ногами тащит вперёд или назад.</summary>
        public void Carry(float v) { if (State != Mode.Run || Phoning) return; Z = Mathf.Max(-12, Z + v * Clock.Dt); }

        // ================================================================= верхом
        static readonly (string id, float k, float seat, string snd)[] Mounts = { ("", 1, 0.20f, "ring"), ("cow", 1.0f, 0.95f, "moo"), ("pig", 1.3f, 0.78f, "moo"), ("llama", 0.92f, 0.86f, "moo"), ("horse", 0.9f, 1.0f, "moo") }; int _mount; float RideY => _rideT > 0 ? Mounts[_mount].seat + (_mount > 0 && _ground ? 0.12f * Mathf.Abs(Mathf.Sin(Clock.Now * 12)) : 0) : 0;
        public static GameObject Mount(int k, Transform parent) => k == 0 ? Kit.Obj("scoot", parent, Scooter.Model, Kit.Clay) : Models.Put(Mounts[k].id, parent, Vector3.zero, 0, Mounts[k].k);

        // ================================================================= мамалыжный раж: много мамалыги подряд
        float _fever, _feverT; const float FeverAt = 22, FeverSec = 6; public bool Fever => _feverT > 0; public float FeverK => _feverT > 0 ? _feverT / FeverSec : Mathf.Clamp01(_fever / FeverAt);
        void FeverCoin() { if (_feverT > 0 || Plan.Number < 2) return; _fever += 1; if (_fever < FeverAt) return; _fever = 0; _feverT = FeverSec; Hud.Big(Loc.T("МАМАЛЫЖНЫЙ РАЖ ×2", "MAMALYGA RUSH ×2"), Ui.Gold); Hud.Say("fever", 3); Sfx.Play("win", 0.7f, 1.2f); Sfx.Play("whoosh", 0.8f); Haptics.Heavy(); C.Punch(8); Hero.Feel(Mood.Happy, FeverSec); Hero.Punch(-5); Fx.Confetti(Hero.HeadPos, 40, 8); App.Give(Feat.Rush); App.Task(TaskKind.Rush); }
        void FeverTick(float dt)
        {
            if (_feverT > 0) { if (State == Mode.Run && !Phoning) _feverT -= dt; if (State == Mode.Run && !App.Save.calm) { if (Fx.R(0, 1) < dt * 26) Fx.Spark(new Vector3(X + Fx.R(-0.4f, 0.4f), Y + Fx.R(0.2f, 1.6f), Z - 0.3f), 1, Ui.Gold, 2.5f, 0.14f); } if (_feverT <= 0 && State == Mode.Run) Hud.Say("fever_end", 1); }
            else if (State == Mode.Run) _fever = Mathf.Max(0, _fever - dt * 0.7f); Sfx.MusicRate = Mathf.MoveTowards(Sfx.MusicRate, _feverT > 0 && State == Mode.Run ? 1.08f : 1, dt); Hud.Fever(FeverK, _feverT > 0);
        }
    }
}
