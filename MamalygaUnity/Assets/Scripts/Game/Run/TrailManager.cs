using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Шлейф: попутчики бегут по недавнему пути лидера, огибают повороты, прыгают с задержкой,
    /// останавливаются волной, в широких местах — в 2–3 ряда, в узких — цепочкой. Не толкают героя и не закрывают таблички.</summary>
    public sealed class TrailManager : MonoBehaviour
    {
        public sealed class Follower
        {
            public string id; public CharacterDef def; public Rig rig; public Vector3 pos; public float heading, jitter, turnAwayT, lastY;
            public float respond; public bool popped;
        }
        public Hero hero; public RunDirector dir;
        public readonly List<Follower> followers = new List<Follower>();
        readonly List<Vector3> _crumbs = new List<Vector3>();
        bool _waiting;

        public bool Has(string id) { foreach (var f in followers) if (f.id == id) return true; return false; }
        public Follower Get(string id) { foreach (var f in followers) if (f.id == id) return f; return null; }

        public Follower Add(string id, Vector3 spawn)
        {
            var def = CharacterCatalog.Get(id);
            var rig = RigBuilder.Build(Look.Of(def), transform, "F_" + id);
            rig.transform.position = spawn;
            var f = new Follower { id = id, def = def, rig = rig, pos = spawn, heading = hero.heading, jitter = Random.Range(-0.25f, 0.25f), respond = Random.Range(5f, 9f), lastY = spawn.y };
            followers.Add(f);
            return f;
        }

        void Update()
        {
            if (hero == null) return;
            float dt = Time.deltaTime; var hp = hero.transform.position;
            if (_crumbs.Count == 0 || (hp - _crumbs[_crumbs.Count - 1]).sqrMagnitude > 0.09f) { _crumbs.Add(hp); if (_crumbs.Count > 800) _crumbs.RemoveAt(0); }
            _waiting = hero.state == HeroState.Hang || hero.state == HeroState.PullUp || hero.state == HeroState.Climb || hero.InStaffZone;
            if (hero.state == HeroState.Cannon || hero.state == HeroState.Flight || hero.state == HeroState.Done || hero.state == HeroState.Frozen) return; // у пушки ими управляет сцена
            int cols = dir.WideAt(hp) ? (followers.Count >= 5 ? 3 : 2) : 1;
            for (int i = 0; i < followers.Count; i++)
            {
                var f = followers[i];
                int row = i / cols, col = i % cols;
                float s = 1.8f + row * 1.3f + f.jitter;
                Vector3 target, tangent;
                PointBack(s, out target, out tangent);
                var perp = Vector3.Cross(Vector3.up, tangent).normalized;
                float colOff = cols == 1 ? 0 : (col - (cols - 1) / 2f) * 1.05f;
                target += perp * colOff;
                if (_waiting) target += perp * ((i % 2 == 1 ? 1f : -1f) * (2.2f + col * 0.8f)); // ждут в стороне, не закрывая кадр
                // освободить дорогу на развороте
                var toF = f.pos - hp; toF.y = 0;
                if (toF.magnitude < 1.4f && Vector3.Dot(hero.Forward, toF) > 0 && hero.speed > 0.5f)
                    target += Vector3.Cross(Vector3.up, hero.Forward).normalized * (Vector3.Dot(Vector3.Cross(Vector3.up, hero.Forward), toF) >= 0 ? 1.6f : -1.6f);

                var flat = target - f.pos; flat.y = 0;
                float maxSp = Hero.RunSpeed * 1.4f;
                var step = Vector3.ClampMagnitude(flat, maxSp * dt * Mathf.Clamp01(flat.magnitude * 1.5f + 0.2f));
                f.pos += step;
                f.pos.y = Mathf.Lerp(f.pos.y, target.y, 1f - Mathf.Exp(-dt * f.respond));
                float sp = step.magnitude / Mathf.Max(1e-4f, dt);
                float vy = (f.pos.y - f.lastY) / Mathf.Max(1e-4f, dt); f.lastY = f.pos.y;
                if (sp > 0.4f) f.heading = Mathf.MoveTowardsAngle(f.heading, Quaternion.LookRotation(flat.sqrMagnitude > 1e-4f ? flat : hero.Forward).eulerAngles.y, 600f * dt);
                else { var look = hp - f.pos; look.y = 0; if (look.sqrMagnitude > 0.1f) f.heading = Mathf.MoveTowardsAngle(f.heading, Quaternion.LookRotation(look).eulerAngles.y, 200f * dt); }
                if (f.turnAwayT > 0) { f.turnAwayT -= dt; var away = f.pos - hp; away.y = 0; if (away.sqrMagnitude > 0.01f) f.heading = Quaternion.LookRotation(away).eulerAngles.y; }

                var visual = f.pos + (f.def.Flies ? Vector3.up * (1.5f + Mathf.Sin(Time.time * 2 + i) * 0.15f) : Vector3.zero);
                f.rig.transform.SetPositionAndRotation(visual, Quaternion.Euler(0, f.heading, 0));
                Pose pose;
                if (f.turnAwayT > 0) pose = Pose.TurnAway;
                else if (f.def.Flies) pose = f.def.Prop == PropKind.Phone ? Pose.Phone : Pose.Run; // у летящих ноги бегут по воздуху
                else if (vy > 2.5f) pose = Pose.Jump; else if (vy < -3.5f) pose = Pose.Air;
                else if (_waiting && sp < 0.3f) pose = Pose.Idle;
                else pose = sp > 3.2f ? Pose.Run : sp > 0.35f ? Pose.Walk : Pose.Idle;
                f.rig.anim.Set(pose); f.rig.anim.speed01 = Mathf.Clamp01(sp / Hero.RunSpeed);
                if (_waiting && hero.transform.position.y > f.pos.y + 1.2f) f.rig.head.localRotation = Quaternion.Euler(-30, 0, 0); // выглядывают снизу
            }
        }

        void PointBack(float s, out Vector3 p, out Vector3 tangent)
        {
            var prev = hero.transform.position; float acc = 0; tangent = hero.Forward;
            for (int i = _crumbs.Count - 1; i >= 0; i--)
            {
                var c = _crumbs[i]; float seg = Vector3.Distance(prev, c);
                if (seg > 1e-4f) tangent = (prev - c).normalized;
                if (acc + seg >= s) { p = Vector3.Lerp(prev, c, (s - acc) / Mathf.Max(seg, 1e-4f)); tangent.y = 0; if (tangent.sqrMagnitude < 1e-4f) tangent = hero.Forward; return; }
                acc += seg; prev = c;
            }
            p = prev - tangent * (s - acc); tangent.y = 0; if (tangent.sqrMagnitude < 1e-4f) tangent = hero.Forward;
        }

        // ——— особые реакции попутчиков
        public void OnHeroFell()
        {
            bool any = false;
            foreach (var f in followers) if (f.id.StartsWith("witness_")) { f.turnAwayT = 2.8f; any = true; }
            if (any) { var w = followers.Find(x => x.id.StartsWith("witness_")); Speech.Say(w.rig.transform, "Мы ничего не видели.", 2.2f); }
        }
        public void OnHeroLanded(float fall)
        {
            var b = Get("bubble_spare");
            if (b != null && !b.popped && fall > 1.0f)
            {
                b.popped = true; Sfx.Pop();
                foreach (Transform t in b.rig.spine) if (t.name == "Sphere" && t.localScale.x < 0.13f) { Destroy(t.gameObject); break; }
                Speech.Say(b.rig.transform, "Чпок. Ровно один.", 1.8f);
            }
        }
        public IEnumerable<Follower> All => followers;
    }
}
