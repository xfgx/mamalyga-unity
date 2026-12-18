using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mamalyga.Game
{
    public enum Shape { Box, Cyl, Cyl6, Cone, Sphere, Wedge, Disc, SphereS, CylS, Quad }

    /// <summary>Процедурные меши: архитектура — чёткие грани с UV, персонажи — гладкие сферы, капсулы и тела вращения.</summary>
    public static class MeshKit
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        public static bool Shadows = true;

        public static Mesh Get(Shape s)
        {
            string key = "s" + (int)s;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            switch (s)
            {
                case Shape.Box: m = Box(); break;
                case Shape.Cyl: m = Cylinder(12, false); break;
                case Shape.Cyl6: m = Cylinder(6, false); break;
                case Shape.CylS: m = Cylinder(16, true); break;
                case Shape.Cone: m = Cone(10); break;
                case Shape.Sphere: m = Sphere(10, 7, false); break;
                case Shape.SphereS: m = Sphere(20, 14, true); break;
                case Shape.Wedge: m = Wedge(); break;
                case Shape.Quad: m = Quad(); break;
                default: m = Disc(16); break;
            }
            m.name = "mk_" + s; Cache[key] = m; return m;
        }

        sealed class B
        {
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector3> n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                var nn = Vector3.Cross(b - a, c - a).normalized; int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int k = 0; k < 4; k++) n.Add(nn);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                var nn = Vector3.Cross(b - a, c - a).normalized; int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn); uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.up);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }
            public Mesh Build() { var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
        }
        static readonly Vector2 U00 = new Vector2(0, 0), U10 = new Vector2(1, 0), U11 = new Vector2(1, 1), U01 = new Vector2(0, 1);

        static Mesh Box()
        {
            var b = new B(); float h = 0.5f;
            Vector3 P(float x, float y, float z) => new Vector3(x * h, y * h, z * h);
            b.Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), U10, U00, U01, U11);
            b.Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), U10, U00, U01, U11);
            b.Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), U00, U01, U11, U10);
            b.Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), U01, U00, U10, U11);
            b.Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), U10, U00, U01, U11);
            b.Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), U10, U00, U01, U11);
            return b.Build();
        }

        static Mesh Cylinder(int sides, bool smooth)
        {
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                verts.Add(d * 0.5f + Vector3.down * 0.5f); verts.Add(d * 0.5f + Vector3.up * 0.5f);
                norms.Add(d); norms.Add(d); uvs.Add(new Vector2(i / (float)sides, 0)); uvs.Add(new Vector2(i / (float)sides, 1));
            }
            for (int i = 0; i < sides; i++) { int k = i * 2; tris.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); }
            foreach (int s in new[] { 1, -1 })
            {
                int c = verts.Count; verts.Add(Vector3.up * 0.5f * s); norms.Add(Vector3.up * s); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2 / sides; verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0.5f * s, Mathf.Sin(a) * 0.5f)); norms.Add(Vector3.up * s); uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f)); }
                for (int i = 0; i < sides; i++) { if (s > 0) tris.AddRange(new[] { c, c + 2 + i, c + 1 + i }); else tris.AddRange(new[] { c, c + 1 + i, c + 2 + i }); }
            }
            var m = new Mesh(); m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            if (!smooth) { m = Flatten(m); }
            m.RecalculateBounds(); return m;
        }
        static Mesh Flatten(Mesh src)
        {
            var b = new B(); var v = src.vertices; var t = src.triangles;
            for (int i = 0; i < t.Length; i += 3) b.Tri(v[t[i]], v[t[i + 1]], v[t[i + 2]]);
            return b.Build();
        }
        static Mesh Cone(int sides)
        {
            var b = new B(); var top = Vector3.up * .5f; var dn = Vector3.down * .5f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * .5f, -.5f, Mathf.Sin(a0) * .5f); var p1 = new Vector3(Mathf.Cos(a1) * .5f, -.5f, Mathf.Sin(a1) * .5f);
                b.Tri(p0, top, p1); b.Tri(dn, p0, p1);
            }
            return b.Build();
        }
        /// <summary>UV-сфера. smooth — гладкие нормали (персонажи «из пластилина»).</summary>
        static Mesh Sphere(int seg, int rings, bool smooth)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float th = Mathf.PI * j / rings, ph = Mathf.PI * 2 * i / seg;
                    verts.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * .5f); uvs.Add(new Vector2(i / (float)seg, 1 - j / (float)rings));
                }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * (seg + 1) + i, b2 = a + 1, c = a + seg + 1, d = c + 1;
                    tris.AddRange(new[] { a, b2, d, a, d, c });
                }
            var m = new Mesh(); m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            var n = new Vector3[verts.Count]; for (int i = 0; i < n.Length; i++) n[i] = verts[i].normalized; m.normals = n;
            FixWinding(m);
            if (!smooth) m = Flatten(m);
            m.RecalculateBounds(); return m;
        }
        static void FixWinding(Mesh m)
        {
            var v = m.vertices; var t = m.triangles; var n = m.normals;
            for (int k = 0; k < t.Length; k += 3)
            {
                var face = Vector3.Cross(v[t[k + 1]] - v[t[k]], v[t[k + 2]] - v[t[k]]);
                var c = (v[t[k]] + v[t[k + 1]] + v[t[k + 2]]) / 3f;
                if (Vector3.Dot(face, c) < 0) (t[k + 1], t[k + 2]) = (t[k + 2], t[k + 1]);
            }
            m.triangles = t; m.normals = n;
        }
        static Mesh Wedge()
        {
            var b = new B();
            Vector3 a = new Vector3(-.5f, -.5f, -.5f), c = new Vector3(.5f, -.5f, -.5f), d = new Vector3(.5f, -.5f, .5f), e = new Vector3(-.5f, -.5f, .5f);
            Vector3 f = new Vector3(-.5f, .5f, .5f), g = new Vector3(.5f, .5f, .5f);
            b.Quad(a, f, g, c, U00, U01, U11, U10); b.Quad(e, a, c, d, U00, U01, U11, U10); b.Quad(d, g, f, e, U00, U01, U11, U10); b.Tri(a, e, f); b.Tri(c, g, d);
            return b.Build();
        }
        static Mesh Disc(int sides)
        {
            var b = new B();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                b.Tri(Vector3.zero, new Vector3(Mathf.Cos(a1) * .5f, 0, Mathf.Sin(a1) * .5f), new Vector3(Mathf.Cos(a0) * .5f, 0, Mathf.Sin(a0) * .5f));
            }
            return b.Build();
        }
        static Mesh Quad()
        {
            var b = new B(); b.Quad(new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), U00, U01, U11, U10); return b.Build();
        }

        /// <summary>Гладкая капсула длиной len и радиусом r, от y=0 вниз до y=-len (кость конечности).</summary>
        public static Mesh Capsule(float r, float len)
        {
            string key = "cap" + Mathf.RoundToInt(r * 1000) + "_" + Mathf.RoundToInt(len * 1000);
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var prof = new List<Vector2>(); int cap = 6;
            for (int i = 0; i <= cap; i++) { float a = Mathf.PI / 2 * i / cap; prof.Add(new Vector2(Mathf.Sin(a) * r, -Mathf.Cos(a) * r - len + r)); }
            for (int i = 0; i <= cap; i++) { float a = Mathf.PI / 2 * i / cap; prof.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - r)); }
            m = Lathe(prof, 14); m.name = key; Cache[key] = m; return m;
        }
        /// <summary>Тело вращения по профилю (x — радиус, y — высота), гладкое.</summary>
        public static Mesh Lathe(List<Vector2> prof, int seg)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            int rows = prof.Count;
            for (int j = 0; j < rows; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2 / seg;
                    verts.Add(new Vector3(Mathf.Cos(a) * prof[j].x, prof[j].y, Mathf.Sin(a) * prof[j].x)); uvs.Add(new Vector2(i / (float)seg, j / (float)(rows - 1)));
                }
            for (int j = 0; j < rows - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * (seg + 1) + i, b2 = a + 1, c = a + seg + 1, d = c + 1;
                    tris.AddRange(new[] { a, d, b2, a, c, d });
                }
            var m = new Mesh(); m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
        public static Mesh LatheCached(string key, List<Vector2> prof, int seg)
        {
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = Lathe(prof, seg); m.name = key; Cache[key] = m; return m;
        }

        /// <summary>Плита дороги с UV: U поперёк (0..1), V вдоль (len/4 повторов).</summary>
        public static Mesh Slab(float width, float len, float thick)
        {
            string key = "slab" + Mathf.RoundToInt(width * 100) + "_" + Mathf.RoundToInt(len * 100) + "_" + Mathf.RoundToInt(thick * 100);
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var b = new B(); float w = width / 2, l = len / 2, t = thick; float rep = len / 4f;
            b.Quad(new Vector3(-w, 0, -l), new Vector3(-w, 0, l), new Vector3(w, 0, l), new Vector3(w, 0, -l), new Vector2(0, 0), new Vector2(0, rep), new Vector2(1, rep), new Vector2(1, 0));
            var side = new Vector2(0.02f, 0);
            b.Quad(new Vector3(-w, -t, -l), new Vector3(-w, -t, l), new Vector3(-w, 0, l), new Vector3(-w, 0, -l), side, side, side, side);
            b.Quad(new Vector3(w, -t, l), new Vector3(w, -t, -l), new Vector3(w, 0, -l), new Vector3(w, 0, l), side, side, side, side);
            b.Quad(new Vector3(w, -t, -l), new Vector3(-w, -t, -l), new Vector3(-w, 0, -l), new Vector3(w, 0, -l), side, side, side, side);
            b.Quad(new Vector3(-w, -t, l), new Vector3(w, -t, l), new Vector3(w, 0, l), new Vector3(-w, 0, l), side, side, side, side);
            b.Quad(new Vector3(-w, -t, -l), new Vector3(w, -t, -l), new Vector3(w, -t, l), new Vector3(-w, -t, l), side, side, side, side);
            m = b.Build(); m.name = key; Cache[key] = m; return m;
        }

        static GameObject Make(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 euler, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localEulerAngles = euler; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            bool opaque = mat == null || mat.renderQueue < 2500;
            mr.shadowCastingMode = Shadows && opaque ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = opaque;
            mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>Создать видимую деталь без коллайдера.</summary>
        public static GameObject Part(Transform parent, Shape s, Color c, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = null)
            => Make(parent, Get(s), Mats.Get(c), pos, scale, euler, name ?? s.ToString());
        public static GameObject Part(Transform parent, Shape s, uint rgb, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = null)
            => Part(parent, s, Mats.Hex(rgb), pos, scale, euler, name);
        public static GameObject Part(Transform parent, Shape s, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = null)
            => Make(parent, Get(s), m, pos, scale, euler, name ?? s.ToString());
        public static GameObject Mesh(Transform parent, Mesh mesh, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = "Mesh")
            => Make(parent, mesh, m, pos, scale, euler, name);

        /// <summary>Твёрдый блок с коллайдером (трасса, пандусы, стены).</summary>
        public static GameObject Solid(Transform parent, Shape s, uint rgb, Vector3 pos, Vector3 scale, Quaternion rot, string name = null)
        {
            var go = Part(parent, s, rgb, pos, scale, Vector3.zero, name);
            go.transform.localRotation = rot; go.AddComponent<BoxCollider>(); return go;
        }
        public static GameObject Solid(Transform parent, Shape s, Material m, Vector3 pos, Vector3 scale, Quaternion rot, string name = null)
        {
            var go = Part(parent, s, m, pos, scale, Vector3.zero, name);
            go.transform.localRotation = rot; go.AddComponent<BoxCollider>(); return go;
        }

        public static void Recolor(GameObject go, Color c) { var r = go.GetComponent<MeshRenderer>(); if (r) r.sharedMaterial = Mats.Get(c); }
    }
}
