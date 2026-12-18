using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Жесты одного пальца. Каждый жест срабатывает один раз за касание. Работает с тачем и мышью (редактор).</summary>
    public sealed class GestureInput : MonoBehaviour
    {
        public static GestureInput I;
        public static readonly List<Rect> BlockedRects = new List<Rect>(); // кнопки HUD (в координатах IMGUI, y сверху)

        public bool Down, Held, Up, Tap, SwipeUp, SwipeDown, LongPress, Swiped;
        public Vector2 Pos, StartPos, Delta; public float HeldTime;
        public bool Enabled = true;
        bool _tracking, _longFired; float _start; Vector2 _last;

        void Awake() { I = this; }

        void Update()
        {
            Down = Up = Tap = SwipeUp = SwipeDown = LongPress = false; Delta = Vector2.zero;
            bool pressed, began, ended; Vector2 p;
            if (Input.touchCount > 0)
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
                foreach (var r in BlockedRects) if (r.Contains(gui)) return;
                _tracking = true; Swiped = false; _longFired = false; _start = Time.unscaledTime; StartPos = _last = p; Down = true;
            }
            if (!_tracking) { Held = false; return; }
            Pos = p; Delta = p - _last; _last = p; HeldTime = Time.unscaledTime - _start; Held = pressed && !ended;
            float H = Mathf.Max(480, Screen.height);
            var move = p - StartPos;
            if (!Swiped && HeldTime < 0.45f && Mathf.Abs(move.y) > H * 0.06f && Mathf.Abs(move.y) > Mathf.Abs(move.x) * 1.3f)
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
    }
}
