using UnityEngine;

namespace Mamalyga.Game
{
    public enum Pose { Idle, Walk, Run, Jump, Air, Lie, GetUp, Hang, PullUp, Climb, Dance, Drink, Throw, Stagger, Tuck, Open, Scan, Carry, Sit, Wave, Land, Pump, CoverEars, EyesShut, Phone, Knit, TurnAway, Shrug, HugL, HugR }

    /// <summary>Процедурные «стандартные» анимации на общем скелете. Углы — в градусах, «вперёд» положительно.</summary>
    public sealed class ProcAnimator : MonoBehaviour
    {
        struct P
        {
            public float lsx, lsz, le, rsx, rsz, re, lh, lk, rh, rk, spine, spineZ, head, headZ, hipsY;
        }

        /// <summary>false — скелет ведёт модель из ассетов (CharModel), здесь остаются только позы и их время.</summary>
        public bool drive = true;
        Rig _r; public Pose pose = Pose.Idle; public float speed01 = 1f; public float timeScale = 1f; public float danceShift;
        float _phase, _t, _poseTime; Pose _last; P _cur;
        public float PoseTime => _poseTime;
        public int DanceIndex { get; private set; }
        const float BaseHipsY = 0.95f;

        public void Init(Rig r) { _r = r; _phase = Random.value * 6f; }
        public void Set(Pose p) { if (p != pose) { pose = p; _poseTime = 0; } }

        void LateUpdate()
        {
            if (_r == null) return;
            float dt = Time.deltaTime * timeScale; _t += dt; _poseTime += dt;
            float cadence = pose == Pose.Run ? 2.6f : pose == Pose.Walk ? 1.6f : 1f;
            _phase += dt * cadence * Mathf.PI * 2f * Mathf.Lerp(0.6f, 1.2f, speed01);
            var target = Eval(pose);
            float k = 1f - Mathf.Exp(-dt * (pose == Pose.Run || pose == Pose.Walk ? 30f : 14f));
            _cur = Lerp(_cur, target, k);
            if (drive) Apply(_cur);
        }

