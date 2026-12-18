using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Крыша пониже трассы: на неё можно спрыгнуть, повисеть на краю, спуститься по пандусу.
    /// Если в шлейфе есть кто-то «с района», стая узнаёт своих и выстраивается стрелкой к тайнику.</summary>
    public sealed class RoofScene : BranchScene
    {
        const float RoofY = 2.6f;
        readonly System.Collections.Generic.List<Rig> _flock = new System.Collections.Generic.List<Rig>();
        GameObject _cache; bool _arrow, _opened; float _arrowT;

        protected override void Build()
        {
            // крыша вплотную к трассе: с края трассы (x≈−13) на неё можно спрыгнуть
            Solid(Shape.Box, 0xDCE6F0u, Pt(-6.5f, RoofY / 2, 0), new Vector3(12f, RoofY, 14f));
            Part(Shape.Box, 0xC4D2E2u, Pt(-6.5f, RoofY + 0.15f, -7f), new Vector3(12f, 0.3f, 0.2f));
            Part(Shape.Box, 0xC4D2E2u, Pt(-6.5f, RoofY + 0.15f, 7f), new Vector3(12f, 0.3f, 0.2f));
            Solid(Shape.Box, 0xB8C4D2u, Pt(-3.2f, RoofY + 1f, 3.5f), new Vector3(1.2f, 2f, 1.2f)); // труба
            Ledge.All.Add(new Ledge { id = "roof_edge", a = Pt(-0.5f, RoofY, 0.5f), b = Pt(-0.5f, RoofY, 6.5f), outward = Ro });
            // пандус с крыши вниз
            var lo = Pt(0.9f, 0, -9.5f); var hi = Pt(0.9f, RoofY, -2.5f); var d = hi - lo;
            var rr = Quaternion.LookRotation(d); MeshKit.Solid(transform, Shape.Box, Pal.Ramp, (lo + hi) / 2 - rr * Vector3.up * 0.15f, new Vector3(2.4f, 0.3f, d.magnitude), rr, "RoofRamp");
            Solid(Shape.Box, Pal.Ramp, Pt(0.4f, RoofY - 0.15f, -1.6f), new Vector3(2.2f, 0.3f, 1.8f));
            // стая голубей с человеческими лицами
            for (int i = 0; i < 7; i++)
            {
                var r = Npc(new Look { head = HeadKind.Pigeon, body = BodyKind.PigeonMuscle, prop = PropKind.None, a = Mats.Hex(0x8C93A6u), b = Mats.Hex(0x5B6275u) },
                    Pt(-10f + (i % 4) * 1.6f, RoofY, -3f + (i / 4) * 2.2f), Quaternion.Euler(0, Random.Range(0, 360), 0), Pose.Idle, 0.45f);
                _flock.Add(r);
            }
            // тайник за трубой
            _cache = Part(Shape.Box, 0x7A5A3Au, Pt(-2.1f, RoofY + 0.3f, 3.5f), new Vector3(0.7f, 0.6f, 0.9f));
            Act(_cache, h =>
            {
                if (_opened) return;
                if (!_arrow) { Speech.Say(_cache.transform, "Закрыто. Тут свои.", 1.6f); return; }
                _opened = true; _cache.transform.localScale = new Vector3(0.7f, 0.2f, 0.9f);
                dir.Award("cache_roof", 8, _cache.transform.position, "тайник");
            }, null, 1.6f, 0.5f);
        }

        void Update()
        {
            if (dir == null || Hero == null) return;
            var hp = Hero.transform.position;
            bool onRoof = HeroDist(Pt(-6.5f, 0, 0)) < 8.5f && hp.y > RoofY - 0.3f && hp.y < RoofY + 1.5f;
            bool district = dir.trail.Has("muscle_pigeon") || dir.trail.Has("sparrow_bag") || dir.trail.Has("pigeon_phone");
            if (onRoof && district && !_arrow) { _arrow = true; _arrowT = 5f; var f = dir.trail.followers.Find(x => x.id == "muscle_pigeon" || x.id == "sparrow_bag" || x.id == "pigeon_phone"); if (f != null) Speech.Say(f.rig.transform, "Пацаны, это со мной.", 2f); dir.run.Flag("flock_arrow"); }
            for (int i = 0; i < _flock.Count; i++)
            {
                var r = _flock[i]; Vector3 target;
                if (_arrowT > 0)
                {
                    // стрелка: остриё к тайнику
                    var tip = _cache.transform.position; var from = Pt(-10.5f, RoofY, -4f); var dirv = (tip - from); dirv.y = 0; var n = dirv.normalized; var side = Vector3.Cross(Vector3.up, n);
                    int k = i / 2; int s = i % 2 == 0 ? 1 : -1;
                    target = i == 0 ? tip - n * 1.2f : tip - n * (1.2f + k * 0.8f) + side * (s * k * 0.6f);
                    if (i == _flock.Count - 1) target = from + n * 1.5f;
                    target.y = RoofY;
                }
                else target = r.transform.position + new Vector3(Mathf.Sin(Time.time * 0.7f + i) * 0.01f, 0, Mathf.Cos(Time.time * 0.6f + i * 2) * 0.01f);
                var mv = target - r.transform.position;
                r.transform.position = Vector3.MoveTowards(r.transform.position, target, Time.deltaTime * 3f);
                r.anim.Set(mv.magnitude > 0.05f ? Pose.Walk : Pose.Idle);
                if (mv.sqrMagnitude > 0.0025f) { mv.y = 0; r.transform.rotation = Quaternion.LookRotation(mv); }
            }
            if (_arrowT > 0) _arrowT -= Time.deltaTime;
        }
    }
}
