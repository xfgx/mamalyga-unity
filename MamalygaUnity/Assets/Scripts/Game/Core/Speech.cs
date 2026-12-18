using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Реплики-облачка над персонажами. Не перекрывают центр экрана: висят над говорящим и быстро гаснут.</summary>
    public sealed class Speech : MonoBehaviour
    {
        static readonly List<Speech> Live = new List<Speech>();
        Transform _follow; Vector3 _offset; float _life, _age; TextMesh _tm; GameObject _bg;

        public static Speech Say(Transform who, string text, float seconds = 2.6f, float height = 2.3f, float size = 0.32f)
        {
            if (who == null || string.IsNullOrEmpty(text)) return null;
            foreach (var s in Live) if (s && s._follow == who) { Destroy(s.gameObject); }
            var go = new GameObject("Speech");
            var sp = go.AddComponent<Speech>(); sp._follow = who; sp._offset = Vector3.up * height; sp._life = seconds;
            int lines = 1 + text.Length / 22; float w = Mathf.Min(text.Length, 22) * size * 0.56f + 0.3f;
            sp._bg = MeshKit.Part(go.transform, Shape.Box, new Color(1, 1, 1, 0.92f), new Vector3(0, 0, 0.03f), new Vector3(w, lines * size * 1.15f + 0.18f, 0.02f));
            sp._tm = TextKit.Make(go.transform, Wrap(text, 22), Vector3.zero, size, new Color(0.1f, 0.12f, 0.2f));
            go.transform.position = who.position + sp._offset;
            Live.Add(sp); Sfx.Blip(0.25f);
            return sp;
        }

        static string Wrap(string s, int n)
        {
            if (s.Length <= n) return s;
            var words = s.Split(' '); var sb = new System.Text.StringBuilder(); int line = 0;
            foreach (var w in words) { if (line + w.Length > n && line > 0) { sb.Append('\n'); line = 0; } else if (line > 0) { sb.Append(' '); line++; } sb.Append(w); line += w.Length; }
            return sb.ToString();
        }

        void LateUpdate()
        {
            _age += Time.deltaTime;
            if (_follow == null || _age > _life) { Destroy(gameObject); return; }
            transform.position = _follow.position + _offset;
            var cam = Camera.main; if (cam) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            float a = Mathf.Clamp01((_life - _age) / 0.3f) * Mathf.Clamp01(_age / 0.12f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(_age / 0.15f));
            if (_tm) { var c = _tm.color; c.a = a; _tm.color = c; }
        }
        void OnDestroy() { Live.Remove(this); }
        public static void ClearAll() { foreach (var s in Live.ToArray()) if (s) Destroy(s.gameObject); Live.Clear(); }
    }

    /// <summary>Всплывающая цифра «+1» и подобные короткие метки.</summary>
    public sealed class Popup : MonoBehaviour
    {
        float _t; TextMesh _tm;
        public static void At(Vector3 pos, string text, Color c, float size = 0.5f)
        {
            var go = new GameObject("Popup"); go.transform.position = pos;
            var p = go.AddComponent<Popup>(); p._tm = TextKit.Make(go.transform, text, Vector3.zero, size, c);
        }
        void LateUpdate()
        {
            _t += Time.deltaTime; transform.position += Vector3.up * Time.deltaTime * 1.4f;
            var cam = Camera.main; if (cam) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            var col = _tm.color; col.a = 1 - _t / 0.9f; _tm.color = col;
            if (_t > 0.9f) Destroy(gameObject);
        }
    }

    /// <summary>Поворачивает объект лицом к камере (таблички, силуэты).</summary>
    public sealed class Billboard : MonoBehaviour
    {
        public bool yOnly = true;
        void LateUpdate()
        {
            var cam = Camera.main; if (!cam) return;
            var d = transform.position - cam.transform.position; if (yOnly) d.y = 0;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d);
        }
    }

    public sealed class Spin : MonoBehaviour { public Vector3 speed = new Vector3(0, 60, 0); void Update() { transform.Rotate(speed * Time.deltaTime, Space.Self); } }
    public sealed class Bob : MonoBehaviour { public float amp = 0.12f, freq = 2f; Vector3 _base; float _o; void Start() { _base = transform.localPosition; _o = Random.value * 6; } void Update() { transform.localPosition = _base + Vector3.up * Mathf.Sin(Time.time * freq + _o) * amp; } }
}