        P Eval(Pose p)
        {
            var o = new P(); float s = Mathf.Sin(_phase), c = Mathf.Cos(_phase);
            o.le = 15; o.re = 15; o.lsz = 8; o.rsz = 8;
            switch (p)
            {
                case Pose.Idle: o.spine = 2 + Mathf.Sin(_t * 2f) * 1.5f; o.le = o.re = 12; o.hipsY = Mathf.Sin(_t * 2f) * 0.005f; break;
                case Pose.Walk:
                    o.lh = 25 * s; o.rh = -25 * s; o.lk = 25 * Mathf.Max(0, -s) + 5; o.rk = 25 * Mathf.Max(0, s) + 5;
                    o.lsx = -20 * s; o.rsx = 20 * s; o.le = o.re = 20; o.hipsY = 0.02f * Mathf.Abs(c); o.spine = 4; break;
                case Pose.Run:
                    o.lh = 48 * s; o.rh = -48 * s; o.lk = 15 + 70 * Mathf.Max(0, -s); o.rk = 15 + 70 * Mathf.Max(0, s);
                    o.lsx = -45 * s; o.rsx = 45 * s; o.le = o.re = 85; o.hipsY = 0.05f * Mathf.Abs(c) - 0.03f; o.spine = 12; o.head = -6; break;
                case Pose.Jump: o.lsx = 150; o.rsx = 150; o.le = o.re = 20; o.lh = 70; o.lk = 90; o.rh = 10; o.rk = 40; o.spine = 5; break;
                case Pose.Air: o.lsz = 70; o.rsz = 70; o.lsx = 30; o.rsx = 30; o.le = o.re = 30; o.lh = 25; o.rh = -15; o.lk = 30; o.rk = 50; break;
                case Pose.Lie: o.lsz = 80; o.rsz = 80; o.lsx = 20; o.rsx = 20; o.le = o.re = 10; o.lh = 5; o.rh = -5; o.lk = 5; o.rk = 10; break;
                case Pose.GetUp: { float g = Mathf.Clamp01(_poseTime / 0.9f); o.lh = Mathf.Lerp(90, 0, g); o.rh = Mathf.Lerp(90, 0, g); o.lk = o.rk = Mathf.Lerp(110, 5, g); o.spine = Mathf.Lerp(50, 4, g); o.hipsY = Mathf.Lerp(-0.45f, 0, g); o.lsx = o.rsx = Mathf.Lerp(60, 0, g); } break;
                case Pose.Hang: o.lsx = 172; o.rsx = 172; o.lsz = 12; o.rsz = 12; o.le = o.re = 8; o.lh = 8 * Mathf.Sin(_t * 2); o.rh = -8 * Mathf.Sin(_t * 2); o.lk = 15; o.rk = 20; break;
                case Pose.PullUp: { float g = Mathf.Sin(Mathf.Clamp01(_poseTime / 0.7f) * Mathf.PI); o.lsx = o.rsx = 172 - 30 * g; o.le = o.re = 8 + 120 * g; o.lsz = o.rsz = 12 + 20 * g; o.lh = 60 * g; o.lk = 90 * g; o.rk = 20; o.head = -10 * g; } break;
                case Pose.Climb: { float g = Mathf.Clamp01(_poseTime / 0.6f); o.lsx = o.rsx = Mathf.Lerp(170, 40, g); o.le = o.re = Mathf.Lerp(60, 20, g); o.lh = Mathf.Lerp(80, 0, g); o.lk = Mathf.Lerp(100, 5, g); o.rh = 20; o.spine = Mathf.Lerp(30, 5, g); } break;
                case Pose.Dance: Dance(ref o); break;
                case Pose.Drink: o.rsx = 140; o.re = 140; o.rsz = 10; o.head = -22; o.spine = -6; o.lsz = 15; break;
                case Pose.Throw: { float g = Mathf.Clamp01(_poseTime / 0.35f); o.rsx = Mathf.Lerp(180, 70, g); o.re = Mathf.Lerp(80, 5, g); o.spine = Mathf.Lerp(-10, 15, g); o.lh = 20; o.rh = -20; } break;
                case Pose.Stagger: o.spineZ = Mathf.Sin(_t * 3.1f) * 14; o.spine = 8 + Mathf.Sin(_t * 1.7f) * 8; o.lsz = 45 + Mathf.Sin(_t * 2.3f) * 15; o.rsz = 45 - Mathf.Sin(_t * 2.3f) * 15; o.lh = 20 * s; o.rh = -20 * s; o.lk = o.rk = 15; o.head = Mathf.Sin(_t * 2.6f) * 12; o.headZ = Mathf.Sin(_t * 1.9f) * 18; break;
                case Pose.Tuck: o.lh = o.rh = 120; o.lk = o.rk = 140; o.lsx = o.rsx = 70; o.le = o.re = 110; o.lsz = o.rsz = -10; o.spine = 35; o.head = 25; o.hipsY = 0.2f; break;
                case Pose.Open: o.lsx = o.rsx = 160; o.lsz = o.rsz = 25; o.le = o.re = 5; o.lh = 10; o.rh = -10; o.lk = o.rk = 10; o.spine = -5; break;
                case Pose.Scan: o.rsx = 80; o.re = 30; o.lsx = 30; o.le = 60; o.head = 8; break;
                case Pose.Carry: o.lsx = o.rsx = 65; o.le = o.re = 45; o.lsz = o.rsz = 0; o.lh = 22 * s; o.rh = -22 * s; o.lk = 20 * Mathf.Max(0, -s) + 5; o.rk = 20 * Mathf.Max(0, s) + 5; break;
                case Pose.Sit: o.lh = o.rh = 88; o.lk = o.rk = 90; o.hipsY = -0.43f; o.lsx = o.rsx = 30; o.le = o.re = 50; break;
                case Pose.Wave: o.rsz = 150 + Mathf.Sin(_t * 10) * 18; o.re = 30; o.lsz = 10; break;
                case Pose.Land: { float g = Mathf.Clamp01(_poseTime / 0.35f); float d = Mathf.Sin(g * Mathf.PI); o.lh = o.rh = 60 * d; o.lk = o.rk = 100 * d; o.hipsY = -0.33f * d; o.spine = 25 * d; o.lsx = o.rsx = 40 * d; } break;
                case Pose.Pump: { float g = Mathf.Abs(Mathf.Sin(_t * 4f)); o.lsx = o.rsx = 60 + 40 * g; o.le = o.re = 90 - 60 * g; o.spine = 30 * g; o.lk = o.rk = 40 * g; o.lh = o.rh = 30 * g; o.hipsY = -0.12f * g; } break;
                case Pose.CoverEars: o.lsx = o.rsx = 80; o.lsz = o.rsz = 75; o.le = o.re = 150; o.head = 10; break;
                case Pose.EyesShut: o.lsx = o.rsx = 110; o.le = o.re = 140; o.lsz = o.rsz = 15; o.head = 15; o.spine = 10; break;
                case Pose.Phone: o.lsx = 120; o.le = 150; o.lsz = 25; o.rsx = 100; o.re = 140; o.rsz = -10; o.headZ = 10; o.lh = 30 * s; o.rh = -30 * s; o.lk = 30; o.rk = 30; break;
                case Pose.Knit: o.lsx = o.rsx = 50; o.le = o.re = 70 + Mathf.Sin(_t * 9) * 12; o.lsz = o.rsz = -12; o.head = 18; break;
                case Pose.TurnAway: o.lsx = o.rsx = 15; o.le = o.re = 10; o.head = 0; break;
                case Pose.HugL: o.rsz = 105; o.re = 70; o.rsx = 20; o.lsz = 25; o.le = 60; o.lh = 4; o.rh = -4; o.spineZ = -6; break; // правая рука на плече соседа справа
                case Pose.HugR: o.lsz = 105; o.le = 70; o.lsx = 20; o.rsz = 25; o.re = 60; o.lh = -4; o.rh = 4; o.spineZ = 6; break;
                case Pose.Shrug: o.lsz = o.rsz = 30; o.le = o.re = 90; o.lsx = o.rsx = 30; o.hipsY = 0.03f; o.headZ = 8; break;
            }
            return o;
        }

