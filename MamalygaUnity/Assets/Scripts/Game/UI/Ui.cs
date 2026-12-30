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
public static readonly Color Ink = Palette.Hex(0x12305F), Gold = Palette.Hex(0xFFC62E), Red = Palette.Hex(0xE93B4E), Green = Palette.Hex(0x35C977), Cyan = Palette.Hex(0x19B4FF);
        /// <summary>Меню: тёмное стекло, белый текст, золото только на главном.</summary>
        public static readonly Color Main = Palette.Hex(0xFFBE2B), Night = Palette.Hex(0x0D1428), Glass = new Color(0.075f, 0.105f, 0.20f, 0.74f), Solid = new Color(0.075f, 0.105f, 0.20f, 0.965f), Line = new Color(1, 1, 1, 0.13f), Soft = Palette.Hex(0xA9B6D3), Dim = new Color(1, 1, 1, 0.10f);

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
        public static Shape Rect(Transform parent, Vector2 pos, Vector2 size, float r, Color top, Color bottom, int order) { var b = new MeshB(); b.Pill(size.x, size.y, r, top, bottom); return new Shape(parent, pos, b, order, Kit.Box); }
        /// <summary>Тонкая рамка.</summary>
        public static Shape Edge(Transform parent, Vector2 pos, Vector2 size, float r, Color top, Color bottom, int order, float w = 2.5f) { var b = new MeshB(); b.Pill(size.x, size.y, r, top, bottom, 0, w); return new Shape(parent, pos, b, order, Kit.Box); }
        /// <summary>Мягкая тень.</summary>
        public static Shape Shade(Transform parent, Vector2 pos, Vector2 size, float r, Color c, int order, float soft = 34) { var b = new MeshB(); b.Pill(size.x, size.y, r, c, c, soft); return new Shape(parent, pos, b, order, Kit.Box); }
        /// <summary>Стеклянная плашка: тень, заливка, светлая кромка. Занимает три слоя, начиная с order.</summary>
        public static Shape Pane(Transform parent, Vector2 pos, Vector2 size, float r, int order, bool solid = false) { Shade(parent, pos - new Vector2(0, 10), size, r, new Color(0, 0.01f, 0.05f, solid ? 0.5f : 0.28f), order); var c = solid ? Solid : Glass; var f = Rect(parent, pos, size, r, Color.Lerp(c, new Color(0.30f, 0.38f, 0.62f, c.a), 0.22f), c, order + 1); Edge(parent, pos, size, r, new Color(1, 1, 1, 0.26f), new Color(1, 1, 1, 0.05f), order + 2); return f; }
        /// <summary>Текст поверх мира: белый, с мягкой тёмной каймой вместо толстого контура.</summary>
        public static Label Air(Transform parent, string t, Vector2 pos, float size, Color c, int order, float maxW = 0, float align = 0) => new Label(parent, t, pos, size, c, new Color(0.03f, 0.05f, 0.12f, 0.75f), 0.20f, true, order, maxW, align);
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
        public Shape(Transform parent, Vector2 pos, MeshB b, int order, Material mat = null)
        {
            go = new GameObject("shape") { layer = Ui.Layer }; go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("shape"); _r = go.AddComponent<MeshRenderer>(); _r.sharedMaterial = mat != null ? mat : Kit.FlatUi; _r.sortingOrder = order;
            _r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _r.receiveShadows = false;
        }
        public Color Tint { get => _c; set { if (_c == value) return; _c = value; _m.SetColor("_Color", value); _r.SetPropertyBlock(_m); } }
        public float Alpha { set => Tint = new Color(_c.r, _c.g, _c.b, value); }
        public bool Active { get => go.activeSelf; set { if (go.activeSelf != value) go.SetActive(value); } }
    }

    /// <summary>Кнопка. Цвет решает вид: непрозрачный — заливка, прозрачный — стекло с кромкой, alpha 0 — только надпись и иконка. На светлом текст тёмный. Нажатие чуть вдавливает.</summary>
    public sealed class Btn
    {
        public readonly Transform tr; readonly Transform _face; public readonly Label Title, Sub; readonly Vector2 _size; public Action OnClick; public bool Pressed, Pulse; float _press; readonly Shape _bg; readonly Shape _gleam; public bool Enabled = true; public float Pad = 14;
        public Btn(Transform parent, Vector2 pos, Vector2 size, string title, Color col, Action click, int order = 100, float textSize = 64, string sub = null, float radius = 44)
        {
            tr = Ui.Group(parent, pos, "btn"); _size = size; OnClick = click; bool bare = col.a < 0.01f, glass = !bare && col.a < 0.9f, light = !glass && !bare && col.r * 0.35f + col.g * 0.55f + col.b * 0.10f > 0.66f; radius = Mathf.Min(radius, Mathf.Min(size.x, size.y) * 0.5f); _face = Ui.Group(tr, Vector2.zero, "face");
            if (!bare) { Ui.Shade(_face, new Vector2(0, -9), size, radius, glass ? new Color(0, 0.01f, 0.05f, 0.22f) : new Color(col.r * 0.25f, col.g * 0.22f, col.b * 0.30f, 0.42f), order, 22); _bg = Ui.Rect(_face, Vector2.zero, size, radius, glass ? Color.Lerp(col, new Color(0.45f, 0.55f, 0.85f, col.a), 0.24f) : Color.Lerp(col, Color.white, 0.20f), glass ? col : Color.Lerp(col, light ? new Color(0.94f, 0.42f, 0.02f) : new Color(0, 0.02f, 0.15f), 0.20f), order + 1); _gleam = Ui.Edge(_face, Vector2.zero, size, radius, new Color(1, 1, 1, glass ? 0.28f : 0.55f), new Color(1, 1, 1, glass ? 0.05f : 0.08f), order + 2); }
            var tc = light ? Palette.Hex(0x3B1F00) : Color.white; Title = light ? new Label(_face, title, new Vector2(0, sub != null ? size.y * 0.15f : 0), textSize, tc, new Color(1, 0.93f, 0.6f, 0.55f), 0.10f, true, order + 3, 44 - size.x) : new Label(_face, title, new Vector2(0, sub != null ? size.y * 0.15f : 0), textSize, tc, new Color(0.02f, 0.04f, 0.10f, 0.55f), 0.14f, true, order + 3, 44 - size.x);
            if (sub != null) Sub = new Label(_face, sub, new Vector2(0, -size.y * 0.23f), textSize * 0.72f, light ? tc : Ui.Gold, new Color(0.02f, 0.04f, 0.10f, light ? 0 : 0.55f), light ? 0.02f : 0.14f, true, order + 3, 44 - size.x); Ui.Buttons.Add(this);
        }
        public bool Visible => tr != null && tr.gameObject.activeInHierarchy;
        public bool Active { set { if (tr.gameObject.activeSelf != value) tr.gameObject.SetActive(value); } }
        public Vector2 Center { get { var p = Ui.Root.InverseTransformPoint(tr.position); return new Vector2(p.x, p.y); } }
        public bool Hit(Vector2 p) { var c = Center; float s = tr.lossyScale.x / Ui.Root.lossyScale.x; return Mathf.Abs(p.x - c.x) < _size.x * 0.5f * s + Pad && Mathf.Abs(p.y - c.y) < _size.y * 0.5f * s + Pad; }
        public void Fire() { if (!Enabled) { Sfx.Play("error", 0.5f); return; } Sfx.Play("tap", 0.8f); Haptics.Light(); OnClick?.Invoke(); }
        public void Tick()
        {
            if (tr == null) return; _press = Mathf.MoveTowards(_press, Pressed ? 1 : 0, Clock.Udt * 12); float k = 1 - 0.05f * _press; _face.localScale = new Vector3(k, k, 1); if (_bg != null) { float d = 1 - 0.16f * _press; _bg.Tint = new Color(d, d, d, 1); }
            if (Pulse) { k = 1 + 0.025f * Sfx.Beat; tr.localScale = new Vector3(k, k, 1); if (_gleam != null) _gleam.Alpha = 0.7f + 0.3f * Sfx.Beat; }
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
