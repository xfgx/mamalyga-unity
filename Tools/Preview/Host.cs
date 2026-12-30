using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mamalyga.Game;
using UnityEngine;

namespace Preview
{
    /// <summary>Крутит игру без Unity с автоигроком и пишет кадры (сетки + вызовы отрисовки) для render.mjs.
    /// dotnet run -- -autotest -out папка [-levels N] [-w 540 -h 1200] [-video fps] [-from сек -to сек] [-startlevel N] [-wear скин] [-frames макс]
    /// Листы скинов: dotnet run -- -skins -out папка -w 2100 -h 1050 [-skin N]</summary>
    static class Host
    {
        static readonly string[] Shaders = { "Mama/Clay", "Mama/Flat", "Mama/Text", "", "Mama/Ui", "Mama/Pic", "Mama/Sky" }; static readonly HashSet<long> Pics = new HashSet<long>(); static string _out;
        public static string Assets; public static float Now; /// <summary>Что и когда звучало — для sound.py.</summary>
        public static readonly List<(float t, string clip, float vol, float pitch, bool loop)> Sounds = new List<(float, string, float, float, bool)>(); static string _shot; static readonly Dictionary<long, int> Sent = new Dictionary<long, int>(); static readonly List<string> Index = new List<string>(); static FileStream _fs;
        static string Arg(string[] a, string k, string d) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        static int Main(string[] a)
        {
            string root = AppContext.BaseDirectory; while (root != null && !Directory.Exists(Path.Combine(root, "MamalygaUnity"))) root = Path.GetDirectoryName(root); Assets = Path.Combine(root, "MamalygaUnity/Assets/Resources");
            string o = Arg(a, "-out", "preview-out"); Directory.CreateDirectory(o); _out = o; Application.persistentDataPath = o; Screen.width = int.Parse(Arg(a, "-w", "540")); Screen.height = int.Parse(Arg(a, "-h", "1200")); var inv = System.Globalization.CultureInfo.InvariantCulture; float fps = float.Parse(Arg(a, "-video", "0"), inv); int max = int.Parse(Arg(a, "-frames", "40000")), sl = int.Parse(Arg(a, "-startlevel", "1")); float from = float.Parse(Arg(a, "-from", "0"), inv), to = float.Parse(Arg(a, "-to", "9999"), inv); string only = Arg(a, "-only", "");
            AutoPlay.Bad = Array.IndexOf(a, "-bad") >= 0; string pause = Arg(a, "-pauseat", ""); AutoPlay.Linger = float.Parse(Arg(a, "-linger", "3.4")); _fs = File.Create(Path.Combine(o, "frames.bin")); AutoPlay.Shot = n => { if (only == "" || n.Contains(only)) _shot = n; }; var app = new GameObject("App").AddComponent<App>(); int wear = int.Parse(Arg(a, "-wear", "0")); if (wear > 0) { app.Save.skin = wear; if (sl == 1) app.NewRound(); } if (sl != 1) { app.Save.level = sl; app.Save.powerLvl = (int)((sl - 1) * 0.55f); app.NewRound(); }
            if (Array.IndexOf(a, "-skins") >= 0) // листы для художника: skins — все скины спереди и сзади, hero — герой в позе А с пяти сторон (-skin N)
            {
                app.Step(1 / 60f); foreach (var g in GameObject.All.ToArray()) if (g.GetComponent<Renderer>() is Renderer q && !(q is null)) q.enabled = false; Kit.Bend(0, 0, 0); Shader.SetGlobalVector("_FogP", new Vector4(900, 1, 0, 0)); var root2 = new GameObject("sheet").transform; var all = Mamalyga.Core.SkinCatalog.All; var ct = app.Cam.C.transform;
                Body Put(int skin, float x, float y, float yaw, bool pose) { var b = new Body(root2, Color.white, 0, false); b.Dress(all[skin]); if (Array.IndexOf(a, "-crown") >= 0) Hats.Make(b, Mamalyga.Core.Hat.Crown); else Hats.Own(b, all[skin].Hat, all[skin].Id); b.Play(Clip.Stand, 0); for (int q = 0; q < 60; q++) b.Tick(1 / 60f); if (pose) for (int i = 0; i < B.Count; i++) b.Bones[i].localRotation = Quaternion.identity; b.tr.position = new Vector3(x, y, 0); b.tr.rotation = Quaternion.Euler(0, yaw, 0); return b; }
                void Snap(string n, float w, float hgt) { ct.position = new Vector3(0, 0, -60); ct.rotation = Quaternion.identity; app.Cam.C.farClipPlane = 200; app.Cam.C.backgroundColor = Palette.Hex(0xC9D2DE); app.Cam.C.fieldOfView = 2 * Mathf.Atan(Mathf.Max(hgt, w * Screen.height / Screen.width) / 2 / 60) * Mathf.Rad2Deg; Frame(n, out _); foreach (var g in GameObject.All.ToArray()) if (g.GetComponent<Renderer>() is Renderer q && !(q is null)) q.enabled = false; }
                int cols = 7; for (int i = 0; i < all.Length; i++) { float x = (i % cols - (cols - 1) / 2f) * 2.1f, y = 1.55f - i / cols * 2.55f; Put(i, x - 0.48f, y, 200, false); Put(i, x + 0.48f, y, 20, false); new Label(root2, (i + 1) + ". " + all[i].Name.Ru, new Vector3(x, y - 0.17f, 0), 0.2f, Color.white, Palette.Hex(0x22315F), 0.3f, false, 1, -2f); } Snap("skins", 15.2f, 7.8f);
                int sk = int.Parse(Arg(a, "-skin", "0")); for (int i = 0; i < 5; i++) Put(sk, (i - 2) * 1.5f, -0.85f, new[] { 180, 225, 270, 315, 0 }[i], true); Snap("hero", 7.7f, 2.2f); Parts(Path.Combine(o, "parts.json"), i => Put(i, 0, 0, 0, true)); ClipDump(Path.Combine(o, "clips.json"), Put(0, 0, 0, 0, true)); app.Bot.Done = true;
            }
            if (Array.IndexOf(a, "-gait") >= 0) // скользят ли стопы: таблица по скоростям и лента фаз сбоку. -gait Run|Walk, -skin N
            {
                app.Step(1 / 60f); foreach (var g in GameObject.All.ToArray()) if (g.GetComponent<Renderer>() is Renderer q && !(q is null)) q.enabled = false; Kit.Bend(0, 0, 0); Shader.SetGlobalVector("_FogP", new Vector4(900, 1, 0, 0)); var root3 = new GameObject("gait").transform; var sk = Mamalyga.Core.SkinCatalog.All[int.Parse(Arg(a, "-skin", "0"))]; var clip = Enum.Parse<Clip>(Arg(a, "-gait", "Run"));
                Body Make() { var b = new Body(root3, Color.white, 0, false); b.Dress(sk); Hats.Own(b, sk.Hat, sk.Id); b.Play(clip, 0); return b; }
                foreach (float v in clip == Clip.Run ? new[] { 3f, 4.5f, 6.3f, 8, 10.5f, 13, 14.2f } : new[] { 0.8f, 1.5f, 2.6f, 4 })
                {
                    var b = Make(); float z = 0, dt = 1 / 240f, t0 = 0, cyc = 0; var y = new List<float>(); var sp = new List<float>(); var last = new Vector3[2]; float low = 9; float turn = 0; Quaternion lr = default; for (int q = 0; q < 960; q++) { z += v * dt; b.tr.position = new Vector3(0, 0, z); b.Speed = clip == Clip.Run ? Mathf.Clamp(v / 10.5f, 0.6f, 1.35f) : v / 2.6f; float was = b.Time; b.Tick(dt); for (int s = 0; s < 2; s++) { var ft = b.Bones[B.Foot + s * B.Side].position; if (q > 480) { y.Add(ft.y); sp.Add((ft.z - last[s].z) / dt); low = Mathf.Min(low, ft.y); } last[s] = ft; } if (q > 480) turn = Mathf.Max(turn, Quaternion.Angle(lr, b.Bones[B.Shin].localRotation) / dt / 60); lr = b.Bones[B.Shin].localRotation; t0 = (b.Time - was) / dt; }
                    var st = new List<float>(); for (int q = 0; q < y.Count; q++) if (y[q] < low + 0.035f) st.Add(sp[q]); st.Sort(); cyc = (clip == Clip.Run ? 0.515f : 0.766f) / t0; Console.WriteLine($"{clip} {v,5:0.0} м/с: темп ×{t0:0.00}, {2 / cyc:0.0} шага/с, стопа в опоре едет {st[st.Count / 2]:0.0} м/с ({100 * st[st.Count / 2] / v:0}% скорости), опора {100f * st.Count / y.Count:0}%, низ {low:0.000}, колено до {turn:0}° за кадр"); b.go.SetActive(false);
                }
                float vv = float.Parse(Arg(a, "-v", "10.5"), System.Globalization.CultureInfo.InvariantCulture); for (int i = 0; i < 12; i++) { var b = Make(); float z = 0; for (int q = 0; q < 400 || b.Steps - MathF.Floor(b.Steps / 2) * 2 < i / 6f - 0.02f || b.Steps - MathF.Floor(b.Steps / 2) * 2 > i / 6f + 0.02f; q++) { z += vv / 960; b.tr.position = new Vector3(0, 0, z); b.Speed = 1; b.Tick(1 / 960f); if (q > 9000) break; } b.tr.rotation = Quaternion.Euler(0, 90, 0); b.tr.position = new Vector3((i % 6 - 2.5f) * 1.55f, i < 6 ? 0.2f : -2.1f, 0); var line = new MeshB(); line.Box(new Vector3(0, -0.012f, 0), new Vector3(1.4f, 0.02f, 0.6f), 0, Color.white); Kit.Obj("floor", root3, line.ToMesh("floor"), Kit.Clay, b.tr.position); }
                var ct3 = app.Cam.C.transform; ct3.position = new Vector3(0, 0, -40); ct3.rotation = Quaternion.identity; app.Cam.C.farClipPlane = 200; app.Cam.C.backgroundColor = Palette.Hex(0xC9D2DE); app.Cam.C.fieldOfView = 2 * Mathf.Atan(Mathf.Max(4.6f, 9.6f * Screen.height / Screen.width) / 2 / 40) * Mathf.Rad2Deg; Frame("gait", out _); app.Bot.Done = true;
            }
            if (Array.IndexOf(a, "-world") >= 0) { WorldDump.Run(o, app); return 0; } // все предметы мира для художника
            if (Array.IndexOf(a, "-icon") >= 0) // иконка приложения: герой закрывается ладонями
            {
                app.Step(1 / 60f); Ui.Root.gameObject.SetActive(false); var h = app.Round.Hero; h.MutGoal[1] = 1.75f; h.tr.rotation = Quaternion.Euler(0, 180, 0); for (int q = 0; q < 90; q++) { h.Play(Clip.HandsFace, 0.1f); h.Time = 0.06f; Moves.Shame(h, 0.06f); h.Tick(1 / 60f); } foreach (var g in GameObject.All) if (g.name == "label") g.SetActive(false); foreach (var g in app.Round.Gates) g.tr.gameObject.SetActive(false);
                var c = app.Cam.C.transform; c.position = h.tr.position + new Vector3(0.1f, 1.55f, -2.55f); c.rotation = Quaternion.LookRotation(h.tr.position + new Vector3(0, 1.10f, 0) - c.position); app.Cam.C.fieldOfView = 28; Frame("icon", out _); app.Bot.Done = true;
            }
            string headName = "b" + B.Head, lastShot = ""; bool inHead = false; int heads = 0; var sw = System.Diagnostics.Stopwatch.StartNew(); int f = 0, vf = 0; int drawsMax = 0; long tris = 0; float acc = 0; for (; f < max && !app.Bot.Done; f++)
            {
                Now = f / 60f; app.Step(1 / 60f); float t = f / 60f; if (f % 2 == 0) // камера не должна оказаться внутри чьей-то головы или вплотную к ней
                {
                    var eye = app.Cam.C.transform.position; bool now = false; foreach (var g in GameObject.All) if (g.name == headName && (now = g.activeInHierarchy && (g.transform.InverseTransformPoint(eye) - new Vector3(0, 0.28f, 0)).magnitude < 0.44f)) break;
                    if (now && !inHead) { heads++; Console.WriteLine($"[камера] в голове: {t:F1} с, кадр после {lastShot}"); } inHead = now;
                }
                if (pause != "" && f == (int)(float.Parse(pause) * 60)) // остановить прогон и снять окно: -pauseat 9 -open pause|settings|ad
                {
                    string open = Arg(a, "-open", "pause"); if (open == "ad") app.Round.Adhd.Ad(); else if (open == "settings") app.Settings(); else app.Pause(); var bot = app.Bot; app.Bot = null; for (int q = 0; q < 40; q++) app.Step(1 / 60f); app.Bot = bot; Frame(open, out _); break;
                } string name = _shot; _shot = null; if (name != null) lastShot = name; bool vid = false; if (fps > 0 && t >= from && t <= to) { acc += fps / 60f; if (acc >= 1) { acc -= 1; vid = true; } } if (t > to) break;
                if (name != null || vid) { int d = Frame(vid ? $"v{vf++:D5}" : name, out long tr); if (Tally != null) { Console.WriteLine($"[счёт] {name}: {tr / 1000} тыс. — " + string.Join(", ", Tally.OrderByDescending(x => x.Value).Take(9).Select(x => $"{x.Key} {x.Value / 1000}"))); Tally.Clear(); } if (d > drawsMax) drawsMax = d; if (tr > tris) tris = tr; } if (f % 30 == 0) GameObject.Sweep();
            }
            File.WriteAllBytes(Path.Combine(o, "atlas.bin"), Texture2D.Last.Data); File.WriteAllText(Path.Combine(o, "index.json"), "{\"w\":" + Screen.width + ",\"h\":" + Screen.height + ",\"aw\":" + Texture2D.Last.width + ",\"ah\":" + Texture2D.Last.height + ",\"tex\":\"" + Path.Combine(Assets, "Data/tex.bytes").Replace("\\", "/") + "\",\"frames\":[" + string.Join(",", Index) + "]}"); _fs.Dispose(); File.WriteAllLines(Path.Combine(o, "sounds.tsv"), Sounds.Select(s => FormattableString.Invariant($"{s.t:F3}\t{Path.GetFileName(s.clip)}\t{s.vol:F2}\t{s.pitch:F3}\t{(s.loop ? 1 : 0)}")));
            Console.WriteLine($"Кадров игры {f} ({f / 60f:F0} с), {sw.ElapsedMilliseconds} мс; снято {Index.Count}; максимум вызовов отрисовки {drawsMax}, треугольников {tris / 1000} тыс.; камера в голове: {heads}"); return app.Bot.Ok || max < 40000 ? 0 : 1;
        }