        /// <summary>Девять поз танца по кадрам 32–40 исходного видео.</summary>
        void Dance(ref P o)
        {
            int i = (((int)(_poseTime / 0.85f) + Mathf.FloorToInt(danceShift)) % 9 + 9) % 9; DanceIndex = i;
            o.lsz = o.rsz = 8; o.lh = o.rh = 0;
            float bob = Mathf.Sin(_poseTime * Mathf.PI * 2f / 0.85f) * 0.02f; o.hipsY = bob;
            switch (i)
            {
                case 0: o.rsx = 60; o.re = 140; o.rsz = -5; o.lsz = 35; o.le = 90; o.head = 5; break;        // рука у подбородка
                case 1: o.rsz = 50; o.re = 100; o.lsz = 50; o.le = 100; o.spineZ = 6; break;               // локоть отведён, кисть у бедра
                case 2: o.lsz = 88; o.rsz = 88; o.le = o.re = 8; break;                                     // руки в стороны
                case 3: o.lsx = o.rsx = 100; o.le = o.re = 110; o.lsz = o.rsz = 20; break;                 // ладони перед лицом
                case 4: o.lsz = o.rsz = 40; o.le = o.re = 150; o.headZ = 18; break;                         // наклон головы, руки у плеч
                case 5: o.lsx = o.rsx = 70; o.le = o.re = 115; o.lsz = o.rsz = -35; break;                 // руки скрещены
                case 6: o.lsx = o.rsx = 160; o.lsz = o.rsz = 60; o.le = o.re = 150; o.head = -6; break;    // руки за головой
                case 7: o.rsx = 112; o.re = 135; o.rsz = -10; o.lsz = 12; o.head = 8; break;                // ладонь на лице
                default: o.lsz = o.rsz = 30; o.le = o.re = 90; o.lsx = o.rsx = 30; o.hipsY = 0.04f; break;  // ладони вверх, плечи подняты
            }
        }

        static P Lerp(P a, P b, float t)
        {
            float L(float x, float y) => x + (y - x) * t;
            return new P
            {
                lsx = L(a.lsx, b.lsx), lsz = L(a.lsz, b.lsz), le = L(a.le, b.le), rsx = L(a.rsx, b.rsx), rsz = L(a.rsz, b.rsz), re = L(a.re, b.re),
                lh = L(a.lh, b.lh), lk = L(a.lk, b.lk), rh = L(a.rh, b.rh), rk = L(a.rk, b.rk), spine = L(a.spine, b.spine), spineZ = L(a.spineZ, b.spineZ),
                head = L(a.head, b.head), headZ = L(a.headZ, b.headZ), hipsY = L(a.hipsY, b.hipsY)
            };
        }

        void Apply(P p)
        {
            _r.shoulderL.localRotation = Quaternion.Euler(-p.lsx, 0, -p.lsz);
            _r.shoulderR.localRotation = Quaternion.Euler(-p.rsx, 0, p.rsz);
            _r.elbowL.localRotation = Quaternion.Euler(-p.le, 0, 0);
            _r.elbowR.localRotation = Quaternion.Euler(-p.re, 0, 0);
            _r.hipL.localRotation = Quaternion.Euler(-p.lh, 0, 0);
            _r.hipR.localRotation = Quaternion.Euler(-p.rh, 0, 0);
            _r.kneeL.localRotation = Quaternion.Euler(p.lk, 0, 0);
            _r.kneeR.localRotation = Quaternion.Euler(p.rk, 0, 0);
            _r.spine.localRotation = Quaternion.Euler(p.spine, 0, p.spineZ);
            _r.head.localRotation = Quaternion.Euler(p.head, 0, p.headZ);
            _r.hips.localPosition = new Vector3(0, BaseHipsY + p.hipsY, 0);
        }
    }
}
