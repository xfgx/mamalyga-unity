using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public static class Pal
    {
        public const uint Track = 0xD3E6F8u, TrackEdge = 0x9DBCE0u, Ground = 0xC4D6E8u, Pillar = 0xC9DAEDu, Ramp = 0xD3E6F8u,
            BuildingA = 0xEEF4FBu, BuildingB = 0xDCE7F3u, BuildingC = 0xE6EEF7u, Window = 0x9DB9D8u, Panel = 0x1F73D6u, PanelDark = 0x0F5BB0u, Sidewalk = 0xDCE6F1u;
        public static readonly Color Mamalyga = Mats.Hex(0xF5C04Au), MamalygaDark = Mats.Hex(0xE3A535u), Butter = Mats.Hex(0xFFF2A6u);
    }

    public static class V { public static Vector3 U(V3 v) => new Vector3(v.x, v.y, v.z); public static V3 C(Vector3 v) => new V3(v.x, v.y, v.z); }

    /// <summary>Строит геометрию раунда по плану из ядра: широкая непрерывная лента с шевронами, крупные опоры,
    /// компактные кварталы у веток (тротуар, бордюр, деревья, фонари, лавки), дальний город — проще и в тумане.</summary>
    public static class WorldBuilder
    {
        public static Material TrackMat => Mats.Textured("track", TexKit.Track, Color.white, 0, 1f, 0.06f);
        public static Material GroundMat => Mats.Textured("ground", TexKit.Ground, Color.white, 1, 0.09f, 0.02f);
        public static Material SidewalkMat => Mats.Textured("sidewalk", TexKit.Sidewalk, Color.white, 1, 0.5f, 0.03f);
        public static Material FacadeMat(Color tint) => Mats.Textured("facade", TexKit.Facade, tint, 2, 0.25f, 0.04f);
        static Material Matte(uint c) => Mats.Get(Mats.Hex(c), 0.04f, 0.04f);
        const string LanePath = "Props/hb/lane_city_straight";
        static int _laneAxis = -1; // 0 — асфальт плитки идёт вдоль локальной X, 2 — вдоль Z

        /// <summary>Укладывает плитки дороги Hornbill (12×12 м: асфальт 7.5 м, бордюры, тротуары) по полосе: ширина подгоняется
        /// под полосу, длина — под целое число плиток. Верх асфальта — на высоте полосы.</summary>
        static void LaneTiles(Transform root, Vector3 a, Vector3 dir, float len, float width, float top, Quaternion rot)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(len / Mathf.Max(2f, width)));
            float seg = len / n;
            for (int i = 0; i < n; i++)
            {
                var c = a + dir * (seg * (i + 0.5f)); c.y = top;
                var t = AssetLib.Spawn(LanePath, root, c, rot, 1f, false, "Lane");
                if (t == null) return;
                if (_laneAxis < 0) _laneAxis = LaneAxis(t);
                if (_laneAxis == 0) t.transform.rotation = rot * Quaternion.Euler(0, 90, 0);
                float k = width / 12f; t.transform.localScale = new Vector3(t.transform.localScale.x * k, t.transform.localScale.y * k, t.transform.localScale.z * (seg / 12f));
                if (_laneAxis == 0) t.transform.localScale = new Vector3(t.transform.localScale.x * (seg / 12f) / k, t.transform.localScale.y, t.transform.localScale.z * k / (seg / 12f));
            }
        }
        /// <summary>По какой оси модели идёт асфальт: подсетка с материалом c_56607E длиннее вдоль дороги (12 м против 7.5 м).</summary>
        static int LaneAxis(GameObject tile)
        {
            foreach (var mf in tile.GetComponentsInChildren<MeshFilter>())
            {
                var mr = mf.GetComponent<MeshRenderer>(); var mesh = mf.sharedMesh; if (mr == null || mesh == null) continue;
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length && i < mesh.subMeshCount; i++)
                {
                    if (mats[i] == null || !mats[i].name.ToLowerInvariant().Contains("56607e")) continue;
                    var b = mesh.GetSubMesh(i).bounds; var ws = mf.transform.TransformVector(b.size); var rs = tile.transform.InverseTransformVector(ws);
                    return Mathf.Abs(rs.x) > Mathf.Abs(rs.z) ? 0 : 2;
                }
            }
            return 2;
        }

        public static Transform Build(TrackPlan plan, Rng rng, Transform parent)
        {
            var root = new GameObject("World").transform; root.SetParent(parent, false);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 190f;
            RenderSettings.fogColor = new Color(0.86f, 0.93f, 0.99f);

            // земля и границы
            Vector3 min = new Vector3(float.MaxValue, 0, float.MaxValue), max = new Vector3(float.MinValue, 0, float.MinValue);
            foreach (var p in plan.Path) { min = Vector3.Min(min, V.U(p)); max = Vector3.Max(max, V.U(p)); }
            min -= new Vector3(60, 0, 80); max += new Vector3(60, 0, 140);
            var center = (min + max) / 2; var size = max - min;
            MeshKit.Solid(root, Shape.Box, GroundMat, new Vector3(center.x, -0.5f, center.z), new Vector3(size.x + 200, 1, size.z + 200), Quaternion.identity, "Ground");
            float bx = 44f;
            for (float d = -40; d < plan.Length + 60; d += 20f)
            {
                var pp = V.U(plan.PointAt(Mathf.Clamp(d, 0, plan.Length)));
                float hd = plan.HeadingAt(Mathf.Clamp(d, 0, plan.Length)); var r = Quaternion.Euler(0, hd, 0) * Vector3.right; var f = Quaternion.Euler(0, hd, 0) * Vector3.forward;
                if (d < 0) pp += f * d;
                foreach (int s in new[] { -1, 1 })
                {
                    var w = new GameObject("Bound"); w.transform.SetParent(root, false); w.transform.position = pp + r * (s * bx) + Vector3.up * 10; w.transform.rotation = Quaternion.Euler(0, hd, 0);
                    w.AddComponent<BoxCollider>().size = new Vector3(1, 20, 24);
                }
            }
            var back = new GameObject("BoundBack"); back.transform.SetParent(root, false); back.transform.position = V.U(plan.PointAt(0)) + Vector3.back * 50 + Vector3.up * 10; back.AddComponent<BoxCollider>().size = new Vector3(120, 20, 1);

            // трасса: плиты Hornbill «lane_city_straight» (асфальт, разметка, бордюры) или процедурные плиты с шевронами; тёмный торец, опоры
            bool lanes = AssetLib.Has(LanePath);
            var edgeMat = Matte(lanes ? 0x4A5470u : Pal.TrackEdge); var pillarMat = Mats.Get(Mats.Hex(lanes ? 0xB8C2D6u : Pal.Pillar), 0.05f, 0.05f);
            var rampMat = lanes ? Mats.Get(Mats.Hex(0x56607Eu), 0.05f, 0.03f) : TrackMat;
            foreach (var s in plan.Strips)
            {
                var a = V.U(s.a); var b = V.U(s.b); var mid = (a + b) / 2; var dirv = b - a; dirv.y = 0; float len = dirv.magnitude;
                if (len < 0.05f) continue;
                var rot = Quaternion.LookRotation(dirv);
                float ext = s.tag == "pad" ? 0f : 0.02f;
                GameObject slab;
                if (lanes) { slab = new GameObject("Strip_" + s.tag); slab.transform.SetParent(root, false); LaneTiles(root, a, dirv.normalized, len + ext, s.width, s.top, rot); }
                else slab = MeshKit.Mesh(root, MeshKit.Slab(s.width, len + ext, 0.55f), TrackMat, Vector3.zero, Vector3.one, default, "Strip_" + s.tag);
                slab.transform.SetPositionAndRotation(new Vector3(mid.x, s.top, mid.z), rot);
                var bc = slab.AddComponent<BoxCollider>(); bc.center = new Vector3(0, -0.275f, 0); bc.size = new Vector3(s.width, 0.55f, len + ext);
                MeshKit.Part(root, Shape.Box, edgeMat, Vector3.zero, Vector3.one).transform.SetPositionAndRotation(new Vector3(mid.x, s.top - 0.62f, mid.z), rot);
                root.GetChild(root.childCount - 1).localScale = new Vector3(s.width - 0.6f, 0.16f, len);
                if (s.tag != "pad")
                    for (float t = 4f; t < len - 1f; t += 14f)
                    {
                        var pc = a + dirv.normalized * t; float ph = s.top - 0.6f;
                        var pil = MeshKit.Part(root, Shape.CylS, pillarMat, new Vector3(pc.x, ph / 2, pc.z), new Vector3(1.4f, ph, 1.4f));
                        var cc = pil.AddComponent<CapsuleCollider>(); cc.radius = 0.5f; cc.height = 1f;
                        MeshKit.Part(root, Shape.CylS, pillarMat, new Vector3(pc.x, ph - 0.15f, pc.z), new Vector3(2.0f, 0.3f, 2.0f));
                    }
                if (s.top > plan.Height + 0.1f)
                {
                    var face = MeshKit.Part(root, Shape.Box, edgeMat, Vector3.zero, Vector3.one); face.transform.SetPositionAndRotation(new Vector3(a.x, s.top - 0.7f, a.z) - dirv.normalized * 0.01f, rot);
                    face.transform.localScale = new Vector3(s.width, 1.4f, 0.04f);
                }
            }
            // пандусы — того же материала, что дорога
            foreach (var r in plan.Ramps)
            {
                var lo = V.U(r.low); var hi = V.U(r.high); var d = hi - lo;
                var rot = Quaternion.LookRotation(d); var n = rot * Vector3.up;
                var ramp = MeshKit.Mesh(root, MeshKit.Slab(r.width, d.magnitude + 0.4f, 0.3f), rampMat, Vector3.zero, Vector3.one, default, "Ramp_" + r.tag);
                ramp.transform.SetPositionAndRotation((lo + hi) / 2, rot);
                var bc = ramp.AddComponent<BoxCollider>(); bc.center = new Vector3(0, -0.15f, 0); bc.size = new Vector3(r.width, 0.3f, d.magnitude + 0.4f);
                var hd = Quaternion.LookRotation(new Vector3(d.x, 0, d.z)) * Vector3.right;
                plan.Project(r.high, out float lat);
                var toTrack = -hd * Mathf.Sign(lat);
                MeshKit.Solid(root, Shape.Box, rampMat, hi + toTrack * 0.9f - Vector3.up * 0.15f, new Vector3(2.0f, 0.3f, 2.6f), Quaternion.LookRotation(new Vector3(d.x, 0, d.z)), "RampLanding");
            }
            foreach (var g in plan.Gaps)
            {
                float hd = plan.HeadingAt(g.d1); var f = Quaternion.Euler(0, hd, 0) * Vector3.forward; var rt = Quaternion.Euler(0, hd, 0) * Vector3.right;
                var e = V.U(plan.PointAt(g.d1)); e.y = plan.Height + g.rise;
                Ledge.All.Add(new Ledge { id = "gap" + (int)g.d1, a = e - rt * (plan.Width / 2 - 0.2f), b = e + rt * (plan.Width / 2 - 0.2f), outward = -f });
                var e0 = V.U(plan.PointAt(g.d0)); e0.y = plan.Height;
                Ledge.All.Add(new Ledge { id = "gapb" + (int)g.d0, a = e0 - rt * (plan.Width / 2 - 0.2f), b = e0 + rt * (plan.Width / 2 - 0.2f), outward = f });
            }

            foreach (var b in plan.Branches) StreetBlock(plan, b, rng, root);
            Buildings(plan, rng, root);
            if (plan.IntercomArch) IntercomArch(plan, root);
            StaticBatchingUtility.Combine(root.gameObject);
            return root;
        }

        /// <summary>Компактный квартал вдоль доступной улицы у ветки: тротуар, бордюр, деревья с округлой кроной, фонари, лавка.
        /// Место для разбега и посадки у трассы оставлено свободным.</summary>
        static void StreetBlock(TrackPlan plan, BranchPlan b, Rng rng, Transform root)
        {
            var O = V.U(b.origin); var F = Quaternion.Euler(0, b.heading, 0) * Vector3.forward; var Ro = Quaternion.Euler(0, b.heading, 0) * Vector3.right * b.side;
            var along = Quaternion.LookRotation(F);
            Vector3 P(float x, float y, float z) => O + Ro * x + Vector3.up * y + F * z;
            // тротуар полосой между трассой и сценой
            var sw = MeshKit.Solid(root, Shape.Box, SidewalkMat, P(-7.5f, 0.07f, 0), new Vector3(3.2f, 0.14f, 30f), along, "Sidewalk");
            sw.transform.rotation = Quaternion.LookRotation(Vector3.Cross(Ro, Vector3.up));
            sw.transform.localScale = new Vector3(3.2f, 0.14f, 30f);
            var curb = Matte(0xB7C8DC);
            var c1 = MeshKit.Part(root, Shape.Box, curb, P(-9.15f, 0.1f, 0), new Vector3(0.2f, 0.2f, 30f)); c1.transform.rotation = sw.transform.rotation;
            var leaf = Mats.Get(Mats.Hex(0xF4F8FC), 0.15f, 0.25f); var trunk = Matte(0xC9D3DF); var metal = Mats.Get(Mats.Hex(0xAFC0D4), 0.4f, 0.1f);
            foreach (float z in new[] { -13f, -8.5f, 8.5f, 13f })
            {
                var tp = P(-8.4f, 0, z + rng.Range(-0.6f, 0.6f));
                var tree = AssetLib.Spawn("Props/hb/tree_lollipop", root, tp, Quaternion.Euler(0, rng.Range(0f, 360f), 0), rng.Range(0.8f, 1f), true, "Tree");
                if (tree != null) { foreach (var tr in tree.GetComponentsInChildren<Renderer>()) CameraRig.AddSoftOccluder(tr, 1.3f); }
                else
                {
                    MeshKit.Part(root, Shape.CylS, trunk, tp + Vector3.up * 0.9f, new Vector3(0.22f, 1.8f, 0.22f));
                    float crown = rng.Range(1.7f, 2.2f);
                    var cr = MeshKit.Part(root, Shape.SphereS, leaf, tp + Vector3.up * 2.4f, Vector3.one * crown);
                    CameraRig.AddSoftOccluder(cr.GetComponent<Renderer>(), crown * 0.5f);
                }
                var col = new GameObject("TreeCol"); col.transform.SetParent(root, false); col.transform.position = tp + Vector3.up; var cap = col.AddComponent<CapsuleCollider>(); cap.radius = 0.25f; cap.height = 2f;
            }
            for (float z = -10f; z <= 10f; z += 10f)
            {
                var lp = P(-6.2f, 0, z);
                var lamp = AssetLib.Spawn("Props/hb/street_lamp_runner", root, lp, Quaternion.LookRotation(-Ro), 0.7f, true, "Lamp");
                if (lamp != null) { foreach (var lr in lamp.GetComponentsInChildren<Renderer>()) CameraRig.AddSoftOccluder(lr, 0.4f); continue; }
                MeshKit.Part(root, Shape.CylS, metal, lp + Vector3.up * 1.7f, new Vector3(0.1f, 3.4f, 0.1f));
                var globe = MeshKit.Part(root, Shape.SphereS, Mats.Get(Mats.Hex(0xFFF6D8), 0.2f, 0.6f), lp + Vector3.up * 3.45f, new Vector3(0.36f, 0.24f, 0.36f));
                CameraRig.AddSoftOccluder(globe.GetComponent<Renderer>(), 0.2f);
            }
            var bench = MeshKit.Solid(root, Shape.Box, Matte(0xC8D6E6), P(-6.6f, 0.45f, 5.2f), new Vector3(0.5f, 0.1f, 1.8f), sw.transform.rotation, "Bench");
        }

        static void Buildings(TrackPlan plan, Rng rng, Transform root)
        {
            Color[] tints = { Mats.Hex(Pal.BuildingA), Mats.Hex(Pal.BuildingB), Mats.Hex(Pal.BuildingC) };
            for (float d = -30f; d < plan.Length + 40f; d += rng.Range(12f, 18f))
            {
                float cd = Mathf.Clamp(d, 0, plan.Length); float hd = plan.HeadingAt(cd);
                var f = Quaternion.Euler(0, hd, 0) * Vector3.forward; var rt = Quaternion.Euler(0, hd, 0) * Vector3.right;
                var basePt = V.U(plan.PointAt(cd)) + f * (d - cd); basePt.y = 0;
                foreach (int s in new[] { -1, 1 })
                {
                    if (rng.Chance(0.12f)) continue;
                    bool far = rng.Chance(0.45f);
                    float off = far ? rng.Range(48f, 70f) : rng.Range(30f, 40f);
                    var p = basePt + rt * (s * off);
                    bool nearBranch = false; foreach (var b in plan.Branches) if (Vector3.Distance(V.U(b.origin), p) < 22f) nearBranch = true;
                    if (nearBranch) continue;
                    if (d > plan.Length - 95f) continue; // у пушки — открытый вид для бокового ракурса
                    float h = far ? rng.Range(18f, 40f) : rng.Range(9f, 24f), w = rng.Range(9f, 14f), dpt = rng.Range(8f, 12f);
                    var rot = Quaternion.Euler(0, hd, 0);
                    if (AssetBuilding(root, rng, p, rot, s, far, h, w, dpt)) continue;
                    MeshKit.Solid(root, Shape.Box, FacadeMat(tints[rng.Range(0, 3)]), p + Vector3.up * h / 2, new Vector3(dpt, h, w), rot, "Building");
                    if (!far)
                    {
                        MeshKit.Part(root, Shape.Box, Matte(0xD2DEEC), p + Vector3.up * (h + 0.15f), new Vector3(dpt + 0.3f, 0.3f, w + 0.3f)).transform.rotation = rot;
                        if (rng.Chance(0.4f)) MeshKit.Part(root, Shape.Box, Matte(0xC2D1E3), p + Vector3.up * (h + 1.0f), new Vector3(1.6f, 1.4f, 1.6f)).transform.rotation = rot;
                    }
                }
            }
            var cloud = Mats.Get(Color.white, 0f, 0.4f);
            for (int i = 0; i < 16; i++)
            {
                var p = V.U(plan.PointAt(rng.Range(0, plan.Length))) + new Vector3(rng.Range(-80f, 80f), rng.Range(32f, 50f), rng.Range(-20f, 60f));
                var c = new GameObject("Cloud").transform; c.SetParent(root, false); c.position = p;
                for (int k = 0; k < 4; k++) { var cp = MeshKit.Part(c, Shape.SphereS, cloud, new Vector3(k * 2.2f - 3, rng.Range(-0.5f, 0.8f), rng.Range(-1f, 1f)), new Vector3(4.5f, 2.6f, 3.5f)); cp.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            }
        }

        /// <summary>Город из ассетов: у трассы — пёстрые дома Hornbill фасадом к дороге, дальше — советские панельки
        /// (текстуры PanelkaPack: целый фасад II-68 для высоток, панели с окнами для пятиэтажек).</summary>
        static bool AssetBuilding(Transform root, Rng rng, Vector3 p, Quaternion rot, int side, bool far, float h, float w, float dpt)
        {
            if (!far && AssetLib.Has("Props/hb/city_building_side_a"))
            {
                var face = rot * Quaternion.Euler(0, side > 0 ? -90 : 90, 0); // фасадом к трассе
                var b = AssetLib.Spawn(rng.Chance(0.5f) ? "Props/hb/city_building_side_a" : "Props/hb/city_building_side_b", root, p, face, 1f, true, "Building");
                AssetLib.FitScale(b, w, false); AssetLib.Collider(b);
                return true;
            }
            var tall = AssetLib.Tex("Tex/panelka/II-68");
            if (tall == null) return false;
            bool high = h > 22f;
            Texture2D tex = high ? tall : AssetLib.Tex("Tex/panelka/Panel" + new[] { 1, 2, 3, 5, 6 }[rng.Range(0, 5)]);
            if (tex == null) tex = tall;
            float hh = high ? h : Mathf.Round(h / 2.8f) * 2.8f; if (!high) hh = Mathf.Clamp(hh, 8.4f, 25.2f);
            var m = Mats.Textured(high ? "panelka_tall" : "panelka_" + tex.name, tex, Color.white, 2, high ? 1f / 30f : 1f / 2.8f, 0.04f);
            MeshKit.Solid(root, Shape.Box, m, p + Vector3.up * hh / 2, new Vector3(dpt, hh, w), rot, "Panelka");
            MeshKit.Part(root, Shape.Box, Matte(0x8E959E), p + Vector3.up * (hh + 0.2f), new Vector3(dpt + 0.2f, 0.4f, w + 0.2f)).transform.rotation = rot;
            return true;
        }

        static void IntercomArch(TrackPlan plan, Transform root)
        {
            float d = 14f; var p = V.U(plan.PointAt(d)); float hd = plan.HeadingAt(d); var rot = Quaternion.Euler(0, hd, 0); var rt = rot * Vector3.right;
            for (int i = -1; i <= 1; i += 2) MeshKit.Solid(root, Shape.Box, 0x6F7C8Au, p + rt * (i * 3.6f) + Vector3.up * 2.2f, new Vector3(0.6f, 4.4f, 0.6f), rot, "ArchPost");
            MeshKit.Part(root, Shape.Box, 0x6F7C8Au, p + Vector3.up * 4.6f, new Vector3(7.8f, 0.6f, 0.6f)).transform.rotation = rot;
            for (int k = 0; k < 9; k++)
            {
                var ip = p + rt * (-3.2f + k * 0.8f) + Vector3.up * 4.6f + rot * Vector3.back * 0.32f;
                var box = MeshKit.Part(root, Shape.Box, 0x2B2F3Au, ip, new Vector3(0.5f, 0.45f, 0.06f)); box.transform.rotation = rot;
                MeshKit.Part(box.transform, Shape.SphereS, 0xD83A3Au, new Vector3(0.3f, 0.3f, -0.6f), new Vector3(0.15f, 0.15f, 0.6f));
            }
            var t = TextKit.Outlined(root, "Арка домофонов. Звоните всем", Vector3.zero, 0.42f, Color.white, Mats.Hex(Pal.PanelDark));
            t.transform.SetPositionAndRotation(p + Vector3.up * 5.4f, rot);
        }

        /// <summary>Порция мамалыги: неровные золотистые горки каши и кубик масла.</summary>
        public static GameObject Mamalyga(Transform parent, Vector3 pos, float scale = 1f)
        {
            var go = new GameObject("Mamalyga"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var v = new GameObject("v").transform; v.SetParent(go.transform, false); v.localScale = Vector3.one * scale;
            var m1 = Mats.Get(Pal.Mamalyga, 0.45f, 0.2f); var m2 = Mats.Get(Pal.MamalygaDark, 0.45f, 0.2f);
            MeshKit.Part(v, Shape.SphereS, m1, new Vector3(0, 0, 0), new Vector3(0.62f, 0.38f, 0.56f));
            MeshKit.Part(v, Shape.SphereS, m2, new Vector3(0.12f, 0.12f, 0.05f), new Vector3(0.36f, 0.3f, 0.34f));
            MeshKit.Part(v, Shape.SphereS, m1, new Vector3(-0.1f, 0.15f, -0.06f), new Vector3(0.3f, 0.26f, 0.3f));
            MeshKit.Part(v, Shape.Box, Mats.Get(Pal.Butter, 0.6f, 0.2f), new Vector3(0.0f, 0.31f, 0.0f), new Vector3(0.14f, 0.12f, 0.14f), new Vector3(0, 30, 8));
            v.gameObject.AddComponent<Spin>().speed = new Vector3(0, 90, 0);
            v.gameObject.AddComponent<Bob>().amp = 0.1f;
            return go;
        }
    }
}
