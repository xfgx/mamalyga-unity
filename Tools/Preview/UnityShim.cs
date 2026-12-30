// Минимальная замена UnityEngine: ровно то, чем пользуется игра. Математика и соглашения (левая система координат, порядок Эйлера) — как в Unity.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = 3.14159265f, Deg2Rad = PI / 180, Rad2Deg = 180 / PI;
        public static float Sin(float x) => MathF.Sin(x); public static float Cos(float x) => MathF.Cos(x); public static float Tan(float x) => MathF.Tan(x); public static float Atan(float x) => MathF.Atan(x); public static float Atan2(float y, float x) => MathF.Atan2(y, x); public static float Sqrt(float x) => MathF.Sqrt(x); public static float Exp(float x) => MathF.Exp(x); public static float Pow(float a, float b) => MathF.Pow(a, b); public static float Log(float a, float b) => MathF.Log(a, b);
        public static float Abs(float x) => MathF.Abs(x); public static int Abs(int x) => Math.Abs(x); public static float Min(float a, float b) => a < b ? a : b; public static float Max(float a, float b) => a > b ? a : b; public static int Min(int a, int b) => a < b ? a : b; public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x; public static int Clamp(int x, int a, int b) => x < a ? a : x > b ? b : x; public static float Clamp01(float x) => Clamp(x, 0, 1); public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d; public static float Sign(float x) => x >= 0 ? 1 : -1;
        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0, l); public static float PingPong(float t, float l) { t = Repeat(t, l * 2); return l - Abs(t - l); } public static int FloorToInt(float x) => (int)MathF.Floor(x); public static int CeilToInt(float x) => (int)MathF.Ceiling(x);
    }
    public struct Vector2
    {
        public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public static Vector2 zero => default; public float magnitude => MathF.Sqrt(x * x + y * y); public float sqrMagnitude => x * x + y * y; public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y); public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k); public static Vector2 operator *(float k, Vector2 a) => a * k; public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k); public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y; public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y); public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
    }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public Vector3(float x, float y) : this(x, y, 0) { }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 left => new Vector3(-1, 0, 0); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => MathF.Sqrt(sqrMagnitude); public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z); public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k); public static Vector3 operator *(float k, Vector3 a) => a * k; public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t); public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Quaternion
    {
        public float x, y, z, w; public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float deg, Vector3 a) { a = a.normalized; float h = deg * Mathf.Deg2Rad * 0.5f, s = MathF.Sin(h); return new Quaternion(a.x * s, a.y * s, a.z * s, MathF.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = Vector3.Cross(u, v) * 2; return v + t * q.w + Vector3.Cross(u, t); }
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w); Quaternion N() { float m = MathF.Sqrt(x * x + y * y + z * z + w * w); return m < 1e-9f ? identity : new Quaternion(x / m, y / m, z / m, w / m); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { t = Mathf.Clamp01(t); float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; if (d < 0) { d = -d; b = new Quaternion(-b.x, -b.y, -b.z, -b.w); } float p, q; if (d > 0.9995f) { p = 1 - t; q = t; } else { float o = MathF.Acos(d), s = MathF.Sin(o); p = MathF.Sin((1 - t) * o) / s; q = MathF.Sin(t * o) / s; } return new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q).N(); }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b) { a = a.normalized; b = b.normalized; float d = Vector3.Dot(a, b); if (d < -0.99999f) { var ax = Vector3.Cross(a, Vector3.right); if (ax.sqrMagnitude < 1e-6f) ax = Vector3.Cross(a, Vector3.up); return AngleAxis(180, ax); } var c = Vector3.Cross(a, b); return new Quaternion(c.x, c.y, c.z, 1 + d).N(); }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 u)
        {
            f = f.normalized; var r = Vector3.Cross(u, f); if (r.sqrMagnitude < 1e-8f) return FromToRotation(Vector3.forward, f); r = r.normalized; u = Vector3.Cross(f, r); float m00 = r.x, m10 = r.y, m20 = r.z, m01 = u.x, m11 = u.y, m21 = u.z, m02 = f.x, m12 = f.y, m22 = f.z, t = m00 + m11 + m22;
            if (t > 0) { float s = MathF.Sqrt(t + 1) * 2; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, s / 4); } if (m00 > m11 && m00 > m22) { float s = MathF.Sqrt(1 + m00 - m11 - m22) * 2; return new Quaternion(s / 4, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); } if (m11 > m22) { float s = MathF.Sqrt(1 + m11 - m00 - m22) * 2; return new Quaternion((m01 + m10) / s, s / 4, (m12 + m21) / s, (m02 - m20) / s); } { float s = MathF.Sqrt(1 + m22 - m00 - m11) * 2; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, s / 4, (m10 - m01) / s); }
        }
    }
    public struct Matrix4x4 // столбцы X, Y, Z, T
    {
        public Vector3 X, Y, Z, T; public static Matrix4x4 identity => new Matrix4x4 { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }; public static Matrix4x4 Translate(Vector3 v) { var m = identity; m.T = v; return m; }
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => new Matrix4x4 { X = q * new Vector3(s.x, 0, 0), Y = q * new Vector3(0, s.y, 0), Z = q * new Vector3(0, 0, s.z), T = p };
        public Vector3 Dir(Vector3 v) => X * v.x + Y * v.y + Z * v.z; public Vector3 MultiplyPoint3x4(Vector3 v) => Dir(v) + T; public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4 { X = a.Dir(b.X), Y = a.Dir(b.Y), Z = a.Dir(b.Z), T = a.MultiplyPoint3x4(b.T) };
        public Matrix4x4 Inv() { var c0 = Vector3.Cross(Y, Z); var c1 = Vector3.Cross(Z, X); var c2 = Vector3.Cross(X, Y); float d = Vector3.Dot(X, c0); if (MathF.Abs(d) < 1e-20f) return identity; c0 /= d; c1 /= d; c2 /= d; var r = new Matrix4x4 { X = new Vector3(c0.x, c1.x, c2.x), Y = new Vector3(c0.y, c1.y, c2.y), Z = new Vector3(c0.z, c1.z, c2.z) }; r.T = -r.Dir(T); return r; }
    }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0);
        public static Color Lerp(Color p, Color q, float t) { t = Mathf.Clamp01(t); return new Color(p.r + (q.r - p.r) * t, p.g + (q.g - p.g) * t, p.b + (q.b - p.b) * t, p.a + (q.a - p.a) * t); } public static bool operator ==(Color p, Color q) => p.r == q.r && p.g == q.g && p.b == q.b && p.a == q.a; public static bool operator !=(Color p, Color q) => !(p == q); public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } static byte F(float v) => (byte)(Mathf.Clamp01(v) * 255 + 0.5f); public static implicit operator Color32(Color c) => new Color32(F(c.r), F(c.g), F(c.b), F(c.a)); public override string ToString() => $"RGBA({r}, {g}, {b}, {a})"; }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } }
    public struct Rect { public float xMin, yMin, width, height; public float xMax => xMin + width; public float yMax => yMin + height; public Rect(float x, float y, float w, float h) { xMin = x; yMin = y; width = w; height = h; } }

    public class Object
    {
        public string name = ""; public bool Dead; static int _id; public readonly int Id = ++_id; static bool Gone(Object o) => o is null || o.Dead; public static bool operator ==(Object a, Object b) => Gone(a) ? Gone(b) : !Gone(b) && ReferenceEquals(a, b); public static bool operator !=(Object a, Object b) => !(a == b); public static implicit operator bool(Object o) => !Gone(o);
        public static void Destroy(Object o) { if (Gone(o)) return; if (o is GameObject g) g.Kill(); else o.Dead = true; } public static void DontDestroyOnLoad(Object o) { } public static T[] FindObjectsOfType<T>() => new T[0];
    }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>(); }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    public sealed class GameObject : Object
    {
        public Transform transform; public int layer; readonly List<Component> _c = new List<Component>(); bool _self = true; public static readonly List<GameObject> All = new List<GameObject>();
        public GameObject(string n = "") { name = n; transform = new Transform { gameObject = this }; _c.Add(transform); All.Add(this); } public T AddComponent<T>() where T : Component, new() { var t = new T { gameObject = this }; _c.Add(t); t.GetType().GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(t, null); return t; } public T GetComponent<T>() where T : Component { foreach (var c in _c) if (c is T t) return t; return null; }
        public bool activeSelf => _self; public bool activeInHierarchy { get { for (var t = transform; t is not null; t = t.Par) if (!t.gameObject._self) return false; return true; } } public void SetActive(bool b) { if (Dead) throw new Exception("SetActive на удалённом " + name); _self = b; }
        internal void Kill() { Dead = true; foreach (var c in _c) c.Dead = true; transform.Par?.Kids.Remove(transform); foreach (var k in transform.Kids.ToArray()) k.gameObject.Kill(); } public static void Sweep() => All.RemoveAll(g => g.Dead);
    }
    public sealed class Transform : Component, IEnumerable
    {
        internal Transform Par; internal readonly List<Transform> Kids = new List<Transform>(); Vector3 _p, _s = Vector3.one; Quaternion _r = Quaternion.identity; Matrix4x4 _w; bool _dirty = true; void Dirty() { if (Dead) throw new Exception("Transform удалённого " + gameObject.name); if (_dirty) return; _dirty = true; foreach (var k in Kids) k.Dirty(); }
        public Vector3 localPosition { get => _p; set { _p = value; Dirty(); } } public Quaternion localRotation { get => _r; set { _r = value; Dirty(); } } public Vector3 localScale { get => _s; set { _s = value; Dirty(); } }
        public Matrix4x4 W { get { if (_dirty) { var l = Matrix4x4.TRS(_p, _r, _s); _w = Par is null ? l : Par.W * l; _dirty = false; } return _w; } } public Matrix4x4 localToWorldMatrix => W;
        public Vector3 position { get => W.T; set => localPosition = Par is null ? value : Par.W.Inv().MultiplyPoint3x4(value); } public Quaternion rotation { get => Par is null ? _r : Par.rotation * _r; set => localRotation = Par is null ? value : Quaternion.Inverse(Par.rotation) * value; } public Vector3 lossyScale => new Vector3(W.X.magnitude, W.Y.magnitude, W.Z.magnitude); public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; }
        public Vector3 forward => rotation * Vector3.forward; public Vector3 up => rotation * Vector3.up; public Vector3 right => rotation * Vector3.right; public Vector3 TransformPoint(Vector3 v) => W.MultiplyPoint3x4(v); public Vector3 InverseTransformPoint(Vector3 v) => W.Inv().MultiplyPoint3x4(v);
        public Transform parent => Par; public void SetParent(Transform p, bool keep) { var wp = position; var wr = rotation; Par?.Kids.Remove(this); Par = p; p?.Kids.Add(this); _dirty = false; Dirty(); if (keep) SetPositionAndRotation(wp, wr); } public int childCount => Kids.Count; public Transform GetChild(int i) => Kids[i]; public bool IsChildOf(Transform t) { for (var a = this; a is not null; a = a.Par) if (ReferenceEquals(a, t)) return true; return false; } public IEnumerator GetEnumerator() => Kids.ToArray().GetEnumerator();
    }
    public struct BoneWeight { public int boneIndex0, boneIndex1, boneIndex2, boneIndex3; public float weight0, weight1, weight2, weight3; }
    public sealed class Mesh : Object
    {
        public Vector3[] vertices = new Vector3[0], normals = new Vector3[0]; public Color32[] colors32 = new Color32[0]; public Vector2[] uv = new Vector2[0]; int[] _t = new int[0]; public int[] triangles { get => _t; set { _t = value; Ver++; } } public BoneWeight[] boneWeights; public Matrix4x4[] bindposes; public Rendering.IndexFormat indexFormat; public Bounds bounds; public int Ver;
        public void Clear() { Ver++; } public void MarkDynamic() { } public void RecalculateBounds() { } public void SetVertices(List<Vector3> v) { vertices = v.ToArray(); Ver++; } public void SetNormals(List<Vector3> v) => normals = v.ToArray(); public void SetColors(List<Color32> v) => colors32 = v.ToArray(); public void SetUVs(int ch, List<Vector2> v) => uv = v.ToArray(); public void SetTriangles(List<int> t, int sub) => triangles = t.ToArray();
    }
    public class Props { public readonly Dictionary<string, Color> C = new Dictionary<string, Color>(); public readonly Dictionary<string, float> F = new Dictionary<string, float>(); public void SetColor(string n, Color c) => C[n] = c; public void SetFloat(string n, float f) => F[n] = f; }
    public sealed class MaterialPropertyBlock : Props { }
    public sealed class Shader : Object { public static readonly Props G = new Props(); public static Vector4 Fog; public static Shader Find(string n) => System.IO.File.Exists(Preview.Host.Assets + "/Shaders/" + n.Replace("Mama/", "Mama") + ".shader") ? new Shader { name = n } : throw new Exception("нет шейдера " + n); public static void SetGlobalColor(string n, Color c) => G.SetColor(n, c); public static void SetGlobalFloat(string n, float f) => G.SetFloat(n, f); public static void SetGlobalVector(string n, Vector4 v) => Fog = v; }
    public sealed class Material : Object { public readonly Shader shader; public readonly Props P = new Props(); public int renderQueue; public Material(Shader s) { shader = s; renderQueue = s.name == "Mama/Clay" ? 2000 : s.name == "Mama/Flat" ? 3000 : 3020; } public void SetColor(string n, Color c) => P.SetColor(n, c); public void SetFloat(string n, float f) => P.SetFloat(n, f); public void SetTexture(string n, Texture2D t) { } }
    public enum TextureFormat { Alpha8 } public enum FilterMode { Bilinear } public enum TextureWrapMode { Clamp }
    public sealed class Texture2D : Object { public static Texture2D Last; public readonly int width, height; public byte[] Data; public FilterMode filterMode; public TextureWrapMode wrapMode; public Texture2D(int w, int h, TextureFormat f, bool mip, bool linear) { width = w; height = h; Last = this; } public void LoadRawTextureData(byte[] b) => Data = b; public void Apply(bool a, bool b) { } }
    public sealed class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component { public Material sharedMaterial; public bool enabled = true, receiveShadows; public Rendering.ShadowCastingMode shadowCastingMode = Rendering.ShadowCastingMode.On; public int sortingOrder; public MaterialPropertyBlock Mpb; public void SetPropertyBlock(MaterialPropertyBlock m) { Mpb = new MaterialPropertyBlock(); foreach (var k in m.C) Mpb.C[k.Key] = k.Value; foreach (var k in m.F) Mpb.F[k.Key] = k.Value; } }
    public sealed class MeshRenderer : Renderer { } public enum SkinQuality { Bone2, Bone4 }
    public sealed class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; public Transform[] bones; public Transform rootBone; public Bounds localBounds; public SkinQuality quality; }
    public enum CameraClearFlags { SolidColor, Depth }
    public sealed class Camera : Behaviour
    {
        public bool orthographic, allowHDR, allowMSAA; public float orthographicSize = 5, fieldOfView = 60, nearClipPlane = 0.3f, farClipPlane = 1000, depth; public int cullingMask = -1; public CameraClearFlags clearFlags; public Color backgroundColor;
        public Vector3 View(Vector3 w) { var t = transform; return Quaternion.Inverse(t.rotation) * (w - t.position); } public Vector3 WorldToScreenPoint(Vector3 w) { var v = View(w); float a = Screen.width / (float)Screen.height; if (orthographic) return new Vector3((v.x / (orthographicSize * a) * 0.5f + 0.5f) * Screen.width, (v.y / orthographicSize * 0.5f + 0.5f) * Screen.height, v.z); float h = v.z * MathF.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad); return new Vector3((v.x / (h * a) * 0.5f + 0.5f) * Screen.width, (v.y / h * 0.5f + 0.5f) * Screen.height, v.z); }
    }
    public enum LightType { Directional } public enum LightShadows { Soft } public sealed class Light : Behaviour { public LightType type; public Color color; public float intensity, shadowStrength, shadowBias, shadowNormalBias; public LightShadows shadows; public static Light Sun; public Light() { Sun = this; } }
    public enum ShadowQuality { All } public enum ShadowResolution { Medium, High } public enum ShadowProjection { CloseFit, StableFit } public static class QualitySettings { public static ShadowQuality shadows; public static float shadowDistance; public static int shadowCascades, antiAliasing, vSyncCount; public static ShadowResolution shadowResolution; public static ShadowProjection shadowProjection; }
    public static class Time { public static float unscaledDeltaTime = 1 / 60f; } public enum ScreenOrientation { Portrait } public static class SleepTimeout { public const int NeverSleep = -1; } public static class Screen { public static int width = 540, height = 1200, sleepTimeout; public static ScreenOrientation orientation; public static Rect safeArea => new Rect(0, 0, width, height); }
    public static class Application { public static int targetFrameRate; public static string persistentDataPath = "", unityVersion = "предпросмотр"; public static void Quit(int c) { } } public static class Debug { public static void Log(object o) => Console.WriteLine(o); public static void LogWarning(object o) => Console.WriteLine(o); }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled } public struct Touch { public TouchPhase phase; public Vector2 position; } public static class Input { public static int touchCount => 0; public static Touch GetTouch(int i) => default; public static bool GetMouseButton(int i) => false; public static Vector3 mousePosition => default; }
    public sealed class TextAsset : Object { public byte[] bytes; } public sealed class AudioClip : Object { } public sealed class AudioListener : Behaviour { } public sealed class AudioSource : Behaviour { public bool playOnAwake, loop, mute, isPlaying; public float volume, pitch, time; public AudioClip clip; public void Play() { if (clip != null) Preview.Host.Sounds.Add((Preview.Host.Now, clip.name, volume, pitch, loop)); } public void Stop() { } }
    public static class Resources { public static T Load<T>(string p) where T : Object { string f = Preview.Host.Assets + "/" + p; if (typeof(T) == typeof(TextAsset)) return (T)(Object)new TextAsset { bytes = System.IO.File.ReadAllBytes(f + ".bytes") }; if (!System.IO.File.Exists(f + ".ogg")) throw new Exception("нет звука " + p); return (T)(Object)new AudioClip { name = p }; } }
    public static class JsonUtility { static readonly System.Text.Json.JsonSerializerOptions O = new System.Text.Json.JsonSerializerOptions { IncludeFields = true }; public static string ToJson(object o) => System.Text.Json.JsonSerializer.Serialize(o, O); public static T FromJson<T>(string s) => System.Text.Json.JsonSerializer.Deserialize<T>(s, O); }
    public enum RuntimeInitializeLoadType { AfterSceneLoad } [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
}
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly } public enum IndexFormat { UInt16, UInt32 } }
