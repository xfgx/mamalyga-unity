using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Спортплощадка: турник, на котором можно висеть и подтягиваться, и рука из канализации с секундомером:
    /// во время подтягиваний показывает оценку «четверг».</summary>
    public sealed class SportsScene : BranchScene
    {
        TextMesh _watch; Ledge _bar; bool _judged; int _pull;

        protected override void Build()
        {
            Part(Shape.Box, 0xB8D8C0u, Pt(0, 0.02f, 0), new Vector3(10f, 0.04f, 12f));
            Sign("Спортплощадка", Pt(4f, 3.4f, 0), 0.5f, Pal.Panel, 3.4f, 0.7f);
            var a = Pt(-1f, 2.4f, -1.2f); var b = Pt(-1f, 2.4f, 1.2f);
            Part(Shape.Cyl6, 0x6A7A8Au, Pt(-1f, 1.25f, -1.25f), new Vector3(0.12f, 2.5f, 0.12f));
            Part(Shape.Cyl6, 0x6A7A8Au, Pt(-1f, 1.25f, 1.25f), new Vector3(0.12f, 2.5f, 0.12f));
            var bar = Part(Shape.Cyl6, 0xC0C8D0u, (a + b) / 2, new Vector3(0.06f, 2.5f, 0.06f)); bar.transform.rotation = Quaternion.LookRotation(Vector3.up, Ro) * Quaternion.Euler(90, 0, 0);
            bar.transform.rotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            _bar = new Ledge { id = "bar", a = a, b = b, outward = -Ro, bar = true }; Ledge.All.Add(_bar);
            // брусья и скамья — декор
            Part(Shape.Box, 0x8AA0B8u, Pt(2f, 0.5f, 3f), new Vector3(0.4f, 0.1f, 2f)); Part(Shape.Box, 0x8AA0B8u, Pt(2.8f, 0.5f, 3f), new Vector3(0.4f, 0.1f, 2f));
            // люк и рука с секундомером
            Part(Shape.Cyl, 0x404850u, Pt(-3f, 0.03f, 2.2f), new Vector3(1.1f, 0.05f, 1.1f));
            var arm = new GameObject("SewerHand").transform; arm.SetParent(transform, false); arm.position = Pt(-3f, 0, 2.2f);
            MeshKit.Part(arm, Shape.Cyl6, 0xE6B894u, new Vector3(0, 0.45f, 0), new Vector3(0.12f, 0.9f, 0.12f));
            MeshKit.Part(arm, Shape.Sphere, 0xE6B894u, new Vector3(0, 0.95f, 0), new Vector3(0.16f, 0.16f, 0.16f));
            MeshKit.Part(arm, Shape.Cyl, 0xC0C0C0u, new Vector3(0, 1.1f, 0.05f), new Vector3(0.28f, 0.05f, 0.28f), new Vector3(90, 0, 0));
            _watch = TextKit.Make(arm, "00:00", new Vector3(0, 1.45f, 0), 0.22f, new Color(0.1f, 0.1f, 0.15f));
            _watch.gameObject.AddComponent<Billboard>();
        }

        public override void OnPullUp(Ledge l)
        {
            if (l != _bar) return;
            _pull++;
            _watch.text = _pull % 3 == 0 ? "Оценка: ЧЕТВЕРГ" : "Оценка: четверг";
            if (!_judged && dir.trail.Has("trophy_judge")) { _judged = true; Speech.Say(dir.trail.Get("trophy_judge").rig.transform, "Не засчитано. Подбородок в отпуске.", 2.4f); }
        }

        void Update()
        {
            if (_watch && Hero != null && Hero.CurrentLedge != _bar) _watch.text = (Time.time % 60f).ToString("00.0");
        }
    }
}