        /// <summary>Лицо, обувь, шапки всех скинов (в позе покоя, координаты игры) и позы из клипов — для Tools/assets/make_blend.py.</summary>
        static void Parts(string file, Func<int, Body> put)
        {
            var sb = new System.Text.StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture; string N(float v) => v.ToString("0.#####", ci); string L(IEnumerable<string> q) => "[" + string.Join(",", q) + "]"; string V3(Vector3 v) => N(v.x) + "," + N(v.y) + "," + N(v.z);
            var all = Mamalyga.Core.SkinCatalog.All; sb.Append("{\"parts\":["); bool first = true; Body b = null;
            for (int s = 0; s < all.Length; s++)
            {
                b = put(s); foreach (var g in GameObject.All.ToArray())
                {
                    if (!g.transform.IsChildOf(b.tr) || !g.activeInHierarchy || g.name == "label" || !(g.GetComponent<Renderer>() is MeshRenderer r) || r is null) continue; var m = g.GetComponent<MeshFilter>().sharedMesh; int bone = -1; for (var t = g.transform; t is not null && bone < 0; t = t.parent) bone = Array.FindIndex(b.Bones, x => ReferenceEquals(x, t));
                    if (bone < 0) continue; var tint = r.sharedMaterial.P.C.TryGetValue("_Color", out var tc) ? tc : Color.white; var w = g.transform.W; var c = m.colors32; var u = m.uv; if (!first) sb.Append(","); first = false;
                    sb.Append($"\n{{\"skin\":{s},\"name\":\"{g.name}\",\"bone\":{bone},\"v\":" + L(m.vertices.Select(v => V3(w.MultiplyPoint3x4(v)))) + ",\"n\":" + L(m.normals.Select(v => V3(g.transform.rotation * v))) + ",\"c\":" + L(c.Select((x, i) => { var k = u[i].x < -0.5f ? Color.white : tint; return N(x.r / 255f * k.r) + "," + N(x.g / 255f * k.g) + "," + N(x.b / 255f * k.b); })) + ",\"t\":" + L(m.triangles.Select(x => x.ToString())) + "}");
                }
            }
            sb.Append("],\n\"skins\":" + L(all.Select(d => $"{{\"ru\":\"{d.Name.Ru}\",\"en\":\"{d.Name.En}\",\"body\":{d.Body},\"shirt\":{d.Shirt},\"shorts\":{d.Shorts},\"shoes\":{d.Shoes}}}")) + ",\n\"poses\":["); first = true;
            void Pose(string n) { if (!first) sb.Append(","); first = false; sb.Append($"\n{{\"name\":\"{n}\",\"m\":" + L(b.Bones.Select(x => { var w = x.W; return L(new[] { V3(w.X), V3(w.Y), V3(w.Z), V3(w.T) }); })) + "}"); }
            foreach (var (c, times) in new[] { (Clip.Idle, new[] { 0.3f }), (Clip.Run, new[] { 0, 0.08f, 0.16f, 0.24f, 0.32f, 0.40f }), (Clip.Leap, new[] { 0.2f }), (Clip.Fly, new[] { 0.3f }), (Clip.Tuck, new[] { 0.3f }), (Clip.Cheer, new[] { 0.2f, 0.5f }), (Clip.DanceA, new[] { 0.2f, 0.6f }), (Clip.DanceB, new[] { 0.3f }), (Clip.Kazachok, new[] { 0.2f, 0.5f }), (Clip.Floss, new[] { 0.2f, 0.5f }), (Clip.Robot, new[] { 0.4f }), (Clip.Climb, new[] { 0.3f }), (Clip.Sit, new[] { 0.5f }), (Clip.HandsFace, new[] { 1f }), (Clip.Ride, new[] { 0.4f }), (Clip.Salute, new[] { 0.5f }) })
                foreach (float t in times) { b.Reset(); b.Play(c, 0, 1, true); for (int q = 0; q < 200; q++) b.Tick(1 / 60f); b.Time = t; b.Tick(0); Pose(c + "_" + N(t)); }
            foreach (var (n, i, v) in new[] { ("BigHead", 0, 1.65f), ("BigHands", 1, 2.5f), ("BigFeet", 2, 2.1f), ("Buff", 3, 1.55f), ("Belly", 4, 2.6f), ("LongNeck", 5, 0.55f) }) { b.Reset(); b.MutGoal[i] = v; b.Play(Clip.Run, 0, 1, true); for (int q = 0; q < 200; q++) b.Tick(1 / 60f); b.Time = 0.16f; b.Tick(0); Pose("MUT_" + n); }
            sb.Append("]}"); File.WriteAllText(file, sb.ToString());
        }
        /// <summary>Все движения игры целиком, 30 кадров в секунду: матрицы костей на каждый кадр — для Tools/assets/export_cast.py. Длина 2π/частоту клипа, чтобы циклы смыкались.</summary>
        static void ClipDump(string file, Body b)
        {
            const float PI2 = Mathf.PI * 2; var ci = System.Globalization.CultureInfo.InvariantCulture; string N(float v) => v.ToString("0.#####", ci); string V3(Vector3 v) => N(v.x) + "," + N(v.y) + "," + N(v.z); var sb = new System.Text.StringBuilder("["); bool first = true;
            var once = new Dictionary<Clip, float> { { Clip.Leap, 0.6f }, { Clip.Land, 0.7f }, { Clip.PullUp, 0.45f }, { Clip.Climb, 0.4f }, { Clip.Stumble, 1.2f }, { Clip.Lie, 2 }, { Clip.Drink, 0.5f }, { Clip.Jump, 0.3f }, { Clip.Kick, 0.36f }, { Clip.Tuck, 0.2f }, { Clip.Salute, 0.2f } };
            var loop = new Dictionary<Clip, float> { { Clip.Idle, PI2 / 2 }, { Clip.Run, PI2 / Clips.RunRate }, { Clip.Walk, PI2 / 8.2f }, { Clip.Sneak, PI2 / 8.2f }, { Clip.Fall, PI2 / 7.5f }, { Clip.HandsFace, 2 }, { Clip.DanceA, 1 }, { Clip.DanceB, 2 }, { Clip.Hang, PI2 / 3.1f }, { Clip.Stand, PI2 / 2 }, { Clip.Sit, PI2 / 3 }, { Clip.Fly, PI2 / 11 }, { Clip.Cheer, 1 }, { Clip.Thrown, PI2 / 12 }, { Clip.Push, PI2 / 7 }, { Clip.Sad, PI2 / 2 }, { Clip.Ride, PI2 / 9 }, { Clip.Balance, 2 * PI2 / (Clips.RunRate * 0.7f) }, { Clip.Kazachok, 1 }, { Clip.Floss, 2 }, { Clip.Robot, 2 }, { Clip.Twist, 1 }, { Clip.Bang, 1 }, { Clip.Wave, PI2 / 2 }, { Clip.SitMug, PI2 / 2 }, { Clip.Stir, PI2 / 5 }, { Clip.Fish, PI2 / 1.6f }, { Clip.Flat, PI2 / 12 } };
            foreach (Clip c in Enum.GetValues(typeof(Clip)))
            {
                if (c > Clip.Salute) break; // дальше — только из банка
                bool l = loop.TryGetValue(c, out float len); if (!l) len = once[c]; int n = Math.Max(2, (int)MathF.Round(len * 30)); b.Reset(); b.Play(c, 0, 1, true); for (int q = 0; q < 200; q++) b.Tick(1 / 60f);
                sb.Append((first ? "" : ",") + $"\n{{\"name\":\"{c}\",\"loop\":{(l ? "true" : "false")},\"sec\":{N(len)},\"m\":["); first = false;
                for (int i = 0; i <= n; i++) { b.Time = len * i / n; if (c == Clip.HandsFace) Moves.Shame(b, b.Time); b.Tick(0); sb.Append((i == 0 ? "[" : ",[") + string.Join(",", b.Bones.Select(x => { var w = x.W; return "[" + V3(w.X) + "," + V3(w.Y) + "," + V3(w.Z) + "," + V3(w.T) + "]"; })) + "]"); }
                sb.Append("]}");
            }
            File.WriteAllText(file, sb.Append("]").ToString());
        }
        static unsafe void W<T>(BinaryWriter w, T[] v) where T : unmanaged { fixed (T* p = v) w.Write(new ReadOnlySpan<byte>(p, v.Length * sizeof(T))); }
        static void C(BinaryWriter w, Color c) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); } static void V(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        static readonly Dictionary<string, int> Tally = Environment.GetEnvironmentVariable("TALLY") != null ? new Dictionary<string, int>() : null; static readonly Dictionary<long, (int ver, Vector3 lo, Vector3 hi)> Box = new Dictionary<long, (int, Vector3, Vector3)>();
        /// <summary>Попадает ли коробка сетки в пирамиду камеры — как отсекает Unity.</summary>
        static bool Seen(Mesh m, Vector3[] v, Matrix4x4 w, Camera c)
        {
            if (!Box.TryGetValue(m.Id, out var b) || b.ver != m.Ver) { if (v.Length == 0) return false; Vector3 lo = v[0], hi = v[0]; foreach (var p in v) { lo = new Vector3(MathF.Min(lo.x, p.x), MathF.Min(lo.y, p.y), MathF.Min(lo.z, p.z)); hi = new Vector3(MathF.Max(hi.x, p.x), MathF.Max(hi.y, p.y), MathF.Max(hi.z, p.z)); } Box[m.Id] = b = (m.Ver, lo, hi); }
            var t = c.transform; float ty = MathF.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad), tx = ty * Screen.width / Screen.height; int l = 0, r = 0, u = 0, d = 0, n = 0, f = 0; for (int i = 0; i < 8; i++) { var q = w.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.lo.x : b.hi.x, (i & 2) == 0 ? b.lo.y : b.hi.y, (i & 4) == 0 ? b.lo.z : b.hi.z)) - t.position; float x = Vector3.Dot(q, t.right), y = Vector3.Dot(q, t.up), z = Vector3.Dot(q, t.forward); if (x < -z * tx) l++; if (x > z * tx) r++; if (y < -z * ty) d++; if (y > z * ty) u++; if (z < c.nearClipPlane) n++; if (z > c.farClipPlane) f++; } return l < 8 && r < 8 && u < 8 && d < 8 && n < 8 && f < 8;
        }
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
            w.Write(up.Count); foreach (var d in up) { int n = d.v.Length; w.Write((int)d.id); w.Write(n); w.Write(d.m.triangles.Length); W(w, d.v); W(w, d.n); var c = d.m.colors32; if (c.Length != n) { c = new Color32[n]; Array.Fill(c, new Color32(255, 255, 255, 255)); } W(w, c); var uv = d.m.U; if (uv.Length != n) uv = new Vector4[n]; W(w, uv); var uv2 = d.m.uv2; if (uv2.Length != n) uv2 = new Vector2[n]; W(w, uv2); W(w, d.m.triangles); }
            foreach (var k in new[] { "_PalDark", "_PalMid", "_PalLight", "_PalFog" }) C(w, Shader.G.C[k]); C(w, cam.backgroundColor); foreach (var k in new[] { "_Mood", "_SkyP" }) { Shader.V.TryGetValue(k, out var q4); w.Write(q4.x); w.Write(q4.y); w.Write(q4.z); w.Write(q4.w); } var f = Shader.Fog; w.Write(f.x); w.Write(f.y); w.Write(f.z); w.Write(Shader.G.F.TryGetValue("_Beat", out float beat) ? beat : 0); V(w, -Light.Sun.transform.forward); V(w, new Vector3(Shader.Bend.x, Shader.Bend.y, Shader.BendO.z)); w.Write(Shader.See.x); w.Write(Shader.See.y); w.Write(Shader.See.z); w.Write(Shader.See.w);
            foreach (var c in new[] { cam, ui }) { var t = c.transform; V(w, t.position); V(w, t.right); V(w, t.up); V(w, t.forward); w.Write(c.orthographic ? 1f : 0f); w.Write(c.orthographic ? c.orthographicSize : c.fieldOfView); w.Write(c.nearClipPlane); w.Write(c.farClipPlane); }
            w.Write(draws.Count); foreach (var d in draws)
            {
                bool seen = Seen(d.m, d.v, d.r is SkinnedMeshRenderer ? Matrix4x4.identity : d.r.transform.W, cam); if (seen) tris += d.m.triangles.Length / 3; if (seen && Tally != null) { string nm = d.r.gameObject.name; Tally[nm] = Tally.GetValueOrDefault(nm) + d.m.triangles.Length / 3; } var m = d.r.sharedMaterial; float F(string k, float def) => d.r.Mpb != null && d.r.Mpb.F.TryGetValue(k, out float x) ? x : m.P.F.TryGetValue(k, out x) ? x : def; Color K(string k) => d.r.Mpb != null && d.r.Mpb.C.TryGetValue(k, out var x) ? x : m.P.C.TryGetValue(k, out x) ? x : Color.white;
                w.Write((int)d.id); w.Write(Array.IndexOf(Shaders, m.shader.name)); w.Write(d.r.gameObject.layer == Ui.Layer ? 1 : 0); w.Write(m.shader.name != "Mama/Clay" ? 0 : (int)d.r.shadowCastingMode); w.Write(F("_ZTest", 4) == 8 ? 0 : 1);
                var mt = d.r is SkinnedMeshRenderer ? Matrix4x4.identity : d.r.transform.W; V(w, mt.X); V(w, mt.Y); V(w, mt.Z); V(w, mt.T); C(w, K("_Color")); C(w, K("_OutlineColor")); w.Write(F("_Gloss", 0.12f)); w.Write(F("_Flash", 0)); w.Write(F("_Soft", 0)); w.Write(m.shader.name == "Mama/Clay" ? ((m.Keys.Contains("SEE_ON") ? 1f : 0f) + (m.Keys.Contains("SKIN_ON") ? 2f : 0f)) : F("_Outline", 0.25f)); var det = m.P.V.TryGetValue("_Det", out var dv) ? dv : default; w.Write(det.x); w.Write(det.y); w.Write(det.z); w.Write(det.w); Texture2D tx = d.r.Mpb != null && d.r.Mpb.T.Count > 0 ? d.r.Mpb.T.Values.First() : m.P.T.TryGetValue("_MainTex", out var t1) || m.P.T.TryGetValue("_Ov", out t1) ? t1 : null; if (tx?.File == null) w.Write(0); else { w.Write((int)tx.Id); if (Pics.Add(tx.Id)) File.WriteAllBytes(Path.Combine(_out, "tex" + tx.Id + ".img"), tx.File); }
            }
            string pick = Environment.GetEnvironmentVariable("PICK"); if (pick != null) { var q = pick.Split(','); if (q[0] == name) { var ray = new Vector3((float.Parse(q[1]) / Screen.width * 2 - 1) * MathF.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Screen.width / Screen.height, (1 - float.Parse(q[2]) / Screen.height * 2) * MathF.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), 1); var ct = cam.transform; var dir = ct.right * ray.x + ct.up * ray.y + ct.forward; var hits = new List<(float, string)>(); foreach (var d in draws) if (d.r.gameObject.layer != Ui.Layer) { var mt = d.r is SkinnedMeshRenderer ? Matrix4x4.identity : d.r.transform.W; var tr = d.m.triangles; for (int i = 0; i < tr.Length; i += 3) { Vector3 A = mt.MultiplyPoint3x4(d.v[tr[i]]), e1 = mt.MultiplyPoint3x4(d.v[tr[i + 1]]) - A, e2 = mt.MultiplyPoint3x4(d.v[tr[i + 2]]) - A, h = Vector3.Cross(dir, e2); float det = Vector3.Dot(e1, h); if (MathF.Abs(det) < 1e-9f) continue; var o = ct.position - A; float u = Vector3.Dot(o, h) / det; if (u < 0 || u > 1) continue; var g = Vector3.Cross(o, e1); float v = Vector3.Dot(dir, g) / det; if (v < 0 || u + v > 1) continue; float t = Vector3.Dot(e2, g) / det; if (t > 0) hits.Add((t, d.r.gameObject.name + " < " + d.r.transform.parent?.gameObject.name + " @" + (ct.position + dir * t).x.ToString("F2") + ";" + (ct.position + dir * t).y.ToString("F2") + ";" + (ct.position + dir * t).z.ToString("F2"))); } } foreach (var x in hits.OrderBy(x => x.Item1).Take(6)) Console.WriteLine($"  луч {x.Item1:F2} {x.Item2}"); } } // PICK=кадр,x,y — что стоит под этим пикселем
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
