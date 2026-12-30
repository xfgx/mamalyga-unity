using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mamalyga.Game;
using UnityEngine;

namespace Preview
{
    /// <summary>Крутит игру без Unity с автоигроком и пишет кадры (сетки + вызовы отрисовки) для render.mjs.
    /// dotnet run -- -autotest -out папка [-levels N] [-w 540 -h 1200] [-video fps] [-from сек -to сек] [-startlevel N] [-frames макс]</summary>
    static class Host
    {
        public static string Assets; public static float Now; /// <summary>Что и когда звучало — для sound.py.</summary>
        public static readonly List<(float t, string clip, float vol, float pitch, bool loop)> Sounds = new List<(float, string, float, float, bool)>(); static string _shot; static readonly Dictionary<long, int> Sent = new Dictionary<long, int>(); static readonly List<string> Index = new List<string>(); static FileStream _fs;
        static string Arg(string[] a, string k, string d) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        static int Main(string[] a)
        {
            string root = AppContext.BaseDirectory; while (root != null && !Directory.Exists(Path.Combine(root, "MamalygaUnity"))) root = Path.GetDirectoryName(root); Assets = Path.Combine(root, "MamalygaUnity/Assets/Resources");
            string o = Arg(a, "-out", "preview-out"); Directory.CreateDirectory(o); Application.persistentDataPath = o; Screen.width = int.Parse(Arg(a, "-w", "540")); Screen.height = int.Parse(Arg(a, "-h", "1200")); int fps = int.Parse(Arg(a, "-video", "0")), max = int.Parse(Arg(a, "-frames", "40000")), sl = int.Parse(Arg(a, "-startlevel", "1")); float from = float.Parse(Arg(a, "-from", "0")), to = float.Parse(Arg(a, "-to", "9999")); string only = Arg(a, "-only", "");
            AutoPlay.Bad = Array.IndexOf(a, "-bad") >= 0; string pause = Arg(a, "-pauseat", ""); AutoPlay.Linger = float.Parse(Arg(a, "-linger", "3.4")); _fs = File.Create(Path.Combine(o, "frames.bin")); AutoPlay.Shot = n => { if (only == "" || n.Contains(only)) _shot = n; }; var app = new GameObject("App").AddComponent<App>(); if (sl != 1) { app.Save.level = sl; app.Save.powerLvl = (int)((sl - 1) * 0.55f); app.NewRound(); }
            if (Array.IndexOf(a, "-icon") >= 0) // иконка приложения: герой закрывается ладонями
            {
                app.Step(1 / 60f); Ui.Root.gameObject.SetActive(false); var h = app.Round.Hero; h.MutGoal[1] = 1.75f; h.tr.rotation = Quaternion.Euler(0, 180, 0); for (int q = 0; q < 90; q++) { h.Play(Clip.HandsFace, 0.1f); h.Time = 0.06f; Moves.Shame(h, 0.06f); h.Tick(1 / 60f); } foreach (var g in GameObject.All) if (g.name == "label") g.SetActive(false); foreach (var g in app.Round.Gates) g.tr.gameObject.SetActive(false);
                var c = app.Cam.C.transform; c.position = h.tr.position + new Vector3(0.1f, 1.55f, -2.55f); c.rotation = Quaternion.LookRotation(h.tr.position + new Vector3(0, 1.10f, 0) - c.position); app.Cam.C.fieldOfView = 28; Frame("icon", out _); app.Bot.Done = true;
            }
            var sw = System.Diagnostics.Stopwatch.StartNew(); int f = 0, vf = 0; int drawsMax = 0; long tris = 0; float acc = 0; for (; f < max && !app.Bot.Done; f++)
            {
                Now = f / 60f; app.Step(1 / 60f); float t = f / 60f; if (pause != "" && f == (int)(float.Parse(pause) * 60)) // остановить прогон и снять окно: -pauseat 9 -open pause|settings|ad
                {
                    string open = Arg(a, "-open", "pause"); if (open == "ad") app.Round.Adhd.Ad(); else if (open == "settings") typeof(App).GetMethod("Settings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(app, null); else app.Pause(); var bot = app.Bot; app.Bot = null; for (int q = 0; q < 40; q++) app.Step(1 / 60f); app.Bot = bot; Frame(open, out _); break;
                } string name = _shot; _shot = null; bool vid = false; if (fps > 0 && t >= from && t <= to) { acc += fps / 60f; if (acc >= 1) { acc -= 1; vid = true; } } if (t > to) break;
                if (name != null || vid) { int d = Frame(vid ? $"v{vf++:D5}" : name, out long tr); if (vid && name != null) { } if (d > drawsMax) { drawsMax = d; tris = tr; } } if (f % 30 == 0) GameObject.Sweep();
            }
            File.WriteAllBytes(Path.Combine(o, "atlas.bin"), Texture2D.Last.Data); File.WriteAllText(Path.Combine(o, "index.json"), "{\"w\":" + Screen.width + ",\"h\":" + Screen.height + ",\"aw\":" + Texture2D.Last.width + ",\"ah\":" + Texture2D.Last.height + ",\"frames\":[" + string.Join(",", Index) + "]}"); _fs.Dispose(); File.WriteAllLines(Path.Combine(o, "sounds.tsv"), Sounds.Select(s => FormattableString.Invariant($"{s.t:F3}\t{Path.GetFileName(s.clip)}\t{s.vol:F2}\t{s.pitch:F3}\t{(s.loop ? 1 : 0)}")));
            Console.WriteLine($"Кадров игры {f} ({f / 60f:F0} с), {sw.ElapsedMilliseconds} мс; снято {Index.Count}; максимум вызовов отрисовки {drawsMax}, треугольников {tris / 1000} тыс."); return app.Bot.Ok || max < 40000 ? 0 : 1;
        }

        static unsafe void W<T>(BinaryWriter w, T[] v) where T : unmanaged { fixed (T* p = v) w.Write(new ReadOnlySpan<byte>(p, v.Length * sizeof(T))); }
        static void C(BinaryWriter w, Color c) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); } static void V(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        static int Frame(string name, out long tris)
        {
            GameObject.Sweep(); var ms = new MemoryStream(); var w = new BinaryWriter(ms); tris = 0; var app = App.I; var cam = app.Cam.C; var ui = Ui.Cam; var draws = new List<(Renderer r, Mesh m, long id, Vector3[] v, Vector3[] n)>();
            foreach (var g in GameObject.All)
            {
                var r = g.GetComponent<Renderer>(); if (r is null || !r.enabled || !g.activeInHierarchy) continue; if (r is SkinnedMeshRenderer s) { Skin(s, out var v, out var n); draws.Add((r, s.sharedMesh, s.Id, v, n)); } else { var m = g.GetComponent<MeshFilter>()?.sharedMesh; if (m is null || m.triangles.Length == 0) continue; draws.Add((r, m, m.Id, m.vertices, m.normals)); }
            }
            draws.RemoveAll(d => d.r.gameObject.layer != Ui.Layer && Culled(cam, d.r, d.v)); foreach (var (a, b) in new[] { (0, 0) }) { }
            draws = draws.OrderBy(d => d.r.gameObject.layer == Ui.Layer ? 1 : 0).ThenBy(d => d.r.sharedMaterial.renderQueue < 2500 ? 0 : 1).ThenBy(d => d.r.sortingOrder).ThenBy(d => d.r.sharedMaterial.renderQueue).ThenByDescending(d => Vector3.Dot(d.r.transform.position - cam.transform.position, cam.transform.forward)).ToList();
            var up = new List<(Renderer r, Mesh m, long id, Vector3[] v, Vector3[] n)>(); foreach (var d in draws) { bool sk = d.r is SkinnedMeshRenderer; if (sk || !Sent.TryGetValue(d.id, out int ver) || ver != d.m.Ver) { if (up.Any(u => u.id == d.id)) continue; up.Add(d); if (!sk) Sent[d.id] = d.m.Ver; } }
            w.Write(up.Count); foreach (var d in up) { int n = d.v.Length; w.Write((int)d.id); w.Write(n); w.Write(d.m.triangles.Length); W(w, d.v); W(w, d.n); var c = d.m.colors32; if (c.Length != n) { c = new Color32[n]; Array.Fill(c, new Color32(255, 255, 255, 255)); } W(w, c); var uv = d.m.uv; if (uv.Length != n) uv = new Vector2[n]; W(w, uv); W(w, d.m.triangles); }
            foreach (var k in new[] { "_PalDark", "_PalMid", "_PalLight", "_PalFog" }) C(w, Shader.G.C[k]); C(w, cam.backgroundColor); var f = Shader.Fog; w.Write(f.x); w.Write(f.y); w.Write(f.z); w.Write(Shader.G.F.TryGetValue("_Beat", out float beat) ? beat : 0); V(w, -Light.Sun.transform.forward);
            foreach (var c in new[] { cam, ui }) { var t = c.transform; V(w, t.position); V(w, t.right); V(w, t.up); V(w, t.forward); w.Write(c.orthographic ? 1f : 0f); w.Write(c.orthographic ? c.orthographicSize : c.fieldOfView); w.Write(c.nearClipPlane); w.Write(c.farClipPlane); }
            w.Write(draws.Count); foreach (var d in draws)
            {
                tris += d.m.triangles.Length / 3; var m = d.r.sharedMaterial; float F(string k, float def) => d.r.Mpb != null && d.r.Mpb.F.TryGetValue(k, out float x) ? x : m.P.F.TryGetValue(k, out x) ? x : def; Color K(string k) => d.r.Mpb != null && d.r.Mpb.C.TryGetValue(k, out var x) ? x : m.P.C.TryGetValue(k, out x) ? x : Color.white;
                w.Write((int)d.id); w.Write(m.shader.name == "Mama/Clay" ? 0 : m.shader.name == "Mama/Flat" ? 1 : 2); w.Write(d.r.gameObject.layer == Ui.Layer ? 1 : 0); w.Write(m.shader.name != "Mama/Clay" ? 0 : (int)d.r.shadowCastingMode); w.Write(F("_ZTest", 4) == 8 ? 0 : 1);
                var mt = d.r is SkinnedMeshRenderer ? Matrix4x4.identity : d.r.transform.W; V(w, mt.X); V(w, mt.Y); V(w, mt.Z); V(w, mt.T); C(w, K("_Color")); C(w, K("_OutlineColor")); w.Write(F("_Gloss", 0.12f)); w.Write(F("_Flash", 0)); w.Write(F("_Soft", 0)); w.Write(F("_Outline", 0.25f));
            }
            long off = _fs.Position; ms.Position = 0; ms.CopyTo(_fs); Index.Add($"[\"{name}\",{off},{ms.Length}]"); return draws.Count(d => d.r.gameObject.layer != Ui.Layer) + draws.Count(d => d.r.gameObject.layer == Ui.Layer);
        }
        static bool Culled(Camera c, Renderer r, Vector3[] v)
        {
            Vector3 lo = v[0], hi = v[0]; foreach (var p in v) { lo = new Vector3(Mathf.Min(lo.x, p.x), Mathf.Min(lo.y, p.y), Mathf.Min(lo.z, p.z)); hi = new Vector3(Mathf.Max(hi.x, p.x), Mathf.Max(hi.y, p.y), Mathf.Max(hi.z, p.z)); } var m = r is SkinnedMeshRenderer ? Matrix4x4.identity : r.transform.W; int l = 0, ri = 0, b = 0, t = 0, n = 0, far = 0; float th = MathF.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad), tw = th * Screen.width / Screen.height;
            for (int i = 0; i < 8; i++) { var p = c.View(m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? lo.x : hi.x, (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z))); if (p.z < c.nearClipPlane) n++; if (p.z > c.farClipPlane) far++; if (p.x < -p.z * tw) l++; if (p.x > p.z * tw) ri++; if (p.y < -p.z * th) b++; if (p.y > p.z * th) t++; } return l == 8 || ri == 8 || b == 8 || t == 8 || n == 8 || far == 8;
        }
        static void Skin(SkinnedMeshRenderer s, out Vector3[] v, out Vector3[] n)
        {
            var m = s.sharedMesh; var b = new Matrix4x4[s.bones.Length]; for (int i = 0; i < b.Length; i++) b[i] = s.bones[i].W * m.bindposes[i]; int c = m.vertices.Length; v = new Vector3[c]; n = new Vector3[c];
            for (int i = 0; i < c; i++) { var w = m.boneWeights[i]; Vector3 p = m.vertices[i], q = m.normals[i]; var o = b[w.boneIndex0].MultiplyPoint3x4(p) * w.weight0; var r = b[w.boneIndex0].Dir(q) * w.weight0; if (w.weight1 > 0) { o += b[w.boneIndex1].MultiplyPoint3x4(p) * w.weight1; r += b[w.boneIndex1].Dir(q) * w.weight1; } if (w.weight2 > 0) { o += b[w.boneIndex2].MultiplyPoint3x4(p) * w.weight2; r += b[w.boneIndex2].Dir(q) * w.weight2; } if (w.weight3 > 0) { o += b[w.boneIndex3].MultiplyPoint3x4(p) * w.weight3; r += b[w.boneIndex3].Dir(q) * w.weight3; } v[i] = o; n[i] = r.normalized; }
        }
    }
}
