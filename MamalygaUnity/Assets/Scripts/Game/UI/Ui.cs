using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Интерфейс на собственных сетках: ширина 1080 единиц (на планшетах больше, чтобы высота была не меньше 1920), начало координат — центр экрана.</summary>
    public static class Ui
    {
        public const int Layer = 5; public static Camera Cam; public static Transform Root; public static float W = 1080, H = 1920, Top = 900, Bottom = -900;
        public static readonly List<Btn> Buttons = new List<Btn>(); static int _sw, _sh;
        public static readonly Color Ink = Palette.Hex(0x12305F), Panel = Palette.Hex(0xF4FAFF), Gold = Palette.Hex(0xFFC62E), Red = Palette.Hex(0xE93B4E), Green = Palette.Hex(0x35C977), Cyan = Palette.Hex(0x19B4FF);

        public static void Init(Transform parent)
        {
            var g = new GameObject("ui-camera"); g.transform.SetParent(parent, false); g.transform.localPosition = new Vector3(0, 500, -50); Cam = g.AddComponent<Camera>(); Cam.orthographic = true; Cam.clearFlags = CameraClearFlags.Depth; Cam.cullingMask = 1 << Layer; Cam.depth = 10; Cam.nearClipPlane = 1; Cam.farClipPlane = 100;
            var r = new GameObject("ui"); r.transform.SetParent(parent, false); r.transform.localPosition = new Vector3(0, 500, 0); Root = r.transform; Fit();
        }
        public static bool Fit()
        {
            if (_sw == Screen.width && _sh == Screen.height) return false; _sw = Screen.width; _sh = Screen.height; W = Mathf.Max(1080f, 1920f * _sw / Mathf.Max(1, _sh)); float px = W / _sw; H = _sh * px; Cam.orthographicSize = H * 0.5f * 0.01f; Root.localScale = new Vector3(0.01f, 0.01f, 0.01f);
            var s = Screen.safeArea; Top = H * 0.5f - (_sh - s.yMax) * px - 30; Bottom = -H * 0.5f + s.yMin * px + 30; return true;
        }
        public static Vector2 FromPx(Vector2 p) => new Vector2((p.x / Screen.width - 0.5f) * W, (p.y / Screen.height - 0.5f) * H);
        public static Vector2 ToPx(Vector2 u) => new Vector2((u.x / W + 0.5f) * Screen.width, (u.y / H + 0.5f) * Screen.height);
        /// <summary>Точка мира → координаты интерфейса.</summary>
        public static Vector2 FromWorld(Camera cam, Vector3 w) { var p = cam.WorldToScreenPoint(w); return FromPx(new Vector2(p.x, p.y)); }

        public static Transform Group(Transform parent, Vector2 pos, string name = "group") { var g = new GameObject(name) { layer = Layer }; g.transform.SetParent(parent, false); g.transform.localPosition = pos; return g.transform; }
        public static Shape Rect(Transform parent, Vector2 pos, Vector2 size, float r, Color top, Color bottom, int order) { var b = new MeshB(); b.Round(0, 0, size.x, size.y, r, top, bottom); return new Shape(parent, pos, b, order); }
        public static Shape Rect(Transform parent, Vector2 pos, Vector2 size, float r, Color c, int order) => Rect(parent, pos, size, r, c, c, order);
        public static Label Text(Transform parent, string t, Vector2 pos, float size, Color c, int order, float maxW = 0, float align = 0) => new Label(parent, t, pos, size, c, new Color(c.r, c.g, c.b, 1), 0.02f, true, order, maxW, align);
        /// <summary>Белый текст с жирным контуром, как субтитры ролика.</summary>
        public static Label Stroke(Transform parent, string t, Vector2 pos, float size, Color c, Color outline, int order, float maxW = 0, float align = 0, float w = 0.36f) => new Label(parent, t, pos, size, c, outline, w, true, order, maxW, align);

        public static bool Press(Vector2 px, bool down, bool up, Transform only = null)
        {
            var p = FromPx(px); bool any = false;
            for (int i = Buttons.Count - 1; i >= 0; i--) { if (i >= Buttons.Count) continue; var b = Buttons[i]; if (!b.Visible || only && !b.tr.IsChildOf(only)) continue; bool hit = b.Hit(p); if (down && hit) { b.Pressed = true; any = true; break; } if (up && b.Pressed) { b.Pressed = false; any = true; if (hit) b.Fire(); break; } }
            if (up) foreach (var b in Buttons) b.Pressed = false; return any;
        }
        public static void Tick() { for (int i = 0; i < Buttons.Count; i++) Buttons[i].Tick(); }
        public static void Destroy(Transform t) { Buttons.RemoveAll(b => b.tr == null || b.tr == t || b.tr.IsChildOf(t)); UnityEngine.Object.Destroy(t.gameObject); }
    }

    public sealed class Shape
    {
        public readonly GameObject go; public Transform tr => go.transform; readonly MeshRenderer _r; readonly MaterialPropertyBlock _m = new MaterialPropertyBlock(); Color _c = Color.white;
        public Shape(Transform parent, Vector2 pos, MeshB b, int order)
        {
            go = new GameObject("shape") { layer = Ui.Layer }; go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("shape"); _r = go.AddComponent<MeshRenderer>(); _r.sharedMaterial = Kit.FlatUi; _r.sortingOrder = order;
            _r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _r.receiveShadows = false;
        }
        public Color Tint { get => _c; set { if (_c == value) return; _c = value; _m.SetColor("_Color", value); _r.SetPropertyBlock(_m); } }
        public float Alpha { set => Tint = new Color(_c.r, _c.g, _c.b, value); }
        public bool Active { get => go.activeSelf; set { if (go.activeSelf != value) go.SetActive(value); } }
    }

    /// <summary>Пухлая кнопка с «губой» снизу: нажатие утапливает лицо.</summary>
    public sealed class Btn
    {
        public readonly Transform tr; readonly Transform _face; public readonly Label Title, Sub; readonly Vector2 _size; public Action OnClick; public bool Pressed, Pulse; float _press; readonly Shape _bg, _lip; public bool Enabled = true; public float Pad = 14;
        public Btn(Transform parent, Vector2 pos, Vector2 size, string title, Color col, Action click, int order = 100, float textSize = 64, string sub = null, float radius = 44)
        {
            tr = Ui.Group(parent, pos, "btn"); _size = size; OnClick = click; var dark = Color.Lerp(col, new Color(0, 0.05f, 0.25f), 0.38f);
            Ui.Rect(tr, new Vector2(0, -20), size + new Vector2(10, 10), radius + 5, new Color(0, 0.1f, 0.35f, 0.18f), order); _lip = Ui.Rect(tr, new Vector2(0, -12), size, radius, dark, order + 1); _face = Ui.Group(tr, Vector2.zero, "face");
            _bg = Ui.Rect(_face, Vector2.zero, size, radius, Color.Lerp(col, Color.white, 0.22f), col, order + 2);
            Title = Ui.Stroke(_face, title, new Vector2(0, sub != null ? size.y * 0.15f : 4), textSize, Color.white, dark, order + 3, 40 - size.x, 0, 0.26f); if (sub != null) Sub = Ui.Stroke(_face, sub, new Vector2(0, -size.y * 0.23f), textSize * 0.72f, Ui.Gold, dark, order + 3, 40 - size.x, 0, 0.30f);
            Ui.Buttons.Add(this);
        }
        public bool Visible => tr != null && tr.gameObject.activeInHierarchy;
        public bool Active { set { if (tr.gameObject.activeSelf != value) tr.gameObject.SetActive(value); } }
        public Vector2 Center { get { var p = Ui.Root.InverseTransformPoint(tr.position); return new Vector2(p.x, p.y); } }
        public bool Hit(Vector2 p) { var c = Center; float s = tr.lossyScale.x / Ui.Root.lossyScale.x; return Mathf.Abs(p.x - c.x) < _size.x * 0.5f * s + Pad && Mathf.Abs(p.y - c.y) < _size.y * 0.5f * s + Pad; }
        public void Fire() { if (!Enabled) { Sfx.Play("error", 0.5f); return; } Sfx.Play("tap", 0.8f); Haptics.Light(); OnClick?.Invoke(); }
        public void SetDim(bool dim) { var c = dim ? new Color(0.72f, 0.78f, 0.88f, 1) : Color.white; _bg.Tint = c; _lip.Tint = c; }
        public void Tick()
        {
            if (tr == null) return; _press = Mathf.MoveTowards(_press, Pressed ? 1 : 0, Clock.Udt * 14); _face.localPosition = new Vector3(0, -10 * _press, 0); if (Pulse) { float k = 1 + 0.05f * Sfx.Beat; tr.localScale = new Vector3(k, k, 1); }
        }
    }

    /// <summary>Короткие анимации в реальном времени.</summary>
    public static class Tween
    {
        sealed class T { public float t, d; public Action<float> f; public Action done; }
        static readonly List<T> L = new List<T>();
        public static void Go(float dur, Action<float> f, Action done = null, float delay = 0) { L.Add(new T { d = dur, f = f, done = done, t = -delay }); if (delay <= 0) f(0); }
        public static void Clear() => L.Clear();
        public static void Tick() { for (int i = 0; i < L.Count; i++) { var a = L[i]; a.t += Clock.Udt; if (a.t < 0) continue; float k = Mathf.Clamp01(a.t / a.d); a.f(k); if (k >= 1 && i < L.Count && L[i] == a) { L.RemoveAt(i--); a.done?.Invoke(); } } }
    }
}
