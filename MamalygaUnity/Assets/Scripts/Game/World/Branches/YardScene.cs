using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Двор: калитка жильцов (открывается, если в шлейфе есть кто-то «из домового чата» — за ней уже заседает собрание),
    /// неисправный лифт (роутер предлагает выключить и включить весь подъезд — гаснут только окна).</summary>
    public sealed class YardScene : BranchScene
    {
        Transform _gate; bool _gateOpen, _liftFixed, _liftBusy; GameObject[] _windows; float _darkT;

        protected override void Build()
        {
            // огороженный дворик с калиткой
            for (int i = -4; i <= 4; i++)
            {
                if (Mathf.Abs(i) <= 0) continue;
                Solid(Shape.Box, 0x7A9A6Au, Pt(-3f, 0.6f, i * 0.9f), new Vector3(0.12f, 1.2f, 0.9f));
            }
            Solid(Shape.Box, 0x7A9A6Au, Pt(1f, 0.6f, -4f), new Vector3(8f, 1.2f, 0.12f)); Solid(Shape.Box, 0x7A9A6Au, Pt(1f, 0.6f, 4f), new Vector3(8f, 1.2f, 0.12f));
            Solid(Shape.Box, 0x7A9A6Au, Pt(5f, 0.6f, 0), new Vector3(0.12f, 1.2f, 8f));
            var hinge = new GameObject("GateHinge").transform; hinge.SetParent(transform, false); hinge.SetPositionAndRotation(Pt(-3f, 0, -0.45f), Along);
            _gate = hinge;
            var leaf = MeshKit.Solid(hinge, Shape.Box, 0x5A7A4Au, new Vector3(0, 0.6f, 0.45f), new Vector3(0.1f, 1.2f, 0.9f), Quaternion.identity, "Kalitka");
            var panel = Part(Shape.Box, 0x2B2F3Au, Pt(-3.1f, 1.1f, -1.0f), new Vector3(0.06f, 0.36f, 0.24f));
            Act(panel, h =>
            {
                if (_gateOpen) return;
                var who = dir.trail.followers.Find(f => f.id == "chair_intercom" || f.id == "drill_neighbor" || f.id == "president_entr" || f.id == "fan_aunt");
                if (who == null) { Sfx.Beep(); Speech.Say(panel.transform, "Только для жильцов. Наберите номер квартиры.", 2.4f, 0.6f); return; }
                _gateOpen = true; Sfx.Beep(); Speech.Say(who.rig.transform, "Пиу-пиу. Свои.", 1.8f); dir.run.Flag("kalitka");
            }, null, 1.6f, 0.3f);
            // собрание жильцов внутри
            var banner = Sign("Собрание жильцов. Повестка: ты", Pt(4.7f, 2f, 0), 0.32f, Pal.Panel, 3.6f, 0.6f);
            Look[] res = { Look.Plain(Mats.Hex(0xC07050u)), Look.Plain(Mats.Hex(0x7090C0u)), Look.Plain(Mats.Hex(0x90B070u)), Look.Plain(Mats.Hex(0xB080C0u)) };
            for (int i = 0; i < 4; i++)
            {
                Part(Shape.Box, 0x8A6A4Au, Pt(2.5f, 0.45f, -1.8f + i * 1.2f), new Vector3(0.5f, 0.08f, 0.5f));
                Npc(res[i], Pt(2.6f, 0.0f, -1.8f + i * 1.2f), FaceTrack, Pose.Sit, 0.85f);
            }
            for (int i = 0; i < 6; i++) dir.AddPickup(bp.kind + "_cache_" + i, Pt(0.5f + (i % 3) * 0.8f, 0.6f, -0.8f + (i / 3) * 1.6f));
            // неисправный лифт
            Solid(Shape.Box, 0xE6EEF6u, Pt(2f, 4f, -8f), new Vector3(4f, 8f, 3f));
            var door = Part(Shape.Box, 0x8A9AAAu, Pt(-0.02f, 1.1f, -8f), new Vector3(0.06f, 2.2f, 1.4f));
            Sign("Лифт не работает", Pt(-0.1f, 2.6f, -8f), 0.28f, Pal.Panel, 2.2f, 0.45f);
            _windows = new GameObject[8];
            for (int i = 0; i < 8; i++) _windows[i] = Part(Shape.Box, 0xFFF0A0u, Pt(-0.02f, 3.4f + (i / 2) * 1.2f, -8.7f + (i % 2) * 1.4f), new Vector3(0.05f, 0.7f, 0.6f));
            Act(door, h =>
            {
                if (_liftBusy) return;
                if (_liftFixed) { RideUp(h); return; }
                var router = dir.trail.Get("router_man");
                if (router == null) { Speech.Say(door.transform, "Лифт не работает. Совсем.", 1.8f, 0.6f); return; }
                Speech.Say(router.rig.transform, "Выключить и включить весь подъезд?", 2.4f);
                _darkT = 1.4f; _liftFixed = true; dir.run.Flag("lift_reboot");
            }, null, 1.6f, 1.0f);
        }

        void RideUp(Hero h)
        {
            _liftBusy = true;
            var top = V.U(dir.plan.PointAt(Mathf.Min(dir.plan.Length - 5f, bp.d + 6f))) + Vector3.up * 0.1f;
            h.DoBusy(Pose.Idle, 0.6f, () => { h.Teleport(top, dir.plan.HeadingAt(bp.d + 6f)); dir.Award("lift_ride", 3, top, "лифт"); _liftBusy = false; });
        }

        void Update()
        {
            if (_gateOpen && _gate) _gate.localRotation = Quaternion.Slerp(_gate.localRotation, Along * Quaternion.Euler(0, -100, 0), Time.deltaTime * 3f);
            if (_darkT > 0)
            {
                _darkT -= Time.deltaTime;
                foreach (var w in _windows) MeshKit.Recolor(w, _darkT > 0.2f ? Mats.Hex(0x202838u) : Mats.Hex(0xFFF0A0u));
                if (_darkT <= 0) Sfx.Ding();
            }
        }
    }
}
