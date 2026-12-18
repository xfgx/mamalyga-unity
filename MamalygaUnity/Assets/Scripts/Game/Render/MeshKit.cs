using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    public enum Shape { Box, Cyl, Cyl6, Cone, Sphere, Wedge, Disc }

    /// <summary>Процедурные плоско-затенённые меши. Никаких внешних ассетов: проект открывается и собирается «с нуля».</summary>
    public static class MeshKit
    {
        static readonly Dictionary<Shape, Mesh> Cache = new Dictionary<Shape, Mesh>();

        public static Mesh Get(Shape s)
        {
            if (Cache.TryGetValue(s, out var m) && m != null) return m;
            switch (s)
            {
                case Shape.Box: m = Box(); break;
                case Shape.Cyl: m = Cylinder(10); break;
                case Shape.Cyl6: m = Cylinder(6); break;
                case Shape.Cone: m = Cone(8); break;
                case Shape.Sphere: m = Sphere(8, 5); break;
                case Shape.Wedge: m = Wedge(); break;
                default: m = Disc(12); break;
            }
            m.name = "mk_" + s; Cache[s] = m; return m;
        }

        sealed class B
        {
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector3> n = new List<Vector3>(); public readonly List<int> t = new List<int>();
            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                var nn = Vector3.Cross(b - a, c - a).normalized; int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); n.Add(nn); n.Add(nn); n.Add(nn); t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }
            public Mesh Build() { var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
        }

        static Mesh Box()
        {
            var b = new B(); float h = 0.5f;
            Vector3 P(float x, float y, float z) => new Vector3(x * h, y * h, z * h);
            b.Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
            b.Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1));
            b.Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            b.Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1));
            b.Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1));
            b.Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
            return b.Build();
        }
        static Mesh Cylinder(int sides)
        {
            var b = new B();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * .5f, 0, Mathf.Sin(a0) * .5f); var p1 = new Vector3(Mathf.Cos(a1) * .5f, 0, Mathf.Sin(a1) * .5f);
                var up = Vector3.up * .5f; var dn = Vector3.down * .5f;
                b.Quad(p0 + dn, p0 + up, p1 + up, p1 + dn);
                b.Tri(up, p1 + up, p0 + up);
                b.Tri(dn, p0 + dn, p1 + dn);
            }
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
        static Mesh Sphere(int seg, int rings)
        {
            var b = new B();
            Vector3 P(int i, int j)
            {
                float th = Mathf.PI * j / rings, ph = Mathf.PI * 2 * i / seg;
                return new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * .5f;
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    var a = P(i, j); var c = P(i + 1, j); var d = P(i + 1, j + 1); var e = P(i, j + 1);
                    if (j == 0) b.Tri(a, d, e); else if (j == rings - 1) b.Tri(a, c, e); else b.Quad(a, c, d, e);
                }
            // нормали «наружу» для плоского света
            var m = b.Build(); var vs = m.vertices; var ns = m.normals; var ts = m.triangles;
            for (int k = 0; k < ts.Length; k += 3)
            {
                var center = (vs[ts[k]] + vs[ts[k + 1]] + vs[ts[k + 2]]) / 3f;
                if (Vector3.Dot(ns[ts[k]], center) < 0) { (ts[k + 1], ts[k + 2]) = (ts[k + 2], ts[k + 1]); for (int q = 0; q < 3; q++) ns[ts[k + q]] = -ns[ts[k + q]]; }
            }
            m.normals = ns; m.triangles = ts; return m;
        }
        static Mesh Wedge()
        {
            // клин: низ на z=-0.5, подъём к z=+0.5 (для пандусов и вывесок)
            var b = new B();
            Vector3 a = new Vector3(-.5f, -.5f, -.5f), c = new Vector3(.5f, -.5f, -.5f), d = new Vector3(.5f, -.5f, .5f), e = new Vector3(-.5f, -.5f, .5f);
            Vector3 f = new Vector3(-.5f, .5f, .5f), g = new Vector3(.5f, .5f, .5f);
            b.Quad(a, f, g, c); b.Quad(e, a, c, d); b.Quad(d, g, f, e); b.Tri(a, e, f); b.Tri(c, g, d);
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

        /// <summary>Создать видимую деталь без коллайдера.</summary>
        public static GameObject Part(Transform parent, Shape s, Color c, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = null)
        {
            var go = new GameObject(name ?? s.ToString());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localEulerAngles = euler; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = Get(s);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Get(c);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            return go;
        }
        public static GameObject Part(Transform parent, Shape s, uint rgb, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = null)
            => Part(parent, s, Mats.Hex(rgb), pos, scale, euler, name);

        /// <summary>Твёрдый блок с коллайдером (трасса, пандусы, стены).</summary>
        public static GameObject Solid(Transform parent, Shape s, uint rgb, Vector3 pos, Vector3 scale, Quaternion rot, string name = null)
        {
            var go = Part(parent, s, rgb, pos, scale, Vector3.zero, name);
            go.transform.localRotation = rot;
            go.AddComponent<BoxCollider>();
            return go;
        }

        public static void Recolor(GameObject go, Color c) { var r = go.GetComponent<MeshRenderer>(); if (r) r.sharedMaterial = Mats.Get(c); }
    }
}
