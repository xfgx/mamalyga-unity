using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Жесты одного пальца. Каждый жест срабатывает один раз за касание. Тач, мышь (редактор) и синтетический ввод автотестов.</summary>
    public sealed class GestureInput : MonoBehaviour
    {
        public static GestureInput I;
        public static readonly List<Rect> BlockedRects = new List<Rect>(); // кнопки HUD (в координатах экрана, y сверху)

        public bool Down, Held, Up, Tap, SwipeUp, SwipeDown, LongPress, Swiped;
        public Vector2 Pos, StartPos, Delta; public float HeldTime;
        public bool Enabled = true;
        bool _tracking, _longFired; float _start; Vector2 _last;

        // синтетический ввод (автотесты): очередь событий «нажал/двинул/отпустил», одно событие за кадр
        struct Ev { public int kind; public Vector2 p; }
        readonly Queue<Ev> _inj = new Queue<Ev>(); bool _synHeld; Vector2 _synPos;
        public bool SyntheticActive => _inj.Count > 0 || _synHeld;
        public void InjectDown(Vector2 p) => _inj.Enqueue(new Ev { kind = 0, p = p });
        public void InjectMove(Vector2 p) => _inj.Enqueue(new Ev { kind = 1, p = p });
        public void InjectUp(Vector2 p) => _inj.Enqueue(new Ev { kind = 2, p = p });
        public void InjectTap(Vector2 p) { InjectDown(p); InjectUp(p); }
        public void InjectSwipe(Vector2 from, Vector2 to) { InjectDown(from); InjectMove(Vector2.Lerp(from, to, 0.5f)); InjectUp(to); }

        void Awake() { I = this; }

        void Update()
        {
            Down = Up = Tap = SwipeUp = SwipeDown = LongPress = false; Delta = Vector2.zero;
            bool pressed, began, ended; Vector2 p;
            if (_inj.Count > 0 || _synHeld)
            {
                p = _synPos; began = ended = false;
                if (_inj.Count > 0)
                {
                    var e = _inj.Dequeue(); p = e.p;
                    if (e.kind == 0) { began = true; _synHeld = true; }
                    else if (e.kind == 2) { ended = true; _synHeld = false; }
                }
                _synPos = p; pressed = _synHeld || ended;
            }
            else if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0); p = t.position;
                began = t.phase == TouchPhase.Began; ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled; pressed = !ended;
            }
            else
            {
                p = Input.mousePosition; began = Input.GetMouseButtonDown(0); ended = Input.GetMouseButtonUp(0); pressed = Input.GetMouseButton(0) || ended;
            }
            if (!Enabled) { _tracking = false; Held = false; return; }
            if (began)
            {
                var gui = new Vector2(p.x, Screen.height - p.y);
                foreach (var r in BlockedRects) if (r.Contains(gui)) return; // касание кнопок интерфейса не передаётся герою
                _tracking = true; Swiped = false; _longFired = false; _start = Time.time; StartPos = _last = p; Down = true;
            }
            if (!_tracking) { Held = false; return; }
            Pos = p; Delta = p - _last; _last = p; HeldTime = Time.time - _start; Held = pressed && !ended;
            float H = Mathf.Max(480, Screen.height);
            var move = p - StartPos;
            // свайп — только быстрый взмах; медленное ведение остаётся ведением/джойстиком
            bool vertical = Mathf.Abs(move.y) > H * 0.06f && Mathf.Abs(move.y) > Mathf.Abs(move.x) * 1.3f;
            if (!Swiped && vertical && (HeldTime < 0.22f || (ended && HeldTime < 0.35f)))
            {
                Swiped = true; if (move.y > 0) SwipeUp = true; else SwipeDown = true;
            }
            if (!Swiped && !_longFired && HeldTime > 0.45f && move.magnitude < H * 0.025f) { _longFired = true; LongPress = true; }
            if (ended)
            {
                Up = true; _tracking = false; Held = false;
                if (!Swiped && !_longFired && HeldTime < 0.3f && move.magnitude < H * 0.03f) Tap = true;
            }
        }

        /// <summary>Горизонтальное ведение пальца в пикселях, приведённое к ширине 1080.</summary>
        public float DragX => (Held && !Swiped) ? Delta.x * 1080f / Mathf.Max(320, Screen.width) : 0f;
        /// <summary>Смещение пальца от точки касания (виртуальный джойстик), нормированное к высоте экрана.</summary>
        public Vector2 Stick => Held && !Swiped ? (Pos - StartPos) / Mathf.Max(480, Screen.height) : Vector2.zero;
    }
}
