using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public enum HeroState { Move, Hang, PullUp, Climb, Dance, Lie, GetUp, Busy, Approach, Cannon, Flight, Done, Frozen }

    /// <summary>Синий человечек. На трассе: автобег по касательной дороги, горизонтальное ведение пальца — боковая позиция
    /// (выбор панели не разворачивает героя; намеренно увести за край — сойти вниз). Вниз — тормоз, ещё раз — разворот, вверх — прыжок.
    /// На земле и в помещении — виртуальный джойстик относительно камеры, отпустил — остановился. Тап по предмету — подойти и сделать.
    /// Удержание на герое — танец. В висе: тап — подтянуться, вверх — вылезти, вниз — отпустить.</summary>
    public sealed class Hero : MonoBehaviour
    {
        public const float RunSpeed = 6f, WalkSpeed = 2.6f, Gravity = 25f, JumpV = 8.6f;
        public HeroState state = HeroState.Move;
        public Rig rig; public CharacterController cc; public RunDirector dir;
        public float heading, speed, targetSpeed; public Vector3 vel;
        public bool running = true; public bool autorun = true;
        public bool Grounded { get; private set; }
        public bool OnTrack { get; private set; }
        public int dirSign = 1;              // 1 — вперёд по трассе, −1 — после разворота
        public float lateralTarget;          // желаемое боковое смещение от оси трассы
        public float drunk; public GameObject carried; public string carriedKind;
        public float lastFallHeight; public int falls; public float measuredSpeed;
        public System.Action<Hero> onLanded, onFell, onGotUp;

        float _busyT, _airTop, _coyote, _regrabBlock; Ledge _ledge; Vector3 _climbFrom, _climbTo;
        Interactable _approach; readonly List<Vector3> _path = new List<Vector3>(); float _stallT; Vector3 _stallPos; int _replans;
        System.Action _busyDone; float _staggerT; bool _staggerResist; Vector3 _lastPos; bool _wasOnTrack; HeroState _prevState;
        public Ledge CurrentLedge => _ledge;
        public bool InStaffZone => StaffZone.Any(transform.position);
        public Interactable ApproachTarget => _approach;

        public void Init(Look look, RunDirector d)
        {
            dir = d;
            cc = gameObject.AddComponent<CharacterController>();
            cc.radius = 0.35f; cc.height = 1.8f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.32f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;
            rig = RigBuilder.Build(look, transform, "HeroRig");
            _lastPos = transform.position;
        }

        public void Teleport(Vector3 p, float h)
        {
            cc.enabled = false; transform.position = p; cc.enabled = true; heading = h; vel = Vector3.zero; speed = 0;
            transform.rotation = Quaternion.Euler(0, heading, 0); _lastPos = p;
            if (dir != null) { dir.plan.Project(V.C(p), out float lat); lateralTarget = lat; }
        }

        public Vector3 Forward => Quaternion.Euler(0, heading, 0) * Vector3.forward;

        void Update()
        {
            if (dir == null || !dir.Active) return;
            var g = GestureInput.I; float dt = Time.deltaTime;
            _regrabBlock -= dt;
            switch (state)
            {
                case HeroState.Move: TickMove(g, dt); break;
                case HeroState.Approach: TickApproach(g, dt); break;
                case HeroState.Hang: TickHang(g); break;
                case HeroState.PullUp:
                    {
                        // кисти остаются на кромке, корпус поднимается, пока голова не покажется над краем
                        float lift = Mathf.Sin(Mathf.Clamp01(rig.anim.PoseTime / 0.7f) * Mathf.PI);
                        rig.model.localPosition = Vector3.up * 0.62f * lift;
                        if (rig.anim.PoseTime > 0.7f) { rig.model.localPosition = Vector3.zero; state = HeroState.Hang; rig.anim.Set(Pose.Hang); }
                    }
                    break;
                case HeroState.Climb:
                    {
                        float t = Mathf.Clamp01(rig.anim.PoseTime / 0.6f);
                        var p = Vector3.Lerp(_climbFrom, _climbTo, t); p.y = Mathf.Lerp(_climbFrom.y, _climbTo.y, Mathf.Sqrt(t));
                        SetPos(p);
                        if (t >= 1) { dir.OnClimbed(); _ledge = null; state = HeroState.Move; running = false; speed = 0; rig.anim.Set(Pose.Idle); SyncLateral(); }
                    }
                    break;
                case HeroState.Dance:
                    rig.anim.Set(Pose.Dance);
                    if (Mathf.Abs(g.DragX) > 3f) rig.anim.danceShift += g.DragX * 0.01f; // палец листает позы рук
                    if (g.Tap || g.SwipeUp || g.SwipeDown) { float t = rig.anim.PoseTime; state = HeroState.Move; running = false; rig.anim.Set(Pose.Idle); dir.OnDanceEnd(t); }
                    ApplyGravityOnly(dt);
                    break;
                case HeroState.Lie:
                    rig.anim.Set(Pose.Lie);
                    rig.model.localRotation = Quaternion.Slerp(rig.model.localRotation, Quaternion.Euler(88, 0, 0), dt * 10f);
                    if (g.Tap || g.SwipeUp) { state = HeroState.GetUp; rig.anim.Set(Pose.GetUp); }
                    ApplyGravityOnly(dt);
                    break;
                case HeroState.GetUp:
                    rig.model.localRotation = Quaternion.Slerp(rig.model.localRotation, Quaternion.identity, dt * 6f);
                    if (rig.anim.PoseTime > 0.9f) { rig.model.localRotation = Quaternion.identity; state = HeroState.Move; running = false; rig.anim.Set(Pose.Idle); onGotUp?.Invoke(this); }
                    break;
                case HeroState.Busy:
                    _busyT -= dt; ApplyGravityOnly(dt);
                    if (_busyT <= 0) { state = HeroState.Move; running = false; var cb = _busyDone; _busyDone = null; cb?.Invoke(); if (state == HeroState.Move) rig.anim.Set(Pose.Idle); }
                    break;
            }
            if (state != _prevState) { if (state != HeroState.Move && state != HeroState.Approach) dir.Log("Герой: " + _prevState + " → " + state); _prevState = state; }
            transform.rotation = Quaternion.Euler(0, heading, 0);
            var dp = transform.position - _lastPos; dp.y = 0; measuredSpeed = Mathf.Lerp(measuredSpeed, dp.magnitude / Mathf.Max(1e-4f, dt), 0.5f); _lastPos = transform.position;
            if (state == HeroState.Move || state == HeroState.Approach) rig.anim.speed01 = measuredSpeed / RunSpeed; // шаг привязан к фактическому смещению
        }

        void SetPos(Vector3 p) { cc.enabled = false; transform.position = p; cc.enabled = true; }
        void SyncLateral() { dir.plan.Project(V.C(transform.position), out float lat); lateralTarget = lat; }

        void ApplyGravityOnly(float dt)
        {
            vel.y -= Gravity * dt; var f = cc.Move(new Vector3(0, vel.y * dt, 0));
            if ((f & CollisionFlags.Below) != 0) vel.y = -1f;
        }

        void TickMove(GestureInput g, float dt)
        {
            // --- общий ввод
            if (g.Tap)
            {
                var it = PickInteractable(g.Pos);
                if (it != null) { StartApproach(it); return; }
                if (!running) running = true;
            }
            if (g.LongPress && NearHeroOnScreen(g.Pos) && Grounded) { state = HeroState.Dance; speed = 0; rig.anim.Set(Pose.Dance); dir.OnDanceStart(); return; }
            if (g.SwipeUp && (Grounded || _coyote > 0)) { vel.y = JumpV; Grounded = false; _coyote = 0; _airTop = transform.position.y; Sfx.Jump(); dir.OnJump(); }

            float trackHeading; bool onTrack = dir.OnMainTrack(transform.position, out trackHeading) || (!Grounded && _wasOnTrack && transform.position.y > dir.plan.Height - 0.5f);
            if (onTrack && !_wasOnTrack) { SyncLateral(); if (autorun) running = true; float dd = Mathf.DeltaAngle(heading, trackHeading); dirSign = Mathf.Abs(dd) > 100f ? -1 : 1; }
            _wasOnTrack = onTrack; OnTrack = onTrack;
            Vector3 horiz;
            if (onTrack)
            {
                // --- трасса: вперёд по касательной, палец двигает вбок
                if (g.SwipeDown)
                {
                    if (running && speed > 0.6f) running = false;
                    else if (!running && speed < 1.2f) { dirSign = -dirSign; dir.OnTurnAround(); }
                    else running = false;
                }
                float drag = g.DragX;
                if (Mathf.Abs(drag) > 0.01f) { lateralTarget += drag * 0.0075f * dirSign; if (!running && autorun && Mathf.Abs(drag) > 8f) running = true; }
                bool wantRun = autorun ? running : (g.Held && !g.Swiped && !NearHeroOnScreen(g.StartPos));
                if (!autorun) running = wantRun;
                float top = carried != null || drunk > 0 ? WalkSpeed + 1.2f : RunSpeed;
                targetSpeed = wantRun ? top : 0f;
                speed = Mathf.MoveTowards(speed, targetSpeed, (targetSpeed > speed ? 12f : 14f) * dt);
                dir.plan.Project(V.C(transform.position), out float lat);
                if (drunk > 0) lateralTarget += Mathf.Sin(Time.time * 2.3f) * 1.2f * dt;
                float latVel = Mathf.Clamp((lateralTarget - lat) * 6f, -5f, 5f);
                float runHeading = trackHeading + (dirSign < 0 ? 180f : 0f);
                var fwd = Quaternion.Euler(0, runHeading, 0) * Vector3.forward; var right = Quaternion.Euler(0, trackHeading, 0) * Vector3.right;
                horiz = fwd * speed + right * latVel;
                float lean = Mathf.Atan2(latVel * dirSign, Mathf.Max(1.5f, speed)) * Mathf.Rad2Deg;
                heading = Mathf.MoveTowardsAngle(heading, runHeading + (speed > 0.3f || Mathf.Abs(latVel) > 0.3f ? Mathf.Clamp(lean, -40f, 40f) : 0f), 540f * dt);
            }
            else
            {
                // --- земля и помещения: джойстик относительно камеры, отпустил — стоп
                var stick = g.Stick; float dead = 0.025f; float mag = stick.magnitude;
                Vector3 want = Vector3.zero;
                if (mag > dead && !g.Swiped)
                {
                    var cam = Camera.main.transform; var cf = cam.forward; cf.y = 0; cf.Normalize(); var cr = cam.right; cr.y = 0; cr.Normalize();
                    want = (cf * stick.y + cr * stick.x).normalized;
                    heading = Mathf.MoveTowardsAngle(heading, Quaternion.LookRotation(want).eulerAngles.y, 720f * dt);
                }
                float top = carried != null || drunk > 0 ? WalkSpeed + 1.2f : RunSpeed;
                targetSpeed = mag > dead ? Mathf.Lerp(WalkSpeed, top, Mathf.Clamp01((mag - dead) / 0.1f)) : 0f;
                speed = Mathf.MoveTowards(speed, targetSpeed, (targetSpeed > speed ? 14f : 20f) * dt);
                running = false;
                horiz = Forward * speed;
                if (drunk > 0) heading += Mathf.Sin(Time.time * 2.3f) * 40f * dt;
            }
            if (drunk > 0) { drunk -= dt; CheckCurb(g, dt); if (state != HeroState.Move) return; }

            vel.y -= Gravity * dt;
            var flags = cc.Move((horiz + Vector3.up * vel.y) * dt);
            bool wasGrounded = Grounded;
            Grounded = (flags & CollisionFlags.Below) != 0;
            if (Grounded)
            {
                if (!wasGrounded)
                {
                    float fall = _airTop - transform.position.y; lastFallHeight = fall;
                    if (fall > 2.2f) { rig.anim.Set(Pose.Land); speed *= 0.3f; Sfx.Thud(); }
                    onLanded?.Invoke(this);
                }
                vel.y = -2f; _coyote = 0.12f; _airTop = transform.position.y;
            }
            else
            {
                _coyote -= dt; _airTop = Mathf.Max(_airTop, transform.position.y);
                if (_regrabBlock <= 0 && TryGrab()) return;
                if (transform.position.y < -10f) Teleport(dir.RespawnPoint(), heading);
            }

            if (!Grounded) rig.anim.Set(vel.y > 0 ? Pose.Jump : Pose.Air);
            else if (rig.anim.pose == Pose.Land && rig.anim.PoseTime < 0.35f) { }
            else if (drunk > 0 && measuredSpeed > 0.3f) rig.anim.Set(Pose.Stagger);
            else if (carried != null) rig.anim.Set(Pose.Carry);
            else rig.anim.Set(measuredSpeed > 3.5f ? Pose.Run : measuredSpeed > 0.3f ? Pose.Walk : Pose.Idle);
        }

        void CheckCurb(GestureInput g, float dt)
        {
            if (!Grounded) return;
            foreach (var c in Curb.All)
            {
                if (c.Distance(transform.position) > 0.9f) continue;
                if (_staggerT <= 0) { _staggerT = 1.3f; _staggerResist = false; Speech.Say(transform, "Ой-ой-ой…", 1.2f, Speech.Prio.Action); }
            }
            if (_staggerT > 0)
            {
                _staggerT -= dt; speed = Mathf.Min(speed, 1.5f);
                if (g.Stick.magnitude > 0.05f || Mathf.Abs(g.DragX) > 3f || g.SwipeUp) _staggerResist = true;
                if (_staggerT <= 0)
                {
                    if (_staggerResist) { Speech.Say(transform, "Удержался!", 1.4f, Speech.Prio.Action); dir.Award("deed_curb", 3, transform.position); }
                    else Fall();
                }
            }
        }

        /// <summary>Упасть лицом вниз. Падение не открывает выход и не наказывает — просто встаёшь.</summary>
        public void Fall()
        {
            state = HeroState.Lie; speed = 0; running = false; falls++; Sfx.Thud();
            if (carried != null) dir.DropCarried(this);
            onFell?.Invoke(this);
        }

        bool TryGrab()
        {
            var p = transform.position;
            foreach (var l in Ledge.All)
            {
                var q = l.Closest(p); float dy = q.y - p.y;
                if (dy < 0.2f || dy > 2.35f) continue;
                var flat = p - q; flat.y = 0;
                float side = Vector3.Dot(flat, l.outward);
                if ((!l.bar && side < -0.15f) || flat.magnitude > 0.75f) continue;
                var mv = cc.velocity; mv.y = 0;
                if (!l.bar && Vector3.Dot(mv, -l.outward) < -0.5f) continue; // намеренный прыжок прочь от кромки — не перехватываем
                var hangPos = q + l.outward * (l.bar ? 0.0f : 0.33f) - Vector3.up * 2.05f;
                if (Physics.CheckCapsule(hangPos + Vector3.up * 0.4f, hangPos + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore) && !l.bar)
                {
                    // свободного места для виса нет — не прилипаем к стене
                    bool onlySelf = true; foreach (var col in Physics.OverlapCapsule(hangPos + Vector3.up * 0.4f, hangPos + Vector3.up * 1.5f, 0.25f, ~0, QueryTriggerInteraction.Ignore)) if (col != cc) { onlySelf = false; break; }
                    if (!onlySelf) continue;
                }
                Grab(l, q, hangPos); return true;
            }
            return false;
        }

        void Grab(Ledge l, Vector3 q, Vector3 hangPos)
        {
            _ledge = l; state = HeroState.Hang; speed = 0; vel = Vector3.zero;
            heading = Quaternion.LookRotation(-l.outward).eulerAngles.y;
            SetPos(hangPos);
            rig.anim.Set(Pose.Hang); dir.OnHang(l);
        }

        void TickHang(GestureInput g)
        {
            rig.anim.Set(Pose.Hang);
            if (g.Tap) { state = HeroState.PullUp; rig.anim.Set(Pose.PullUp); dir.OnPullUp(_ledge); }
            else if (g.SwipeUp && !_ledge.bar)
            {
                _climbFrom = transform.position; var top = _ledge.Closest(transform.position); _climbTo = top - _ledge.outward * 0.6f + Vector3.up * 0.05f;
                state = HeroState.Climb; rig.anim.Set(Pose.Climb);
            }
            else if (g.SwipeDown || (g.SwipeUp && _ledge.bar))
            {
                SetPos(transform.position + _ledge.outward * 0.25f); _regrabBlock = 0.6f; _ledge = null;
                state = HeroState.Move; vel = Vector3.zero; running = false; _airTop = transform.position.y; dir.OnLetGo();
            }
        }

        // --- взаимодействия
        public Interactable PickInteractable(Vector2 screen)
        {
            var cam = Camera.main; if (!cam) return null;
            Interactable best = null; float bestD = Screen.height * 0.09f;
            foreach (var it in Interactable.All)
            {
                if (!it.CanInteract(this)) continue;
                if ((it.Anchor - transform.position).sqrMagnitude > 16f * 16f) continue;
                var sp = cam.WorldToScreenPoint(it.Anchor); if (sp.z < 0.2f) continue;
                float d = Vector2.Distance(screen, new Vector2(sp.x, sp.y));
                if (d >= bestD) continue;
                if (!VisibleFromCamera(cam, it)) continue; // не нажимаем сквозь стены и пол
                bestD = d; best = it;
            }
            return best;
        }
        bool VisibleFromCamera(Camera cam, Interactable it)
        {
            var a = cam.transform.position; var b = it.Anchor; var d = b - a; float len = d.magnitude;
            foreach (var h in Physics.RaycastAll(a, d / len, len - 0.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider == cc) continue;
                if (h.collider.transform.IsChildOf(it.transform) || it.transform.IsChildOf(h.collider.transform)) continue;
                if ((h.point - b).sqrMagnitude < 0.8f * 0.8f) continue;
                return false;
            }
            return true;
        }
        public bool NearHeroOnScreen(Vector2 screen)
        {
            var cam = Camera.main; if (!cam) return false;
            var sp = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.0f);
            return sp.z > 0 && Vector2.Distance(screen, new Vector2(sp.x, sp.y)) < Screen.height * 0.12f;
        }

        public void StartApproach(Interactable it)
        {
            var target = it.ApproachPoint; var flat = target - transform.position; flat.y = 0;
            if (flat.magnitude <= it.reach + 0.2f && Mathf.Abs(target.y - transform.position.y) < 1.5f)
            { var look = it.Anchor - transform.position; look.y = 0; if (look.sqrMagnitude > 0.01f) heading = Quaternion.LookRotation(look).eulerAngles.y; it.Interact(this); return; }
            _approach = it; state = HeroState.Approach; _replans = 0; Plan();
        }
        void Plan()
        {
            _path.Clear();
            if (_approach.pathFn != null) _path.AddRange(_approach.pathFn(transform.position));
            _path.Add(_approach.ApproachPoint);
            _stallT = 0; _stallPos = transform.position;
        }
        void TickApproach(GestureInput g, float dt)
        {
            // любой явный ручной ввод отменяет автоподход
            if (_approach == null || !_approach.CanInteract(this) || g.SwipeDown || g.SwipeUp || g.Stick.magnitude > 0.06f || Mathf.Abs(g.DragX) > 5f)
            { _approach = null; state = HeroState.Move; running = false; speed = 0; return; }
            var wp = _path[0]; var flat = wp - transform.position; flat.y = 0;
            bool last = _path.Count == 1;
            if (last && flat.magnitude <= Mathf.Max(0.3f, _approach.reach * 0.6f))
            {
                var it = _approach; _approach = null; state = HeroState.Move; running = false; speed = 0;
                var look = it.Anchor - transform.position; look.y = 0; if (look.sqrMagnitude > 0.01f) heading = Quaternion.LookRotation(look).eulerAngles.y;
                it.Interact(this); return;
            }
            if (!last && flat.magnitude < 0.45f) { _path.RemoveAt(0); return; }
            heading = Mathf.MoveTowardsAngle(heading, Quaternion.LookRotation(flat.sqrMagnitude > 1e-4f ? flat : Forward).eulerAngles.y, 720f * dt);
            speed = Mathf.MoveTowards(speed, Mathf.Min(RunSpeed * 0.7f, 1.2f + flat.magnitude * 2.5f), 12f * dt);
            vel.y -= Gravity * dt; var f = cc.Move((Forward * speed + Vector3.up * vel.y) * dt); if ((f & CollisionFlags.Below) != 0) vel.y = -2f;
            rig.anim.Set(carried != null ? Pose.Carry : (measuredSpeed > 3.5f ? Pose.Run : Pose.Walk));
            // нет прогресса ~0.5 с — пересчитать путь, потом вернуть управление
            _stallT += dt;
            if (_stallT > 0.5f)
            {
                if ((transform.position - _stallPos).magnitude < 0.12f) { if (_replans++ < 1) Plan(); else { _approach = null; state = HeroState.Move; speed = 0; Speech.Say(transform, "Не пройти. Попробуй сам.", 1.4f, Speech.Prio.Action); return; } }
                _stallT = 0; _stallPos = transform.position;
            }
        }

        public void DoBusy(Pose pose, float seconds, System.Action done = null)
        {
            state = HeroState.Busy; _busyT = seconds; _busyDone = done; speed = 0; rig.anim.Set(pose);
        }

        public void Carry(GameObject item, string kind)
        {
            carried = item; carriedKind = kind;
            if (item) { item.transform.SetParent(rig.handR, false); item.transform.localPosition = kind == "parcel" ? new Vector3(-0.25f, -0.05f, 0.25f) : new Vector3(0, -0.06f, 0.12f); item.transform.localRotation = Quaternion.identity; }
        }
        public GameObject ReleaseCarried() { var c = carried; carried = null; carriedKind = null; if (c) c.transform.SetParent(null, true); return c; }
    }
}
