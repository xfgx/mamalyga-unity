using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Две широкие полупрозрачные бирюзовые панели на тонких стойках, крупная белая тема в 1–2 строки и компактное «+N».
    /// Ни одна панель не подсвечена «правильным» цветом.</summary>
    public sealed class GateView : MonoBehaviour
    {
        public GatePair pair; public float d; public bool revealed, firstGate; public Vector3 leftCenter, rightCenter;
        public const float PanelHalf = 1.32f, PanelInner = 0.12f;
        GameObject _l, _r;

        public static GateView Build(Transform parent, TrackPlan plan, GatePair pair, float d, bool first)
        {
            var p = V.U(plan.PointAt(d)); float hd = plan.HeadingAt(d); var rot = Quaternion.Euler(0, hd, 0); var rt = rot * Vector3.right;
            var go = new GameObject("Gate_" + pair.Index); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(p, rot);
            var gv = go.AddComponent<GateView>(); gv.pair = pair; gv.d = d; gv.firstGate = first;
            float off = PanelInner + PanelHalf;
            gv._l = Panel(go.transform, new Vector3(-off, 0, 0), pair.Left); gv._r = Panel(go.transform, new Vector3(off, 0, 0), pair.Right);
            gv.leftCenter = p - rt * off + Vector3.up; gv.rightCenter = p + rt * off + Vector3.up;
            var post = MeshKit.Part(go.transform, Shape.CylS, Mats.Get(Mats.Hex(0x1C8FC9), 0.4f, 0.2f), new Vector3(0, 1.4f, 0), new Vector3(0.16f, 2.8f, 0.16f));
            var col = post.AddComponent<CapsuleCollider>(); col.radius = 0.5f; col.height = 1f;
            if (AssetLib.Has("Props/hb/gate_frame_single")) post.GetComponent<Renderer>().enabled = false; // у рам свои стойки
            CameraRig.AddSoftOccluder(post.GetComponent<Renderer>(), 0.3f);
            return gv;
        }

        static GameObject Panel(Transform t, Vector3 pos, GatePanel panel)
        {
            var root = new GameObject("Panel"); root.transform.SetParent(t, false); root.transform.localPosition = pos;
            // рама ворот Hornbill (hc_crowd gate_frame_single) по ширине панели; без ассетов — процедурная панель
            var fm = AssetLib.Spawn("Props/hb/gate_frame_single", root.transform, root.transform.position, root.transform.rotation, 1f, true, "Frame");
            float tz = -0.06f;
            if (fm != null) { AssetLib.FitScale(fm, PanelHalf * 2, false); tz = -0.3f; }
            else
            {
                MeshKit.Part(root.transform, Shape.Box, Mats.Get(new Color(0.22f, 0.78f, 0.95f, 0.55f)), new Vector3(0, 1.45f, 0), new Vector3(PanelHalf * 2 - 0.04f, 1.5f, 0.05f));
                var frame = Mats.Get(Mats.Hex(0x1C8FC9), 0.4f, 0.2f);
                MeshKit.Part(root.transform, Shape.Box, frame, new Vector3(0, 2.22f, 0), new Vector3(PanelHalf * 2, 0.06f, 0.07f));
                MeshKit.Part(root.transform, Shape.Box, frame, new Vector3(0, 0.68f, 0), new Vector3(PanelHalf * 2, 0.06f, 0.07f));
                float edge = pos.x < 0 ? -PanelHalf : PanelHalf;
                MeshKit.Part(root.transform, Shape.CylS, frame, new Vector3(edge, 1.4f, 0), new Vector3(0.1f, 2.8f, 0.1f));
            }
            var ink = new Color(0.05f, 0.45f, 0.72f, 1f);
            // тема — крупно, число — компактно сбоку
            var title = TextKit.Outlined(root.transform, Wrap(panel.Title), new Vector3(0, 1.42f, tz), 0.56f, Color.white, ink);
            TextKit.FitWidth(title.GetComponent<TextMesh>(), PanelHalf * 2 - 0.3f);
            TextKit.Outlined(root.transform, "+" + panel.Members.Count, new Vector3(0, 2.02f, tz), 0.42f, Color.white, ink);
            // после разворота камера может оказаться в панели — панель и подписи тогда не рисуются
            foreach (var rr in root.GetComponentsInChildren<Renderer>()) CameraRig.AddSoftOccluder(rr, PanelHalf);
            return root;
        }
        static string Wrap(string s)
        {
            if (s.Length <= 10) return s;
            int mid = s.Length / 2, best = -1;
            for (int i = 0; i < s.Length; i++) if (s[i] == ' ' && (best < 0 || Mathf.Abs(i - mid) < Mathf.Abs(best - mid))) best = i;
            return best > 0 ? s.Substring(0, best) + "\n" + s.Substring(best + 1) : s;
        }

        public void Fade(bool chosenLeft)
        {
            var chosen = chosenLeft ? _l : _r;
            if (chosen) chosen.transform.localScale = new Vector3(1, 0.15f, 1);
        }
    }
}
