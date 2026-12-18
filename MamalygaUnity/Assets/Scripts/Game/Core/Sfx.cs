using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Синтезированные звуки (никаких аудио-ассетов). Громкость учитывает настройку и тихий режим. Без резких громких звуков.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        static Sfx _i; AudioSource _src; readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        public static float Volume = 0.8f; public static bool Quiet;

        public static void Ensure(Transform parent)
        {
            if (_i) return;
            var go = new GameObject("Sfx"); go.transform.SetParent(parent, false);
            _i = go.AddComponent<Sfx>(); _i._src = go.AddComponent<AudioSource>(); _i._src.playOnAwake = false; _i._src.spatialBlend = 0;
        }

        static AudioClip Make(string key, float seconds, System.Func<float, float> wave)
        {
            if (_i._clips.TryGetValue(key, out var c)) return c;
            int rate = 22050, n = (int)(rate * seconds); var data = new float[n];
            for (int k = 0; k < n; k++) data[k] = Mathf.Clamp(wave(k / (float)rate), -1f, 1f);
            c = AudioClip.Create(key, n, 1, rate, false); c.SetData(data, 0); _i._clips[key] = c; return c;
        }
        static void Play(AudioClip c, float vol) { if (_i == null || c == null) return; _i._src.PlayOneShot(c, vol * Volume * (Quiet ? 0.45f : 1f)); }
        static float Env(float t, float len, float attack = 0.005f) => Mathf.Clamp01(t / attack) * Mathf.Clamp01(1 - t / len);
        static readonly System.Random Noise = new System.Random(7);
        static float N() => (float)(Noise.NextDouble() * 2 - 1);

        public static void Pickup() { if (_i) Play(Make("pick", 0.12f, t => Mathf.Sin(t * 2 * Mathf.PI * (880 + t * 3000)) * Env(t, 0.12f) * 0.5f), 0.5f); }
        public static void Blip(float v = 0.4f) { if (_i) Play(Make("blip", 0.06f, t => Mathf.Sin(t * 2 * Mathf.PI * 600) * Env(t, 0.06f) * 0.4f), v); }
        public static void Jump() { if (_i) Play(Make("jump", 0.15f, t => Mathf.Sin(t * 2 * Mathf.PI * (300 + t * 1500)) * Env(t, 0.15f) * 0.4f), 0.5f); }
        public static void Thud() { if (_i) Play(Make("thud", 0.18f, t => (Mathf.Sin(t * 2 * Mathf.PI * 90) + N() * 0.3f) * Env(t, 0.18f) * 0.6f), 0.6f); }
        public static void Beep() { if (_i) Play(Make("beep", 0.12f, t => Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * 1800)) * Env(t, 0.12f) * 0.18f), 0.6f); }
        public static void Honk() { if (_i) Play(Make("honk", 0.3f, t => Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * (t < 0.14f ? 520 : 440))) * Env(t, 0.3f) * 0.15f), 0.5f); }
        public static void Ding() { if (_i) Play(Make("ding", 0.6f, t => Mathf.Sin(t * 2 * Mathf.PI * 1320) * Mathf.Exp(-t * 6) * 0.35f), 0.5f); }
        public static void Pop() { if (_i) Play(Make("pop", 0.05f, t => N() * Env(t, 0.05f, 0.001f) * 0.6f), 0.5f); }
        /// <summary>Выстрел пушки: глухой, без резкой атаки.</summary>
        public static void Boom() { if (_i) Play(Make("boom", 0.7f, t => (Mathf.Sin(t * 2 * Mathf.PI * (70 - t * 40)) * 0.7f + N() * 0.3f * Mathf.Exp(-t * 8)) * Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 4)), 0.7f); }
        /// <summary>«Пум» издалека: тихий человеческий звук после штатного выстрела (платная шутка).</summary>
        public static void Pum() { if (_i) Play(Make("pum", 0.35f, t => Mathf.Sin(t * 2 * Mathf.PI * (190 - t * 220)) * Env(t, 0.35f, 0.04f) * 0.25f), 0.35f); }
        public static void Whoosh() { if (_i) Play(Make("whoosh", 0.5f, t => N() * Mathf.Sin(t / 0.5f * Mathf.PI) * 0.18f), 0.4f); }
    }
}
