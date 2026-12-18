using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public enum HeroState { Move, Hang, PullUp, Climb, Dance, Lie, GetUp, Busy, Approach, Cannon, Flight, Done, Frozen }

    /// <summary>Синий человечек. Управление одним пальцем: автобег, ведение — направление, вниз — тормоз/разворот, вверх — прыжок,
    /// тап по предмету — действие, удержание на герое — танец. В висе: тап — подтягивание, вверх — подъём, вниз — отпустить.</summary>
    public sealed class Hero : MonoBehaviour
    {
        public const float RunSpeed = 6f, WalkSpeed = 2.6f, Gravity = 25f, JumpV = 8.6f;
        public HeroState state = HeroState.Move;
        public Rig rig; public CharacterController cc; public RunDirector dir;
        public float heading, speed, targetSpeed; public Vector3 vel;
        public bool running = true;          // автобег «включён» в данный момент (не остановлен)
        public bool autorun = true;
        public bool Grounded { get; private set; }
        public float drunk;                   // секунды опьянения
        public GameObject carried; public string carriedKind;
        public float lastFallHeight; public int falls;
        public System.Action<Hero> onLanded, onFell, onGotUp;

        float _busyT, _airTop, _coyote, _regrabBlock, _turnTarget; bool _turning; Ledge _ledge; Vector3 _climbFrom, _climbTo;
        Interactable _approach; System.Action _busyDone; float _staggerT; bool _staggerResist;
        public Ledge CurrentLedge => _ledge;
        public bool InStaffZone => StaffZone.Any(transform.position);

        public void Init(Look look, RunDirector d)
        {
            dir = d;
            cc = gameObject.AddComponent<CharacterController>();
            cc.radius = 0.35f; cc.height = 1.8f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.32f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;
            rig = RigBuilder.Build(look, transform, "HeroRig");
        }

        public void Teleport(Vector3 p, float h)
        {
            cc.enabled = false; transform.position = p; cc.enabled = true; heading = h; vel = Vector3.zero; speed = 0;
            transform.rotation = Quaternion.Euler(0, heading, 0);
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
                    if (rig.anim.PoseTime > 0.7f) { state = HeroState.Hang; rig.anim.Set(Pose.Hang); }
                    break;
                case HeroState.Climb:
                    {
                        float t = Mathf.Clamp01(rig.anim.PoseTime / 0.6f);
                        var p = Vector3.Lerp(_climbFrom, _climbTo, t); p.y = Mathf.Lerp(_climbFrom.y, _climbTo.y, Mathf.Sqrt(t));
                        SetPos(p);
                        if (t >= 1) { dir.OnClimbed(); _ledge = null; state = HeroState.Move; running = false; speed = 0; rig.anim.Set(Pose.Idle); }
                    }
                    break;
                case HeroState.Dance:
                    rig.anim.Set(Pose.Dance);
                    if (g.Tap || g.SwipeUp || g.SwipeDown || Mathf.Abs(g.DragX) > 4f) { state = HeroState.Move; running = false; rig.anim.Set(Pose.Idle); dir.OnDanceEnd(); }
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
            transform.rotation = Quaternion.Euler(0, heading, 0);
        }

        void SetPos(Vector3 p) { cc.enabled = false; transform.position = p; cc.enabled = true; }

        void ApplyGravityOnly(float dt)
        {
            vel.y -= Gravity * dt; var f = cc.Move(new Vector3(0, vel.y * dt, 0));
            if ((f & CollisionFlags.Below) != 0) vel.y = -1f;
        }

        void TickMove(GestureInput g, float dt)
        {
            // --- ввод
            if (g.Tap)
            {
                var it = PickInteractable(g.Pos);
                if (it != null) { StartApproach(it); return; }
                if (!running) { running = true; _turning = false; }
            }
            if (g.LongPress && NearHeroOnScreen(g.Pos) && Grounded) { state = HeroState.Dance; speed = 0; rig.anim.Set(Pose.Dance); dir.OnDanceStart(); return; }
            if (g.SwipeUp && (Grounded || _coyote > 0)) { vel.y = JumpV; Grounded = false; _coyote = 0; _airTop = transform.position.y; Sfx.Jump(); dir.OnJump(); }
            if (g.SwipeDown)
            {
                if (running && speed > 0.6f) running = false;
                else if (!running && speed < 1.2f) { _turnTarget = heading + 180f; _turning = true; dir.OnTurnAround(); }
                else running = false;
            }
            float drag = g.DragX;
            if (Mathf.Abs(drag) > 0.01f) { heading += drag * 0.3f; _turning = false; if (!running && autorun && Mathf.Abs(drag) > 6f) running = true; }
            if (_turning) { heading = Mathf.MoveTowardsAngle(heading, _turnTarget, 540f * dt); if (Mathf.Abs(Mathf.DeltaAngle(heading, _turnTarget)) < 1f) _turning = false; }

            // --- скорость
            bool wantRun = autorun ? running : (g.Held && !g.Swiped && !NearHeroOnScreen(g.StartPos));
            if (!autorun) running = wantRun;
            float top = carried != null || drunk > 0 ? WalkSpeed + 1.2f : RunSpeed;
            targetSpeed = wantRun ? top : 0f;
            speed = Mathf.MoveTowards(speed, targetSpeed, (targetSpeed > speed ? 12f : 14f) * dt);

            // помощь в рулении: без пальца мягко держим направление трассы, если герой на ней и почти по курсу
            if (!g.Held && running && dir.OnMainTrack(transform.position, out float trackHeading) && !_turning && drunk <= 0)
            {
                float diff = Mathf.DeltaAngle(heading, trackHeading);
                if (Mathf.Abs(diff) < 50f) heading = Mathf.MoveTowardsAngle(heading, trackHeading, 28f * dt);
                else if (Mathf.Abs(diff) > 130f && Mathf.Abs(diff) < 180f) { /* бежит назад сознательно — не мешаем */ }
            }
            // опьянение: синусоидальное виляние
            if (drunk > 0)
            {
                drunk -= dt; heading += Mathf.Sin(Time.time * 2.3f) * 40f * dt;
                CheckCurb(g, dt);
                if (state != HeroState.Move) return;
            }

            // --- движение
            var horiz = Forward * speed;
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
            }

            // --- поза
            if (!Grounded) rig.anim.Set(vel.y > 0 ? Pose.Jump : Pose.Air);
            else if (rig.anim.pose == Pose.Land && rig.anim.PoseTime < 0.35f) { }
            else if (drunk > 0 && speed > 0.3f) rig.anim.Set(Pose.Stagger);
            else if (carried != null) rig.anim.Set(speed > 0.3f ? Pose.Carry : Pose.Carry);
            else rig.anim.Set(speed > 3.5f ? Pose.Run : speed > 0.3f ? Pose.Walk : Pose.Idle);
            rig.anim.speed01 = speed / RunSpeed;
        }

        void CheckCurb(GestureInput g, float dt)
        {
            if (!Grounded) return;
            foreach (var c in Curb.All)
            {
                if (c.Distance(transform.position) > 0.9f) continue;
                if (_staggerT <= 0) { _staggerT = 1.3f; _staggerResist = false; Speech.Say(transform, "Ой-ой-ой…", 1.2f); }
            }
            if (_staggerT > 0)
            {
                _staggerT -= dt; speed = Mathf.Min(speed, 1.5f);
                if (Mathf.Abs(g.DragX) > 3f || g.SwipeUp) _staggerResist = true;
                if (_staggerT <= 0)
                {
                    if (_staggerResist) { Speech.Say(transform, "Удержался!", 1.4f); dir.Award("deed_curb", 3, transform.position); }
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
                if (!l.bar && Vector3.Dot(Forward * speed, -l.outward) < -0.5f) continue;
                Grab(l, q); return true;
            }
            return false;
        }

        void Grab(Ledge l, Vector3 q)
        {
            _ledge = l; state = HeroState.Hang; speed = 0; vel = Vector3.zero;
            heading = Quaternion.LookRotation(-l.outward).eulerAngles.y;
            SetPos(q + l.outward * (l.bar ? 0.0f : 0.33f) - Vector3.up * 2.05f);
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
                if (d < bestD) { bestD = d; best = it; }
            }
            return best;
        }
        bool NearHeroOnScreen(Vector2 screen)
        {
            var cam = Camera.main; if (!cam) return false;
            var sp = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.0f);
            return sp.z > 0 && Vector2.Distance(screen, new Vector2(sp.x, sp.y)) < Screen.height * 0.12f;
        }

        void StartApproach(Interactable it)
        {
            var flat = it.ApproachPoint - transform.position; flat.y = 0;
            if (flat.magnitude <= it.reach + 0.2f) { heading = Quaternion.LookRotation(flat.sqrMagnitude > 0.01f ? flat : Forward).eulerAngles.y; it.Interact(this); return; }
            _approach = it; state = HeroState.Approach;
        }
        void TickApproach(GestureInput g, float dt)
        {
            if (_approach == null || !_approach.CanInteract(this) || g.SwipeDown || g.SwipeUp || Mathf.Abs(g.DragX) > 5f) { _approach = null; state = HeroState.Move; running = false; return; }
            var flat = _approach.ApproachPoint - transform.position; flat.y = 0;
            if (flat.magnitude <= _approach.reach) { var it = _approach; _approach = null; state = HeroState.Move; running = false; speed = 0; it.Interact(this); return; }
            heading = Mathf.MoveTowardsAngle(heading, Quaternion.LookRotation(flat).eulerAngles.y, 720f * dt);
            speed = Mathf.MoveTowards(speed, RunSpeed * 0.75f, 12f * dt);
            vel.y -= Gravity * dt; var f = cc.Move((Forward * speed + Vector3.up * vel.y) * dt); if ((f & CollisionFlags.Below) != 0) vel.y = -2f;
            rig.anim.Set(carried != null ? Pose.Carry : Pose.Run); rig.anim.speed01 = speed / RunSpeed;
        }

        /// <summary>Короткое действие с анимацией (выпить, сканировать). По завершении — колбэк.</summary>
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
