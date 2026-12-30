using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Готовые модели художника: Resources/Art/&lt;имя&gt;.bytes, делает Tools/assets/import_art.py. Есть файл с именем предмета — игра ставит его вместо своей заготовки,
    /// нет — остаётся заготовка. Имена те же, что в наборах Mamalyga_World и Mamalyga_Characters.</summary>
    public static class Slots
    {
        public const int Fabric = -1, Glass = -2; // вместо картинки: материалы игры и стекло
        public sealed class Piece { public int Tex; public Vector3[] V, N, Lay; public Color32[] C; public Vector2[] Uv; public BoneWeight[] W; public int[] T; }
        public sealed class Art { public readonly Dictionary<string, Piece[]> Parts = new Dictionary<string, Piece[]>(); public Vector3 Lo, Hi; }

        static readonly Dictionary<string, Art> All = new Dictionary<string, Art>(); static readonly Dictionary<string, int> TexId = new Dictionary<string, int>(); static readonly List<(string name, int kind)> Tex_ = new List<(string, int)>(); static readonly Dictionary<int, Texture2D> Pics = new Dictionary<int, Texture2D>();
        /// <summary>Свет района: ночью и на луне модели темнеют вместе со всем двором.</summary>
        public static Color Tint = Color.white;

        public static bool Has(string id) => Get(id) != null;
        public static Art Get(string id)
        {
            if (All.TryGetValue(id, out var a)) return a; var t = Resources.Load<TextAsset>("Art/" + id); return All[id] = t ? Read(t.bytes) : null;
        }
        static Art Read(byte[] b)
        {
            int o = 0; int I() { o += 4; return BitConverter.ToInt32(b, o - 4); } string S() { int n = I(); o += n; return Encoding.UTF8.GetString(b, o - n, n); }
            float[] F(int n) { var f = new float[n]; Buffer.BlockCopy(b, o, f, 0, n * 4); o += n * 4; return f; } Vector3[] V3(int n) { var f = F(n * 3); var v = new Vector3[n]; for (int i = 0; i < n; i++) v[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return v; }
            if (I() != 0x32414D4D) return null; var a = new Art(); var tex = new int[I()]; for (int i = 0; i < tex.Length; i++) { string n = S(); int kind = I(); if (!TexId.TryGetValue(n, out tex[i])) { tex[i] = TexId[n] = Tex_.Count; Tex_.Add((n, kind)); } }
            bool any = false; for (int p = I(); p > 0; p--)
            {
                string name = S(); var l = new Piece[I()]; for (int k = 0; k < l.Length; k++)
                {
                    int t = I(), flags = I(), nv = I(), nt = I(); bool small = (flags & 8) != 0; float U16() { o += 2; return (b[o - 2] | b[o - 1] << 8) / 65535f; } var q = l[k] = new Piece { Tex = t >= 0 ? tex[t] : t, N = new Vector3[nv], C = new Color32[nv] };
                    if (!small) q.V = V3(nv); else { var box = V3(2); q.V = new Vector3[nv]; for (int i = 0; i < nv; i++) { float x = U16(), y = U16(), z = U16(); q.V[i] = box[0] + new Vector3(x * box[1].x, y * box[1].y, z * box[1].z); } }
                    for (int i = 0; i < nv; i++, o += 3) q.N[i] = new Vector3((sbyte)b[o] / 127f, (sbyte)b[o + 1] / 127f, (sbyte)b[o + 2] / 127f); for (int i = 0; i < nv; i++, o += 4) q.C[i] = new Color32(b[o], b[o + 1], b[o + 2], b[o + 3]);
                    if (small) { q.Lay = new Vector3[nv]; for (int i = 0; i < nv; i++, o += 3) q.Lay[i] = new Vector3(b[o] / 255f, b[o + 1] / 255f, b[o + 2] / 255f); q.Uv = new Vector2[nv]; for (int i = 0; i < nv; i++) { float x = U16(), y = U16(); q.Uv[i] = new Vector2(x, y); } }
                    else if ((flags & 2) == 0) q.Lay = V3(nv); else { var l0 = V3(1)[0]; q.Lay = new Vector3[nv]; for (int i = 0; i < nv; i++) q.Lay[i] = l0; } if (t >= 0 && !small) { var f = F(nv * 2); q.Uv = new Vector2[nv]; for (int i = 0; i < nv; i++) q.Uv[i] = new Vector2(f[i * 2], f[i * 2 + 1]); }
                    if ((flags & 1) != 0) { q.W = new BoneWeight[nv]; for (int i = 0; i < nv; i++, o += 8) q.W[i] = new BoneWeight { boneIndex0 = b[o], boneIndex1 = b[o + 1], boneIndex2 = b[o + 2], boneIndex3 = b[o + 3], weight0 = b[o + 4] / 255f, weight1 = b[o + 5] / 255f, weight2 = b[o + 6] / 255f, weight3 = b[o + 7] / 255f }; }
                    q.T = new int[nt]; if ((flags & 4) == 0) { Buffer.BlockCopy(b, o, q.T, 0, nt * 4); o += nt * 4; } else for (int i = 0; i < nt; i++, o += 2) q.T[i] = b[o] | b[o + 1] << 8; foreach (var v in q.V) { a.Lo = any ? Vector3.Min(a.Lo, v) : v; a.Hi = any ? Vector3.Max(a.Hi, v) : v; any = true; }
                }
                a.Parts[name] = l;
            }
            return a;
        }

        // ---------------------------------------------------------------- материалы
        static Texture2D Pic(int i)
        {
            if (Pics.TryGetValue(i, out var t) && t) return t; t = Tex.Picture(Resources.Load<TextAsset>("Art/" + Tex_[i].name).bytes, true, true); t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 4; if (Tex_[i].kind != 1) t.Compress(false); t.Apply(false, true); return Pics[i] = t;
        }
        /// <summary>Глина со своей картинкой по развёртке. see — тает между камерой и героем.</summary>
        public static Material NewMat(int tex, bool see = false)
        {
            var m = Kit.NewClay(Color.white, 0.12f); m.EnableKeyword("SKIN_ON"); if (see) m.EnableKeyword("SEE_ON"); m.SetTexture("_Ov", Pic(tex)); m.SetVector("_Det", new Vector4(0, 1, Tex_[tex].kind == 2 ? 2 : 1, Tex_[tex].kind == 1 ? 1 : 0)); return m;
        }
        static readonly Dictionary<int, Material> Mats = new Dictionary<int, Material>();
        public static Material Mat(int tex, bool see) { if (tex == Fabric) return see ? Kit.ClaySee : Kit.Clay; if (tex == Glass) return Kit.Flat; int k = tex * 2 + (see ? 1 : 0); if (Mats.TryGetValue(k, out var m) && m) return m; return Mats[k] = NewMat(tex, see); }

        // ---------------------------------------------------------------- предмет в общую сетку
        /// <summary>Поставить предмет в сетку, если художник его прислал. false — рисуй сам. scale.x меньше нуля — зеркально.</summary>
        public static bool Put(MeshB m, string id, Vector3 p, float yaw, Vector3 scale, float bob = 0, bool raw = false, float dim = 1, bool lit = true)
        {
            var a = Get(id); if (a == null) return false; var c = raw ? Color.white : Tint; var r = Quaternion.Euler(0, yaw, 0); foreach (var q in a.Parts.Values) foreach (var x in q) Lay(m, x, p, r, scale, new Color(c.r * dim, c.g * dim, c.b * dim, 1), bob, false, lit); return true;
        }
        public static bool Put(MeshB m, string id, Vector3 p, float yaw = 0, float k = 1, float bob = 0, bool raw = false, float dim = 1, bool lit = true) => Put(m, id, p, yaw, new Vector3(k, k, k), bob, raw, dim, lit);
        static void Lay(MeshB m, Piece p, Vector3 pos, Quaternion rot, Vector3 s, Color tint, float bob, bool dye, bool lit = true)
        {
            var b = p.Tex == Fabric ? m : m.Layer(p.Tex); int v0 = b.V.Count; bool flip = s.x * s.y * s.z < 0, paint = tint.r < 0.995f || tint.g < 0.995f || tint.b < 0.995f; var si = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
            for (int i = 0; i < p.V.Length; i++)
            {
                var q = Vector3.Scale(p.V[i], s); b.V.Add(m.Place(pos + rot * q)); b.N.Add(m.Turn(rot * Vector3.Scale(p.N[i], si).normalized)); var l = p.Lay[i]; float g = lit ? l.x : 0; var c = p.C[i]; if (paint && g < 0.3f) c = new Color(c.r / 255f * tint.r, c.g / 255f * tint.g, c.b / 255f * tint.b, c.a / 255f); b.C.Add(c);
                b.U.Add(p.Tex == Glass ? Vector4.zero : new Vector4(bob > 0 ? Mathf.Max(0, q.y) * bob : dye ? 0 : -1, g, l.y, l.z)); if (p.Uv != null) b.W.Add(p.Uv[i]);
            }
            for (int i = 0; i < p.T.Length; i += 3) { b.T.Add(v0 + p.T[i]); b.T.Add(v0 + p.T[i + (flip ? 2 : 1)]); b.T.Add(v0 + p.T[i + (flip ? 1 : 2)]); }
        }

        // ---------------------------------------------------------------- отдельные предметы
        static readonly Dictionary<string, Mesh> Solos = new Dictionary<string, Mesh>(); static readonly HashSet<string> Dyed = new HashSet<string> { "landing_zone", "disco__tiles", "disco__tiles_2", "disco__tiles_3" }; // эти красит сама игра
        /// <summary>Предмет одной сеткой или null, если его нет.</summary>
        public static Mesh Solo(string id) => Solo(id, Vector3.one);
        public static Mesh Solo(string id, Vector3 scale)
        {
            var a = Get(id); if (a == null) return null; string key = scale == Vector3.one ? id : id + scale; if (Solos.TryGetValue(key, out var m) && m) return m; var b = new MeshB(); foreach (var q in a.Parts.Values) foreach (var x in q) Lay(b, x, Vector3.zero, Quaternion.identity, scale, Color.white, 0, Dyed.Contains(id)); return Solos[key] = b.ToMesh(id);
        }

        /// <summary>Предмет, который весь красится цветом материала: золотой голубь, силуэт магнита.</summary>
        public static Mesh Paintable(string id) { var a = Get(id); if (a == null) return null; if (Solos.TryGetValue("paint:" + id, out var m) && m) return m; var b = new MeshB(); foreach (var q in a.Parts.Values) foreach (var x in q) Lay(b, x, Vector3.zero, Quaternion.identity, Vector3.one, Color.white, 0, true); return Solos["paint:" + id] = b.ToMesh("paint-" + id); }
        /// <summary>Одна именованная часть предмета отдельной сеткой.</summary>
        public static Mesh Part(string id, string part)
        {
            var a = Get(id); string key = id + "__" + part; if (a == null || !a.Parts.TryGetValue(key, out var ps)) return Solo(id); if (Solos.TryGetValue("part:" + key, out var m) && m) return m; var b = new MeshB(); foreach (var x in ps) Lay(b, x, Vector3.zero, Quaternion.identity, Vector3.one, Color.white, 0, Dyed.Contains(key)); return Solos["part:" + key] = b.ToMesh(key);
        }

        static readonly Dictionary<string, List<(Mesh, int)>> Suits = new Dictionary<string, List<(Mesh, int)>>();
        /// <summary>Персонаж на нашем скелете: по сетке на картинку.</summary>
        public static List<(Mesh mesh, int tex)> Skin(string id)
        {
            if (id == null || !(Get("skin_" + id) is Art a) || !a.Parts.TryGetValue("skin", out var ps)) return null; if (Suits.TryGetValue(id, out var l) && l[0].Item1) return l; l = new List<(Mesh, int)>();
            foreach (var p in ps) { var b = new MeshB { W = p.Tex >= 0 ? new List<Vector2>() : null, Cuts = null }; for (int i = 0; i < p.V.Length; i++) { b.V.Add(p.V[i]); b.N.Add(p.N[i]); b.C.Add(p.C[i]); b.U.Add(p.Tex == Glass ? Vector4.zero : new Vector4(-1, p.Lay[i].x, p.Lay[i].y, p.Lay[i].z)); if (p.Uv != null) b.W.Add(p.Uv[i]); } b.T.AddRange(p.T); var m = b.ToMesh("skin_" + id); m.boneWeights = p.W; m.bindposes = BodyData.Bind; l.Add((m, p.Tex)); }
            return Suits[id] = l;
        }
        /// <summary>Шапка скина отдельно: её снимают, когда на голову падает что-то другое.</summary>
        public static Mesh SkinHat(string id)
        {
            if (!(Get("skin_" + id) is Art a) || !a.Parts.TryGetValue("hat", out var ps)) return null; string key = "skin_" + id + "/hat"; if (Solos.TryGetValue(key, out var m) && m) return m; var b = new MeshB(); foreach (var x in ps) Lay(b, x, Vector3.zero, Quaternion.identity, Vector3.one, Color.white, 0, false); return Solos[key] = b.ToMesh("hat");
        }

        // Сетка с картинками — это несколько сеток: основная и по одной на картинку. Kit.Obj ставит их вместе.
        sealed class Tie { public WeakReference Main; public List<(Mesh mesh, int tex)> More; } static readonly Dictionary<int, Tie> Ties = new Dictionary<int, Tie>();
        public static void Bind(Mesh main, Dictionary<int, MeshB> own, string name)
        {
            var l = new List<(Mesh, int)>(); var bo = main.bounds; bool any = main.vertexCount > 0; foreach (var k in own) { var m = k.Value.ToMesh(name + "+"); l.Add((m, k.Key)); if (any) bo.Encapsulate(m.bounds); else { bo = m.bounds; any = true; } } main.bounds = bo; Ties[main.GetInstanceID()] = new Tie { Main = new WeakReference(main), More = l };
        }
        public static List<(Mesh mesh, int tex)> Of(Mesh m) => Ties.Count > 0 && Ties.TryGetValue(m.GetInstanceID(), out var t) ? t.More : null;
        /// <summary>Забыть сетки прошлых уровней.</summary>
        public static void Sweep() { var dead = new List<int>(); foreach (var k in Ties) if (!(k.Value.Main.Target is Mesh m) || !m) dead.Add(k.Key); foreach (int k in dead) Ties.Remove(k); }

        // ---------------------------------------------------------------- сцены: места и препятствия из частей
        static List<(GameObject g, Mesh mesh)> _rec; static readonly HashSet<string> Indoor = new HashSet<string> { "pvz__room", "pvz__ceiling_lamps", "pvz__counter", "pvz__shelf", "pvz__fitting_curtain", "pvz__poster", "pvz__rules_board", "pvz__ficus", "pvz__pouf" };
        public static void Begin(string id, string also = null) { if (Has(id) || also != null && Has(also)) { _rec = new List<(GameObject, Mesh)>(); MeshB.AllCuts = true; } }
        public static void Seen(GameObject g, Mesh m) { if (_rec != null && m != null && m.vertexCount > 0) _rec.Add((g, m)); }
        /// <summary>Всё, что построено после Begin, сверить с присланными частями и заменить те, что есть.</summary>
        public static void End(string id, Vector3 origin, string also = null, Vector3 alsoAt = default, int side = 1, float stretch = 1, float len = 0)
        {
            var rec = _rec; _rec = null; MeshB.AllCuts = false; if (rec == null) return; var art = Get(id); var extra = also == null ? null : Get(also); var many = new Dictionary<string, int>();
            foreach (var (g, mesh) in rec)
            {
                if (g.name == "blob") continue; bool body = false; for (var t = g.transform.parent; t && !body; t = t.parent) body = t.name == "body"; if (body) continue; string n = g.name; many.TryGetValue(n, out int c); many[n] = c + 1;
                bool still = g.transform.position.sqrMagnitude < 1e-8f && Quaternion.Angle(g.transform.rotation, Quaternion.identity) < 0.01f; if (extra != null && c == 0 && (n == also || extra.Parts.ContainsKey(also + "__" + n))) Swap(g, mesh, extra, new List<(string, int)> { (n == also ? also : also + "__" + n, 0) }, alsoAt, still, side, 1, len); if (art == null) continue;
                string full = n == id ? id : id + "__" + n, one = c > 0 ? full + "_" + (c + 1) : full; if (!art.Parts.ContainsKey(one)) one = full; var names = new List<(string, int)>(); if (mesh.vertexCount > 0 && CutsOf.TryGetValue(mesh.GetInstanceID(), out var cuts) && cuts.Count > 0) { if (cuts[0].from > 0) names.Add((one, 0)); foreach (var q in cuts) names.Add((id + "__" + q.name, q.from)); } else names.Add((one, 0));
                Swap(g, mesh, art, names, origin, still, 1, n == "ball" ? 1 : stretch);
            }
            CutsOf.Clear();
        }
        public static readonly Dictionary<int, List<(string name, int from)>> CutsOf = new Dictionary<int, List<(string, int)>>(); public static bool Recording => _rec != null;
        /// <summary>Часть куска по одну сторону от плоскости z.</summary>
        static Piece Half(Piece p, float z, bool above)
        {
            var map = new Dictionary<int, int>(); var id = new List<int>(); var t = new List<int>(); for (int i = 0; i < p.T.Length; i += 3) { if ((p.V[p.T[i]].z + p.V[p.T[i + 1]].z + p.V[p.T[i + 2]].z) / 3 > z != above) continue; for (int k = 0; k < 3; k++) { int v = p.T[i + k]; if (!map.TryGetValue(v, out int n)) { map[v] = n = id.Count; id.Add(v); } t.Add(n); } }
            A[] Of<A>(A[] a) { if (a == null) return null; var r = new A[id.Count]; for (int i = 0; i < r.Length; i++) r[i] = a[id[i]]; return r; } return new Piece { Tex = p.Tex, V = Of(p.V), N = Of(p.N), Lay = Of(p.Lay), C = Of(p.C), Uv = Of(p.Uv), T = t.ToArray() };
        }
        static void Swap(GameObject g, Mesh mesh, Art art, List<(string name, int from)> names, Vector3 origin, bool still, int side, float stretch, float len = 0)
        {
            bool any = false; foreach (var q in names) any |= art.Parts.ContainsKey(q.name); if (!any) return; var r = g.GetComponent<MeshRenderer>(); bool see = r.sharedMaterial == Kit.ClaySee; var left = new List<int>(); var b = new MeshB(); var tri = mesh.triangles;
            for (int k = 0; k < names.Count; k++)
            {
                int to = k + 1 < names.Count ? names[k + 1].from : tri.Length; if (!art.Parts.TryGetValue(names[k].name, out var ps)) { for (int i = names[k].from; i < to; i++) left.Add(tri[i]); continue; }
                if (names[k].name == "turnoff" && len > 0) // мостик прислан куском в 4 м: указатель один, настил повторяем на всю длину съезда
                { int n = Mathf.Max(1, Mathf.RoundToInt(len / 4)); float l = len / n; foreach (var p in ps) { Lay(b, Half(p, -1, false), Vector3.zero, Quaternion.identity, new Vector3(side, 1, 1), Tint, 0, false); var q = Half(p, -1, true); for (int i = 0; i < n; i++) Lay(b, q, new Vector3(0, 0, i * l), Quaternion.identity, new Vector3(side, 1, l / 4), Tint, 0, false); } continue; }
                foreach (var p in ps) Lay(b, p, Vector3.zero, Quaternion.identity, new Vector3(side, 1, stretch), still && !Indoor.Contains(names[k].name) ? Tint : Color.white, 0, Dyed.Contains(names[k].name));
            }
            if (left.Count == 0 && Dyed.Contains(names[0].name) && !still) { g.GetComponent<MeshFilter>().sharedMesh = b.Own == null ? b.ToMesh(mesh.name) : null; if (b.Own != null) foreach (var k in b.Own) { g.GetComponent<MeshFilter>().sharedMesh = k.Value.ToMesh(mesh.name); r.sharedMaterial = NewMat(k.Key, see); } return; } // эту деталь красит сама игра
            if (left.Count == 0) r.enabled = false; else { var m = new Mesh { name = mesh.name, indexFormat = mesh.indexFormat }; var uv = new List<Vector4>(); mesh.GetUVs(0, uv); m.vertices = mesh.vertices; m.normals = mesh.normals; m.colors32 = mesh.colors32; m.SetUVs(0, uv); m.triangles = left.ToArray(); m.RecalculateBounds(); g.GetComponent<MeshFilter>().sharedMesh = m; }
            var o = Kit.Obj("art", g.transform, b.ToMesh("art"), see ? Kit.ClaySee : Kit.Clay, still ? origin : Vector3.zero, r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off); if (g.layer != 0) Kit.Layer(o, g.layer);
        }

        // ---------------------------------------------------------------- размеры
        public static Vector3 Size(string id) { var a = Get(id); return a.Hi - a.Lo; } public static float Top(string id) => Get(id).Hi.y;
    }

    /// <summary>Готовые движения из Blender: Resources/Art/anims.bytes. Имя — как у клипа (Run) или с персонажем (Run__pigeon). Чего нет, то по-прежнему считается формулой.</summary>
    public sealed class Take
    {
        bool _loop; int _n; float _len; Quaternion[] _q; Vector3[] _hip; static Dictionary<string, Take> _all; static readonly Dictionary<string, Take[]> Sets = new Dictionary<string, Take[]>(); static readonly Dictionary<int, Take> Vias = new Dictionary<int, Take>();
        /// <summary>Секунд в игре: весь клип или один круг цикла.</summary>
        public float Len => _len;
        static void Load()
        {
            _all = new Dictionary<string, Take>(); var ta = Resources.Load<TextAsset>("Art/anims"); if (!ta) return; var b = ta.bytes; int o = 0; int I() { o += 4; return BitConverter.ToInt32(b, o - 4); } float F() { o += 4; return BitConverter.ToSingle(b, o - 4); }
            for (int n = I(); n > 0; n--)
            {
                int l = I(); string name = Encoding.UTF8.GetString(b, o, l); o += l; var t = new Take { _loop = I() != 0, _n = I() }; o += 4; t._len = Mathf.Max(0.01f, F()); t._q = new Quaternion[t._n * B.Count]; t._hip = new Vector3[t._n]; for (int i = 0; i < t._n; i++) { float x = F(), y = F(), z = F(); t._hip[i] = new Vector3(x, y, z); }
                var f = new short[t._n * B.Count * 4]; Buffer.BlockCopy(b, o, f, 0, f.Length * 2); o += f.Length * 2; int k = 0;
                for (int i = 0; i < t._n; i++) for (int j = 0; j < B.Count; j++, k += 4) { var q = Quaternion.Normalize(new Quaternion(f[k], f[k + 1], f[k + 2], f[k + 3])); if (j >= B.Arm) { int s = (j - B.Arm) / B.Side, w = (j - B.Arm) % B.Side; if (w == 0) q = q * Body.QAi[s]; else if (w < 4) q = Body.QA[s] * q * Body.QAi[s]; } t._q[i * B.Count + j] = q; } _all[name] = t;
            }
            void Via(Clip a, Clip c, string name) { if (_all.TryGetValue(name, out var t)) Vias[((int)a << 8) + (int)c] = t; }
            foreach (var a in new[] { Clip.Idle, Clip.Stand, Clip.MenuIdle }) { Via(a, Clip.Run, "Idle_to_Run"); Via(Clip.Run, a, "Run_to_Idle"); } Via(Clip.Land, Clip.Run, "Land_to_Run"); Via(Clip.Stumble, Clip.Run, "Stumble_to_Run"); Via(Clip.Flat, Clip.Run, "Flat_to_Run");
            foreach (var a in new[] { Clip.Idle, Clip.Stand }) { Via(a, Clip.Sit, "Stand_to_Sit"); Via(Clip.Sit, a, "Sit_to_Stand"); } Via(Clip.Leap, Clip.Tuck, "Leap_to_Tuck"); Via(Clip.Tuck, Clip.Fall, "Tuck_to_Fall"); Via(Clip.Jump, Clip.Fall, "Jump_to_Fall"); Via(Clip.Leap, Clip.Fall, "Jump_to_Fall");
        }
        /// <summary>Движения персонажа по номеру клипа: свои, общие или null (считать формулой). Весь набор null — готовых движений нет вовсе.</summary>
        public static Take[] For(string who)
        {
            if (_all == null) Load(); if (_all.Count == 0) return null; who = who ?? ""; if (Sets.TryGetValue(who, out var s)) return s; var names = Enum.GetNames(typeof(Clip)); s = new Take[names.Length]; for (int i = 0; i < s.Length; i++) if (!_all.TryGetValue(names[i] + "__" + who, out s[i])) _all.TryGetValue(names[i], out s[i]); return Sets[who] = s;
        }
        /// <summary>Переход между двумя движениями или null — тогда позы просто смешиваются.</summary>
        public static Take Between(Clip a, Clip c) { if (_all == null) Load(); return Vias.TryGetValue(((int)a << 8) + (int)c, out var t) ? t : null; }
        /// <summary>push — насколько опора короче полёта: нога быстрее проходит под телом, цикл той же длины.</summary>
        public void Eval(float t, Pose p, float push = 0)
        {
            float x = t / _len; if (!_loop) x = Mathf.Clamp01(x); else { x = Mathf.Repeat(x, 1); if (push > 0) x = Mathf.Repeat(x + push / (4 * Mathf.PI) * Mathf.Sin(4 * Mathf.PI * (x - Mid)), 1); } x *= _n - 1;
            int a = Mathf.Min((int)x, _n - 1), c = Mathf.Min(a + 1, _n - 1); float k = x - a; for (int i = 0; i < B.Count; i++) p.Q[i] = Quaternion.Slerp(_q[a * B.Count + i], _q[c * B.Count + i], k); p.Hip = Vector3.Lerp(_hip[a], _hip[c], k); p.Spin = Quaternion.identity;
        }
        const float Mid = 0.40f; // середина опоры правой ноги, левая — через полцикла
    }
}
