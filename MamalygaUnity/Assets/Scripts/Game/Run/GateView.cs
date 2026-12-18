using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Две голубые панели, центральная стойка, крупный белый текст с обводкой и маленький силуэт одного из попутчиков.
    /// Ни одна панель не подсвечена «правильным» цветом.</summary>
    public sealed class GateView : MonoBehaviour
    {
        public GatePair pair; public float d; public bool revealed, firstGate; public Vector3 leftCenter, rightCenter;
        public const float PanelHalf = 1.05f, PanelInner = 0.35f;
        GameObject _l, _r;

        public static GateView Build(Transform parent, TrackPlan plan, GatePair pair, float d, bool first)
        {
            var p = V.U(plan.PointAt(d)); float hd = plan.HeadingAt(d); var rot = Quaternion.Euler(0, hd, 0); var rt = rot * Vector3.right;
            var go = new GameObject("Gate_" + pair.Index); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(p, rot);
            var gv = go.AddComponent<GateView>(); gv.pair = pair; gv.d = d; gv.firstGate = first;
            float off = PanelInner + PanelHalf;
            gv._l = Panel(go.transform, new Vector3(-off, 0, 0), pair.Left); gv._r = Panel(go.transform, new Vector3(off, 0, 0), pair.Right);
            gv.leftCenter = p - rt * off + Vector3.up; gv.rightCenter = p + rt * off + Vector3.up;
            var post = MeshKit.Part(go.transform, Shape.Cyl, Pal.PanelDark, new Vector3(0, 1.35f, 0), new Vector3(0.3f, 2.7f, 0.3f));
            var col = post.AddComponent<CapsuleCollider>(); col.radius = 0.5f; col.height = 1f;
            return gv;
        }

        static GameObject Panel(Transform t, Vector3 pos, GatePanel panel)
        {
            var root = new GameObject("Panel"); root.transform.SetParent(t, false); root.transform.localPosition = pos;
            MeshKit.Part(root.transform, Shape.Box, Mats.Get(Pal.Panel, 0.62f).color, new Vector3(0, 1.3f, 0), new Vector3(PanelHalf * 2, 2.3f, 0.06f));
            MeshKit.Part(root.transform, Shape.Box, Pal.PanelDark, new Vector3(0, 2.48f, 0), new Vector3(PanelHalf * 2 + 0.08f, 0.1f, 0.1f));
            MeshKit.Part(root.transform, Shape.Box, Pal.PanelDark, new Vector3(-PanelHalf, 1.3f, 0), new Vector3(0.08f, 2.4f, 0.1f));
            MeshKit.Part(root.transform, Shape.Box, Pal.PanelDark, new Vector3(PanelHalf, 1.3f, 0), new Vector3(0.08f, 2.4f, 0.1f));
            var stroke = Mats.Hex(Pal.PanelDark);
            TextKit.Outlined(root.transform, "+" + panel.Members.Count, new Vector3(0, 1.75f, -0.06f), 0.95f, Color.white, stroke);
            TextKit.Outlined(root.transform, Wrap(panel.Title), new Vector3(0, 0.95f, -0.06f), 0.27f, Color.white, stroke);
            // маленький силуэт одного из попутчиков
            var c = CharacterCatalog.Get(panel.Members[0]);
            var mini = RigBuilder.Build(Look.Of(c), root.transform, "Silhouette");
            mini.transform.localPosition = new Vector3(0, 2.55f, 0); mini.transform.localScale = Vector3.one * 0.36f;
            mini.anim.Set(Pose.Run); mini.anim.speed01 = 0.6f;
            mini.gameObject.AddComponent<Spin>().speed = new Vector3(0, 50, 0);
            return root;
        }
        static string Wrap(string s)
        {
            var sb = new System.Text.StringBuilder(); int line = 0;
            foreach (var w in s.Split(' ')) { if (line > 0 && line + 1 + w.Length > 11) { sb.Append('\n'); line = 0; } else if (line > 0) { sb.Append(' '); line++; } sb.Append(w); line += w.Length; }
            return sb.ToString();
        }

        public void Fade(bool chosenLeft)
        {
            // выбранная панель «рассыпается», вторая остаётся — повторно попутчиков не получить
            var chosen = chosenLeft ? _l : _r;
            if (chosen) chosen.transform.localScale = new Vector3(1, 0.15f, 1);
        }
    }
}
