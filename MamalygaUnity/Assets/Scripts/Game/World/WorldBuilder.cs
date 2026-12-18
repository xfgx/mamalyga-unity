using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public static class Pal
    {
        public const uint Track = 0xDCEBFAu, TrackEdge = 0xA9C6E6u, Ground = 0xC4D6E8u, Pillar = 0xB4C8DEu, Ramp = 0xCFE0F2u,
            BuildingA = 0xEEF4FBu, BuildingB = 0xD8E6F4u, BuildingC = 0xE6EEF7u, Window = 0x9DB9D8u, Panel = 0x39B3E8u, PanelDark = 0x167AB8u, Sidewalk = 0xD6E2EEu;
        public static readonly Color Mamalyga = Mats.Hex(0xF2C14Eu), MamalygaDark = Mats.Hex(0xDDA23Au), Butter = Mats.Hex(0xFFF2A6u);
    }

    public static class V { public static Vector3 U(V3 v) => new Vector3(v.x, v.y, v.z); public static V3 C(Vector3 v) => new V3(v.x, v.y, v.z); }

    /// <summary>Строит геометрию раунда по плану из ядра.</summary>
    public static class WorldBuilder
    {
        public static Transform Build(TrackPlan plan, Rng rng, Transform parent)
        {
            var root = new GameObject("World").transform; root.SetParent(parent, false);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 45f; RenderSettings.fogEndDistance = 150f;
            RenderSettings.fogColor = new Color(0.82f, 0.9f, 0.98f);

            // земля и границы
            Vector3 min = new Vector3(float.MaxValue, 0, float.MaxValue), max = new Vector3(float.MinValue, 0, float.MinValue);
            foreach (var p in plan.Path) { min = Vector3.Min(min, V.U(p)); max = Vector3.Max(max, V.U(p)); }
            min -= new Vector3(60, 0, 80); max += new Vector3(60, 0, 140);
            var center = (min + max) / 2; var size = max - min;
            MeshKit.Solid(root, Shape.Box, Pal.Ground, new Vector3(center.x, -0.5f, center.z), new Vector3(size.x + 200, 1, size.z + 200), Quaternion.identity, "Ground");
            float bx = 44f;
            for (float d = -40; d < plan.Length + 60; d += 20f)
            {
                var pp = V.U(plan.PointAt(Mathf.Clamp(d, 0, plan.Length))) + (d < 0 ? Vector3.back * -d * 0 : Vector3.zero);
                float hd = plan.HeadingAt(Mathf.Clamp(d, 0, plan.Length)); var r = Quaternion.Euler(0, hd, 0) * Vector3.right; var f = Quaternion.Euler(0, hd, 0) * Vector3.forward;
                if (d < 0) pp += f * d;
                foreach (int s in new[] { -1, 1 })
                {
                    var w = new GameObject("Bound"); w.transform.SetParent(root, false); w.transform.position = pp + r * (s * bx) + Vector3.up * 10; w.transform.rotation = Quaternion.Euler(0, hd, 0);
                    w.AddComponent<BoxCollider>().size = new Vector3(1, 20, 24);
                }
            }
            var back = new GameObject("BoundBack"); back.transform.SetParent(root, false); back.transform.position = V.U(plan.PointAt(0)) + Vector3.back * 50 + Vector3.up * 10; back.AddComponent<BoxCollider>().size = new Vector3(120, 20, 1);

            // трасса
            foreach (var s in plan.Strips)
            {
                var a = V.U(s.a); var b = V.U(s.b); var mid = (a + b) / 2; var dirv = b - a; dirv.y = 0; float len = dirv.magnitude;
                if (len < 0.05f) continue;
                var rot = Quaternion.LookRotation(dirv);
                var top = MeshKit.Solid(root, Shape.Box, s.tag == "pad" ? Pal.Track : Pal.Track, new Vector3(mid.x, s.top - 0.3f, mid.z), new Vector3(s.width, 0.6f, len), rot, "Strip_" + s.tag);
                MeshKit.Part(root, Shape.Box, Pal.TrackEdge, Vector3.zero, Vector3.one).transform.SetPositionAndRotation(new Vector3(mid.x, s.top - 0.62f, mid.z), rot);
                var edge = root.GetChild(root.childCount - 1); edge.localScale = new Vector3(s.width + 0.06f, 0.08f, len + 0.02f);
                if (s.tag != "pad")
                    for (float t = 3f; t < len; t += 11f)
                    {
                        var pc = a + dirv.normalized * t;
                        MeshKit.Part(root, Shape.Cyl6, Pal.Pillar, new Vector3(pc.x, (s.top - 0.6f) / 2, pc.z), new Vector3(0.9f, s.top - 0.6f, 0.9f));
                    }
                // ступенька вниз после поднятой кромки
                if (s.top > plan.Height + 0.1f)
                {
                    var face = MeshKit.Part(root, Shape.Box, Pal.TrackEdge, Vector3.zero, Vector3.one); face.transform.SetPositionAndRotation(new Vector3(a.x, s.top - 0.7f, a.z) - dirv.normalized * 0.01f, rot);
                    face.transform.localScale = new Vector3(s.width, 1.4f, 0.04f);
                }
            }
            // пандусы
            foreach (var r in plan.Ramps)
            {
                var lo = V.U(r.low); var hi = V.U(r.high); var d = hi - lo; float flat = new Vector2(d.x, d.z).magnitude;
                var rot = Quaternion.LookRotation(d);
                var n = rot * Vector3.up;
                MeshKit.Solid(root, Shape.Box, Pal.Ramp, (lo + hi) / 2 - n * 0.15f, new Vector3(r.width, 0.3f, d.magnitude + 0.4f), rot, "Ramp_" + r.tag);
                // поручни-ступеньки для читаемости
                for (int i = 1; i < 8; i++) MeshKit.Part(root, Shape.Box, Pal.TrackEdge, Vector3.Lerp(lo, hi, i / 8f) + n * 0.02f, new Vector3(r.width, 0.03f, 0.12f)).transform.rotation = rot;
                // площадка между пандусом и трассой
                var hd = Quaternion.LookRotation(new Vector3(d.x, 0, d.z)) * Vector3.right;
                plan.Project(r.high, out float lat);
                var toTrack = -hd * Mathf.Sign(lat);
                MeshKit.Solid(root, Shape.Box, Pal.Ramp, hi + toTrack * 0.9f - Vector3.up * 0.15f, new Vector3(2.0f, 0.3f, 2.6f), Quaternion.LookRotation(new Vector3(d.x, 0, d.z)), "RampLanding");
            }
            // кромки разрывов
            foreach (var g in plan.Gaps)
            {
                float hd = plan.HeadingAt(g.d1); var f = Quaternion.Euler(0, hd, 0) * Vector3.forward; var rt = Quaternion.Euler(0, hd, 0) * Vector3.right;
                var e = V.U(plan.PointAt(g.d1)); e.y = plan.Height + g.rise;
                Ledge.All.Add(new Ledge { id = "gap" + (int)g.d1, a = e - rt * (plan.Width / 2 - 0.2f), b = e + rt * (plan.Width / 2 - 0.2f), outward = -f });
                // и задняя кромка — на случай, если сорвался обратно
                var e0 = V.U(plan.PointAt(g.d0)); e0.y = plan.Height;
                Ledge.All.Add(new Ledge { id = "gapb" + (int)g.d0, a = e0 - rt * (plan.Width / 2 - 0.2f), b = e0 + rt * (plan.Width / 2 - 0.2f), outward = f });
            }

            Buildings(plan, rng, root);
            if (plan.IntercomArch) IntercomArch(plan, root);
            StaticBatchingUtility.Combine(root.gameObject); // всё построенное здесь неподвижно — меньше вызовов отрисовки
            return root;
        }

        static void Buildings(TrackPlan plan, Rng rng, Transform root)
        {
            uint[] cols = { Pal.BuildingA, Pal.BuildingB, Pal.BuildingC };
            for (float d = -30f; d < plan.Length + 40f; d += rng.Range(11f, 17f))
            {
                float cd = Mathf.Clamp(d, 0, plan.Length); float hd = plan.HeadingAt(cd);
                var f = Quaternion.Euler(0, hd, 0) * Vector3.forward; var rt = Quaternion.Euler(0, hd, 0) * Vector3.right;
                var basePt = V.U(plan.PointAt(cd)) + f * (d - cd); basePt.y = 0;
                foreach (int s in new[] { -1, 1 })
                {
                    if (rng.Chance(0.15f)) continue;
                    float off = rng.Range(32f, 52f);
                    var p = basePt + rt * (s * off);
                    bool nearBranch = false; foreach (var b in plan.Branches) if (Vector3.Distance(V.U(b.origin), p) < 24f) nearBranch = true;
                    if (nearBranch) continue;
                    if (d > plan.Length - 95f) continue; // у пушки — открытый вид для бокового ракурса
                    float h = rng.Range(8f, 34f), w = rng.Range(8f, 13f), dpt = rng.Range(8f, 12f);
                    var rot = Quaternion.Euler(0, hd, 0);
                    var go = MeshKit.Solid(root, Shape.Box, cols[rng.Range(0, 3)], p + Vector3.up * h / 2, new Vector3(dpt, h, w), rot, "Building");
                    // окна на стороне к трассе
                    int rows = Mathf.Min(8, (int)(h / 3.2f)), colsN = (int)(w / 2.6f);
                    for (int i = 0; i < rows; i++)
                        for (int j = 0; j < colsN; j++)
                        {
                            if (rng.Chance(0.25f)) continue;
                            var wp = p + Vector3.up * (2.2f + i * 3.2f) + rt * (-s * (dpt / 2 + 0.02f)) + f * (-w / 2 + 1.3f + j * 2.6f);
                            var win = MeshKit.Part(root, Shape.Box, Pal.Window, wp, new Vector3(0.05f, 1.3f, 1.1f)); win.transform.rotation = rot;
                        }
                    if (rng.Chance(0.3f)) MeshKit.Part(root, Shape.Box, 0x9FB6CEu, p + Vector3.up * (h + 0.8f), new Vector3(1.2f, 1.6f, 1.2f)).transform.rotation = rot;
                }
            }
            // облака
            for (int i = 0; i < 18; i++)
            {
                var p = V.U(plan.PointAt(rng.Range(0, plan.Length))) + new Vector3(rng.Range(-70f, 70f), rng.Range(28f, 45f), rng.Range(-20f, 60f));
                var c = new GameObject("Cloud").transform; c.SetParent(root, false); c.position = p;
                for (int k = 0; k < 4; k++) MeshKit.Part(c, Shape.Sphere, 0xFFFFFFu, new Vector3(k * 2.2f - 3, rng.Range(-0.5f, 0.8f), rng.Range(-1f, 1f)), new Vector3(4.5f, 2.6f, 3.5f));
            }
        }

        static void IntercomArch(TrackPlan plan, Transform root)
        {
            float d = 14f; var p = V.U(plan.PointAt(d)); float hd = plan.HeadingAt(d); var rot = Quaternion.Euler(0, hd, 0); var rt = rot * Vector3.right;
            for (int i = -1; i <= 1; i += 2) MeshKit.Part(root, Shape.Box, 0x6F7C8Au, p + rt * (i * 3.6f) + Vector3.up * 2.2f, new Vector3(0.6f, 4.4f, 0.6f)).transform.rotation = rot;
            MeshKit.Part(root, Shape.Box, 0x6F7C8Au, p + Vector3.up * 4.6f, new Vector3(7.8f, 0.6f, 0.6f)).transform.rotation = rot;
            for (int k = 0; k < 9; k++)
            {
                var ip = p + rt * (-3.2f + k * 0.8f) + Vector3.up * 4.6f + rot * Vector3.back * 0.32f;
                var box = MeshKit.Part(root, Shape.Box, 0x2B2F3Au, ip, new Vector3(0.5f, 0.45f, 0.06f)); box.transform.rotation = rot;
                MeshKit.Part(box.transform, Shape.Sphere, 0xD83A3Au, new Vector3(0.3f, 0.3f, -0.6f), new Vector3(0.15f, 0.15f, 0.6f));
            }
            var t = TextKit.Outlined(root, "Арка домофонов. Звоните всем", Vector3.zero, 0.42f, Color.white, Mats.Hex(Pal.PanelDark));
            t.transform.SetPositionAndRotation(p + Vector3.up * 5.4f, rot);
        }

        /// <summary>Порция мамалыги: неровные золотистые горки каши и кубик масла.</summary>
        public static GameObject Mamalyga(Transform parent, Vector3 pos, float scale = 1f)
        {
            var go = new GameObject("Mamalyga"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var v = new GameObject("v").transform; v.SetParent(go.transform, false); v.localScale = Vector3.one * scale;
            MeshKit.Part(v, Shape.Sphere, Pal.Mamalyga, new Vector3(0, 0, 0), new Vector3(0.62f, 0.38f, 0.56f));
            MeshKit.Part(v, Shape.Sphere, Pal.MamalygaDark, new Vector3(0.12f, 0.12f, 0.05f), new Vector3(0.36f, 0.3f, 0.34f));
            MeshKit.Part(v, Shape.Sphere, Pal.Mamalyga, new Vector3(-0.1f, 0.15f, -0.06f), new Vector3(0.3f, 0.26f, 0.3f));
            MeshKit.Part(v, Shape.Box, Pal.Butter, new Vector3(0.0f, 0.31f, 0.0f), new Vector3(0.14f, 0.12f, 0.14f), new Vector3(0, 30, 8));
            v.gameObject.AddComponent<Spin>().speed = new Vector3(0, 90, 0);
            v.gameObject.AddComponent<Bob>().amp = 0.1f;
            return go;
        }
    }
}
