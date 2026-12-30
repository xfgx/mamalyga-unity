using System;
using Mamalyga.Core;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Время игры: dt замедляется (слоумо, пауза), udt — нет. Интерфейс живёт в udt.</summary>
    public static class Clock
    {
        public static float Dt, Udt, Now, UNow, Rate = 1; static float _slow = 1, _slowLeft; public static bool Paused;
        public static void Slow(float rate, float seconds) { _slow = rate; _slowLeft = seconds; }
        public static void Reset() { Rate = 1; _slow = 1; _slowLeft = 0; Paused = false; }
        public static void Tick(float raw)
        {
            Udt = Mathf.Min(raw, 0.05f); UNow += Udt; if (_slowLeft > 0) { _slowLeft -= Udt; if (_slowLeft <= 0) _slow = 1; }
            Rate = Mathf.MoveTowards(Rate, _slow, Udt * 7); Dt = Paused ? 0 : Udt * Rate; Now += Dt;
        }
    }

    /// <summary>Сценарии на итераторах: yield return секунды или null (следующий кадр).</summary>
    public sealed class Seq
    {
        sealed class Run { public readonly Stack<IEnumerator> St = new Stack<IEnumerator>(); public float Wait; public bool Unscaled; }
        readonly List<Run> _runs = new List<Run>();
        public void Start(IEnumerator e, bool unscaled = false) { var r = new Run { Unscaled = unscaled }; r.St.Push(e); _runs.Add(r); }
        public void Clear() => _runs.Clear(); public bool Busy => _runs.Count > 0;
        public void Tick()
        {
            for (int i = 0; i < _runs.Count; i++)
            {
                var r = _runs[i]; r.Wait -= r.Unscaled ? Clock.Udt : Clock.Dt; if (r.Wait > 0) continue; if (!r.Unscaled && Clock.Dt <= 0) continue; r.Wait = 0;
                while (r.St.Count > 0)
                {
                    var e = r.St.Peek(); if (!e.MoveNext()) { if (_runs.Count == 0) return; r.St.Pop(); continue; }
                    if (_runs.Count == 0) return; if (e.Current is IEnumerator sub) { r.St.Push(sub); continue; }
                    if (e.Current is float f) r.Wait = f; else if (e.Current is int n) r.Wait = n; break;
                }
                if (r.St.Count == 0) { _runs.Remove(r); i--; }
            }
        }
    }

    /// <summary>Один палец: касание, мышь или синтетический ввод автоигрока. Координаты в пикселях экрана, y вверх.</summary>
    public static class Touch1
    {
        public static bool Down, Held, Up; public static Vector2 Pos, Delta, Start; public static float HeldTime; static bool _was; static Vector2 _last; static float _moved;
        public static bool Tap; // короткое касание без движения
        public static bool Synthetic, SynHeld, SynHeldLast; public static Vector2 SynPos;
        public static float Dx => Delta.x / Mathf.Max(1, Screen.width);
        public static void Tick()
        {
            SynHeldLast = Synthetic && SynHeld; bool h; Vector2 p; if (Synthetic) { h = SynHeld; p = SynPos; } else if (Input.touchCount > 0) { var t = Input.GetTouch(0); h = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled; p = t.position; } else { h = Input.GetMouseButton(0); p = Input.mousePosition; }
            Down = h && !_was; Up = !h && _was; Held = h; if (Down) { _last = Start = p; HeldTime = 0; _moved = 0; } Delta = h || Up ? p - _last : Vector2.zero; if (Up && !Synthetic && Input.touchCount == 0 && !h) Delta = Vector2.zero;
            _moved += Delta.magnitude; if (h || Up) { _last = p; Pos = p; } if (h) HeldTime += Clock.Udt; Tap = Up && HeldTime < 0.35f && _moved < Screen.width * 0.05f; _was = h;
        }
        /// <summary>Палец занят телефоном: для игры его нет.</summary>
        public static void Mute() { Held = false; Eat(); }
        public static void Eat() { Down = Up = Tap = false; Delta = Vector2.zero; }
    }

    public static class Sfx
    {
        static AudioSource[] _src; static AudioSource _music; static int _n; static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>(); public static bool On = true; static float _comboT; static int _combo;
        public static float BeatLen = 0.5f; static float _beatClock; static string _scene = "music", _now = "", _pick = "";
        public static void Init(GameObject host)
        {
            host.AddComponent<AudioListener>(); _src = new AudioSource[10]; for (int i = 0; i < _src.Length; i++) { _src[i] = host.AddComponent<AudioSource>(); _src[i].playOnAwake = false; }
            _music = host.AddComponent<AudioSource>(); _music.loop = true; _music.volume = 0.34f; Track("music");
        }
        /// <summary>Музыка места; если герой включил на телефоне свой трек, звучит он. У каждого трека свой темп, под него танцует весь мир.</summary>
        public static void Track(string scene) { _scene = scene; Apply(); }
        /// <summary>Выбрать трек из телефона (см. Playlist). Ложь — не вышло: файл удалили или забрали разрешение.</summary>
        public static bool Pick(string id) { string was = _pick; _pick = id; if (Apply()) return true; _pick = was == id ? "" : was; _now = ""; Apply(); return false; }
        public static string Now => _now; public static bool FreeBeat => Playlist.FreeBeat(_now);
        static bool Apply()
        {
            string want = _pick == "" ? _scene : _pick; if (_music == null || want == _now) return true; _now = want; _beatClock = 0; BeatLen = Playlist.Beat(want); _music.Stop(); _music.clip = null; OwnMusic.Stop();
            if (want == Playlist.Other) return true; if (want.StartsWith(Playlist.Own, System.StringComparison.Ordinal)) return OwnMusic.Play(want.Substring(Playlist.Own.Length)); _music.clip = Load(want); _music.time = 0; _music.volume = want == "dance" ? 0.46f : Playlist.Find(want) != null ? 0.54f : 0.34f; _music.Play(); return true;
        }
        static AudioClip Load(string n) { if (!Clips.TryGetValue(n, out var c)) { c = Resources.Load<AudioClip>("Audio/" + n); Clips[n] = c; } return c; }
        public static void Play(string name, float vol = 1, float pitch = 1) { if (!On || _src == null) return; var c = Load(name); if (c == null) return; var s = _src[_n++ % _src.Length]; s.Stop(); s.clip = c; s.volume = vol; s.pitch = pitch; s.Play(); }
        /// <summary>Мамалыга звенит всё выше, пока собираешь подряд.</summary>
        public static int Coin() { _combo = Clock.UNow - _comboT < 0.9f ? _combo + 1 : 0; _comboT = Clock.UNow; Play("coin", 0.55f, Mathf.Pow(2, Mathf.Min(_combo, 14) / 12f)); return _combo; }
        public static void Voice(int syllables) { if (On) _voiceLeft = Mathf.Min(9, syllables); }
        static int _voiceLeft; static float _voiceT; static int _vr = 17;
        public static float MusicRate = 1;
        /// <summary>1 в момент удара, плавно к 0 до следующего.</summary>
        public static float Beat { get { float f = 1 - _beatClock / BeatLen % 1; return f * f * f; } }
        public static float BeatTime => _beatClock / BeatLen;
        public static void Tick()
        {
            _voiceT -= Clock.Udt; if (_voiceLeft > 0 && _voiceT <= 0) { _voiceLeft--; _voiceT = 0.085f; _vr = (_vr * 1103515 + 12345) & 0x7fffffff; Play("voice" + _vr / 7 % 6, 0.5f, 0.92f + (_vr / 64 % 30) / 100f); }
            float goal = Clock.Paused ? 0 : MusicRate; OwnMusic.Tick(!Clock.Paused && Player.On, On); if (_music != null) { _music.pitch = Mathf.MoveTowards(_music.pitch, Mathf.Max(0.05f, goal), Clock.Udt * 5); _music.mute = !On || !Player.On; if (_music.isPlaying && _music.time > 0) { _beatClock = _music.time; return; } } _beatClock += Clock.Udt * goal;
        }
    }

    public static class Haptics
    {
        public static bool On = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vib; static bool _init; static int _sdk;
        static void Buzz(long ms, int amp)
        {
            if (!On) return;
            try
            {
                if (!_init) { _init = true; using (var v = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = v.GetStatic<int>("SDK_INT"); using (var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var a = u.GetStatic<AndroidJavaObject>("currentActivity")) _vib = a.Call<AndroidJavaObject>("getSystemService", "vibrator"); }
                if (_sdk < 0) Handheld.Vibrate(); // не выполняется; из-за этой ссылки Unity добавляет разрешение VIBRATE в манифест
                if (_vib == null) return; if (_sdk >= 26) using (var e = new AndroidJavaClass("android.os.VibrationEffect")) using (var o = e.CallStatic<AndroidJavaObject>("createOneShot", ms, amp)) _vib.Call("vibrate", o); else _vib.Call("vibrate", ms);
            }
            catch (Exception) { On = false; }
        }
#else
        static void Buzz(long ms, int amp) { }
#endif
        public static void Light() => Buzz(12, 70); public static void Medium() => Buzz(24, 150); public static void Heavy() => Buzz(55, 255);
    }

    public static class Ease
    {
        public static float Out(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        public static float Back(float t) { t = Mathf.Clamp01(t) - 1; return 1 + t * t * (2.7f * t + 1.7f); }
        /// <summary>Сглаживание, не зависящее от частоты кадров.</summary>
        public static float K(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);
    }
}
