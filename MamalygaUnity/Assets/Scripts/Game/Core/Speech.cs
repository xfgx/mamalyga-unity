using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Реплики — в экранном интерфейсе с постоянным размером: одна читаемая строка за раз, действие игрока приоритетнее болтовни,
    /// повторы подавляются. Текст не ложится на героя, ворота, кромку или штрихкод.</summary>
    public static class Speech
    {
        public enum Prio { Chatter = 0, Reaction = 1, Action = 2 }
        public sealed class Line { public string who, text; public float until, shownAt; public Prio prio; }
        public static Line Current;
        static readonly Dictionary<string, float> Recent = new Dictionary<string, float>();
        public static bool QuietChatter;

        public static void Say(Transform who, string text, float seconds = 2.6f, float height = 2.3f, float size = 0.32f) => Say(who, text, seconds, Prio.Reaction);

        public static void Say(Transform who, string text, float seconds, Prio prio)
        {
            if (string.IsNullOrEmpty(text)) return;
            float now = Time.time;
            if (prio == Prio.Chatter && QuietChatter) return;
            if (Recent.TryGetValue(text, out float t) && now - t < 10f && prio != Prio.Action) return; // повтор
            if (Current != null && now < Current.until)
            {
                if (prio < Current.prio) return;
                if (prio == Current.prio && prio == Prio.Chatter) return;
            }
            Recent[text] = now;
            Current = new Line { who = NameOf(who), text = text, until = now + Mathf.Max(1.4f, seconds), shownAt = now, prio = prio };
            Sfx.Blip(0.2f);
        }

        static string NameOf(Transform who)
        {
            if (who == null) return "";
            var rig = who.GetComponentInParent<Rig>();
            if (rig != null)
            {
                if (who.GetComponentInParent<Hero>() != null) return "Ты";
                var ch = Mamalyga.Core.CharacterCatalog.Get(rig.look.tag ?? ""); if (ch != null) return ch.Name;
                return rig.speaker ?? "";
            }
            var sp = who.GetComponentInParent<SpeakerName>(); return sp ? sp.title : "";
        }
        public static void ClearAll() { Current = null; Recent.Clear(); }
    }

    /// <summary>Подпись говорящего для предметов (дверь, гидрант, коробка).</summary>
    public sealed class SpeakerName : MonoBehaviour { public string title; }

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
            var cam = Camera.main; if (cam) { transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position); transform.localScale = Vector3.one * Mathf.Clamp(Vector3.Distance(cam.transform.position, transform.position) / 12f, 0.25f, 2.5f); }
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
