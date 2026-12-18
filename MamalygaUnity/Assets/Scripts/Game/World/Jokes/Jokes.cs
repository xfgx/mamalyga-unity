using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public static class JokeFactory
    {
        public static JokeBase Create(JokeSlot s, RunDirector d)
        {
            // фоновые шутки не ставим поверх веток
            foreach (var b in d.plan.Branches)
                if (s.place == JokePlace.Background && Vector3.Distance(V.U(b.origin), V.U(s.pos)) < 16f)
                { s.side = -s.side; var p = V.U(d.plan.PointAt(s.d)) + Quaternion.Euler(0, s.heading, 0) * Vector3.right * (s.side * 13f); p.y = 0; s.pos = V.C(p); }
            var go = new GameObject("Joke_" + s.jokeId); go.transform.SetParent(d.world, false);
            JokeBase j;
            switch (s.jokeId)
            {
                case "pigeon_bench": j = go.AddComponent<JPigeonBench>(); break;
                case "duck_driver": j = go.AddComponent<JDuckDriver>(); break;
                case "shadow_painter": j = go.AddComponent<JShadowPainter>(); break;
                case "cursor": j = go.AddComponent<JCursor>(); break;
                case "granny_chair": j = go.AddComponent<JGranny>(); break;
                case "traffic_apples": j = go.AddComponent<JTrafficApples>(); break;
                case "route_leash": j = go.AddComponent<JRouteLeash>(); break;
                case "angry_door": j = go.AddComponent<JAngryDoor>(); break;
                case "mannequin": j = go.AddComponent<JMannequin>(); break;
                case "elevator": j = go.AddComponent<JElevator>(); break;
                case "lone_leg": j = go.AddComponent<JLoneLeg>(); break;
                case "circle_guard": j = go.AddComponent<JCircleGuard>(); break;
                case "fish_roof": j = go.AddComponent<JFishRoof>(); break;
                case "end_credit": j = go.AddComponent<JEndCredit>(); break;
                case "phone_pigeon": j = go.AddComponent<JPhonePigeon>(); break;
                case "president_greet": j = go.AddComponent<JPresident>(); break;
                case "fridge_running": j = go.AddComponent<JFridge>(); break;
                case "umbrella_cloud": j = go.AddComponent<JUmbrellaCloud>(); break;
                case "parking_cat": j = go.AddComponent<JParkingCat>(); break;
                case "queue_wall": j = go.AddComponent<JQueueWall>(); break;
                case "billboard_self": j = go.AddComponent<JBillboard>(); break;
                case "snowman_beach": j = go.AddComponent<JSnowman>(); break;
                case "walking_house": j = go.AddComponent<JWalkingHouse>(); break;
                case "karaoke_hydrant": j = go.AddComponent<JHydrant>(); break;
                case "bench_press": j = go.AddComponent<JBenchPress>(); break;
                case "pothole_pool": j = go.AddComponent<JPothole>(); break;
                case "wifi_grandpa": j = go.AddComponent<JWifiGrandpa>(); break;
                case "sign_spinner": j = go.AddComponent<JSignSpinner>(); break;
                case "balcony_choir": j = go.AddComponent<JChoir>(); break;
                case "road_sign_tired": j = go.AddComponent<JTiredSign>(); break;
                case "cloud_rent": j = go.AddComponent<JCloudRent>(); break;
                default: Object.Destroy(go); return null;
            }
            j.Setup(d, s);
            return j;
        }

        public static void CreatePanicReceipt(RunDirector d)
        {
            var go = new GameObject("PanicReceipt"); go.transform.SetParent(d.world, false);
            go.AddComponent<JPanicReceipt>().Init(d);
        }
    }

    // ———————————————————————————————— шутки у края трассы

    sealed class JPigeonBench : JokeBase
    {
        Rig _pigeon; bool _fed; Rig[] _men = new Rig[3];
        protected override void Build()
        {
            var bench = Part(Shape.Box, 0xC8A070u, L(1.2f, 0.5f, 0), new Vector3(0.6f, 0.1f, 2.2f), FaceTrack * Quaternion.Euler(0, 90, 0));
            bench.transform.rotation = Quaternion.LookRotation(F); bench.transform.localScale = new Vector3(0.6f, 0.1f, 2.2f);
            _pigeon = Npc("muscle_pigeon", L(1.3f, 0, 0.4f), FaceTrack, Pose.Sit);
            for (int i = 0; i < 3; i++) _men[i] = Npc(new Look { head = HeadKind.Bald, body = BodyKind.Suit, prop = PropKind.Briefcase, a = Mats.Hex(0xE6B894u), b = Mats.Hex(0x2A2A3Au) }, L(0.2f, 0, -0.8f + i * 0.6f), FaceTrack, Pose.Idle, 0.28f);
            Act(bench, h => h.DoBusy(Pose.Sit, 2.2f, () =>
            {
                if (_fed) return; _fed = true; Speech.Say(_pigeon.transform, "Ты тоже маленький.", 2.4f); _pigeon.anim.Set(Pose.Wave);
                dir.run.Flag("pigeon_fed"); dir.Award("deed_pigeon", 1, _pigeon.transform.position);
            }), 1.6f, 0.6f);
        }
        void Update()
        {
            foreach (var m in _men) if (m) { m.transform.position += Quaternion.Euler(0, Time.time * 40f, 0) * Vector3.forward * Time.deltaTime * 0.1f; m.anim.Set(Pose.Walk); }
            if (!_fed && StillNear(_pigeon.transform.position, 2.6f) > 1.2f) { _fed = true; Speech.Say(_pigeon.transform, "Ты тоже маленький.", 2.4f); dir.run.Flag("pigeon_fed"); dir.Award("deed_pigeon", 1, _pigeon.transform.position); }
        }
    }

    sealed class JDuckDriver : JokeBase
    {
        Transform[] _ducks = new Transform[5]; Rig _driver; bool _called; Transform _out; float _t;
        protected override void Build()
        {
            Part(Shape.Disc, 0x7AB8E8u, L(1.2f, 0.02f, 0), new Vector3(3f, 1f, 3.6f));
            _driver = Npc(new Look { head = HeadKind.Helmet, body = BodyKind.Vest, prop = PropKind.None, a = Mats.Hex(0x2A4A8Au), b = Mats.Hex(0x3A6FB0u) }, L(-0.6f, 0, -1.6f), Away, Pose.Idle);
            Part(Shape.Cyl, 0x202020u, L(-0.2f, 1.1f, -1.6f), new Vector3(0.5f, 0.05f, 0.5f), Quaternion.LookRotation(Out) * Quaternion.Euler(60, 0, 0));
            Label("Маршрут Т-12: Лужа — Лужа", L(1.2f, 2.6f, 0), 0.26f);
            for (int i = 0; i < 5; i++)
            {
                var d = new GameObject("Duck").transform; d.SetParent(transform, false);
                MeshKit.Part(d, Shape.Sphere, i == 0 ? 0xF0F0F0u : 0xF0D040u, new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.22f, 0.4f));
                MeshKit.Part(d, Shape.Sphere, i == 0 ? 0xF0F0F0u : 0xF0D040u, new Vector3(0, 0.3f, 0.14f), new Vector3(0.16f, 0.16f, 0.16f));
                MeshKit.Part(d, Shape.Cone, 0xF08030u, new Vector3(0, 0.3f, 0.26f), new Vector3(0.06f, 0.1f, 0.06f), new Vector3(90, 0, 0));
                _ducks[i] = d;
            }
            Act(_driver.gameObject, h =>
            {
                if (_called) { Speech.Say(_driver.transform, "Следующая — конечная.", 1.6f); return; }
                _called = true; Speech.Say(h.transform, "На следующей!", 1.6f); _out = _ducks[1]; dir.run.Flag("duck_out");
            }, 2.2f, 1.2f);
        }
        void Update()
        {
            _t += Time.deltaTime;
            for (int i = 0; i < _ducks.Length; i++)
            {
                if (_ducks[i] == _out) continue;
                float a = _t * 0.8f + i * 0.6f; var p = L(1.2f + Mathf.Cos(a) * 0.9f, 0.02f, Mathf.Sin(a) * 1.1f);
                _ducks[i].position = p; _ducks[i].rotation = Quaternion.LookRotation(Out * -Mathf.Sin(a) + F * Mathf.Cos(a));
            }
            if (_out) { var target = L(-1.6f, 0, 1.8f); _out.position = Vector3.MoveTowards(_out.position, target, Time.deltaTime * 0.8f); var dd = target - _out.position; if (dd.sqrMagnitude > 0.001f) _out.rotation = Quaternion.LookRotation(dd); }
        }
    }

    sealed class JShadowPainter : JokeBase
    {
        Rig _painter; Transform _outline; float _progress; bool _started, _frozen;
        protected override void Build()
        {
            Part(Shape.Box, 0xE8EEF4u, L(1.6f, 0.9f, 1.2f), new Vector3(1.2f, 1.8f, 1.6f));
            Part(Shape.Box, 0x8A9AB0u, L(0.6f, 0.02f, 1.2f), new Vector3(1.4f, 0.02f, 1.8f));
            Part(Shape.Box, 0x6A7A90u, L(0.4f, 0.025f, 0.8f), new Vector3(0.9f, 0.02f, 1.0f));
            _painter = Npc(new Look { head = HeadKind.Helmet, body = BodyKind.Vest, prop = PropKind.Paddle, a = Mats.Hex(0xE0E0E0u), b = Mats.Hex(0xF08020u) }, L(0.2f, 0, -0.6f), FaceTrack, Pose.Pump);
            Label("Покраска теней", L(1.6f, 2.3f, 1.2f), 0.26f);
        }
        void Update()
        {
            if (_frozen || Hero == null) return;
            float still = StillNear(_painter.transform.position, 3.2f);
            if (!_started && still > 1.2f)
            {
                _started = true; Speech.Say(_painter.transform, "Стой ровно. Обвожу.", 1.8f);
                _outline = new GameObject("HeroShadow").transform; _outline.SetParent(transform, false);
                _outline.position = Hero.transform.position + Vector3.up * 0.03f; _outline.rotation = Quaternion.Euler(0, Hero.heading, 0);
            }
            if (_started && _outline)
            {
                _painter.transform.position = Vector3.MoveTowards(_painter.transform.position, _outline.position + Out * 0.8f, Time.deltaTime);
                if (HeroDist(_outline.position) < 0.6f) _progress += Time.deltaTime / 3f; else { _frozen = true; Speech.Say(_painter.transform, "Ну вот. Одни ноги.", 1.8f); dir.run.Flag("shadow_legs"); }
                int parts = Mathf.FloorToInt(_progress * 4f);
                while (_outline.childCount < Mathf.Min(4, parts))
                {
                    int k = _outline.childCount;
                    if (k == 0) { MeshKit.Part(_outline, Shape.Box, 0x3A4458u, new Vector3(-0.12f, 0, -0.45f), new Vector3(0.14f, 0.01f, 0.9f)); }
                    else if (k == 1) MeshKit.Part(_outline, Shape.Box, 0x3A4458u, new Vector3(0.12f, 0, -0.45f), new Vector3(0.14f, 0.01f, 0.9f));
                    else if (k == 2) MeshKit.Part(_outline, Shape.Box, 0x3A4458u, new Vector3(0, 0, -1.25f), new Vector3(0.45f, 0.01f, 0.75f));
                    else MeshKit.Part(_outline, Shape.Sphere, 0x3A4458u, new Vector3(0, 0, -1.85f), new Vector3(0.5f, 0.01f, 0.5f));
                }
                if (_progress >= 1f) { _frozen = true; Speech.Say(_painter.transform, "Готово. Тень как новая.", 1.8f); dir.Award("deed_shadow", 1, _painter.transform.position); }
            }
        }
    }

    sealed class JGranny : JokeBase
    {
        Rig _g; bool _go; float _d;
        protected override void Build() { _g = Npc("granny_chair", L(-2.2f, 0, -30f), Along, Pose.Sit); _g.gameObject.SetActive(false); }
        void Update()
        {
            if (!_go && HeroD > slot.d - 22f && HeroD < slot.d) { _go = true; _d = HeroD - 6f; _g.gameObject.SetActive(true); dir.run.Flag("granny_seen"); Speech.Say(_g.transform, "Обгоняю. Пирожки остывают.", 2.2f); }
            if (_go && _g.gameObject.activeSelf)
            {
                _d += Time.deltaTime * 9f;
                var p = V.U(dir.plan.PointAt(_d)) + Quaternion.Euler(0, dir.plan.HeadingAt(_d), 0) * Vector3.right * (slot.side * (dir.plan.Width / 2 - 0.5f));
                _g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, dir.plan.HeadingAt(_d), 0));
                if (_d > slot.d + 70f || dir.plan.InGap(_d + 2f)) _g.gameObject.SetActive(false);
            }
        }
    }

    sealed class JTrafficApples : JokeBase
    {
        Transform[] _apples = new Transform[3]; Rig _worker; float _t;
        protected override void Build()
        {
            Part(Shape.Cyl6, 0x404850u, L(0.6f, 1.4f, 0), new Vector3(0.14f, 2.8f, 0.14f));
            Part(Shape.Box, 0x2A2E38u, L(0.6f, 2.9f, 0), new Vector3(0.5f, 1.3f, 0.36f));
            uint[] c = { 0xD83A3Au, 0xF0C030u, 0x40B050u };
            for (int i = 0; i < 3; i++) { _apples[i] = Part(Shape.Sphere, c[i], L(0.6f, 3.3f - i * 0.4f, -0.22f), new Vector3(0.28f, 0.28f, 0.28f)).transform; MeshKit.Part(_apples[i], Shape.Cyl6, 0x5A3A1Au, new Vector3(0, 0.6f, 0), new Vector3(0.1f, 0.4f, 0.1f)); }
            _worker = Npc(new Look { head = HeadKind.Bald, body = BodyKind.Vest, prop = PropKind.None, a = Mats.Hex(0xE6B894u), b = Mats.Hex(0xF08020u) }, L(0.6f, 0, 0.55f), Quaternion.LookRotation(-F), Pose.Wave);
        }
        void Update()
        {
            _t += Time.deltaTime; int on = (int)(_t / 1.6f) % 3;
            for (int i = 0; i < 3; i++) { var p = _apples[i].position; float baseY = L(0, 3.3f - i * 0.4f, 0).y; p.y = Mathf.Lerp(p.y, baseY + (i == on ? 0.12f : -0.05f), Time.deltaTime * 6); _apples[i].position = p; _apples[i].localScale = Vector3.one * (i == on ? 0.32f : 0.2f); }
            if (HeroDist(_worker.transform.position) < 2.5f && !seen2) { seen2 = true; Speech.Say(_worker.transform, "Тсс. Я тут работаю светофором.", 2.2f); }
        }
        bool seen2;
    }

    sealed class JAngryDoor : JokeBase
    {
        Transform _door, _dogFlap; float _cool; bool _opened;
        protected override void Build()
        {
            Part(Shape.Box, 0xE4ECF4u, L(1.6f, 1.4f, 0), new Vector3(0.4f, 2.8f, 3.6f));
            var hinge = new GameObject("DoorHinge").transform; hinge.SetParent(transform, false); hinge.SetPositionAndRotation(L(1.38f, 0, -0.5f), Along); _door = hinge;
            MeshKit.Part(hinge, Shape.Box, 0x8A5A3Au, new Vector3(0, 1.05f, 0.5f), new Vector3(0.08f, 2.1f, 1f));
            MeshKit.Part(hinge, Shape.Sphere, 0xE8C040u, new Vector3(-0.06f, 1.0f, 0.9f), new Vector3(0.08f, 0.08f, 0.08f));
            Label("Осторожно, злая дверь", L(1.35f, 2.45f, 0), 0.22f, FaceTrack * Quaternion.Euler(0, 180, 0));
            // собака, открывающаяся как дверь
            var dog = new GameObject("Dog").transform; dog.SetParent(transform, false); dog.SetPositionAndRotation(L(0.4f, 0, 1.2f), FaceTrack);
            MeshKit.Part(dog, Shape.Box, 0xB08050u, new Vector3(0, 0.45f, 0), new Vector3(0.36f, 0.36f, 0.8f));
            MeshKit.Part(dog, Shape.Box, 0xB08050u, new Vector3(0, 0.7f, 0.42f), new Vector3(0.3f, 0.3f, 0.32f));
            for (int i = 0; i < 4; i++) MeshKit.Part(dog, Shape.Cyl6, 0x8A6038u, new Vector3(i % 2 == 0 ? -0.12f : 0.12f, 0.15f, i < 2 ? -0.3f : 0.3f), new Vector3(0.08f, 0.3f, 0.08f));
            var flapH = new GameObject("Flap").transform; flapH.SetParent(dog, false); flapH.localPosition = new Vector3(0.19f, 0.45f, -0.38f); _dogFlap = flapH;
            MeshKit.Part(flapH, Shape.Box, 0x9A6A40u, new Vector3(0.01f, 0, 0.38f), new Vector3(0.02f, 0.32f, 0.72f));
            MeshKit.Part(flapH, Shape.Sphere, 0xE8C040u, new Vector3(0.03f, 0, 0.66f), new Vector3(0.05f, 0.05f, 0.05f));
        }
        void Update()
        {
            _cool -= Time.deltaTime;
            float d = HeroDist(_door.position);
            if (d < 4f && _cool <= 0) { _cool = 2.2f; Speech.Say(_door, "Гав! Гав!", 1.2f, 2.6f); _opened = true; }
            _door.localRotation = Quaternion.Slerp(_door.localRotation, Along * Quaternion.Euler(0, d < 4f ? Mathf.Sin(Time.time * 18) * 6 : 0, 0), Time.deltaTime * 10);
            _dogFlap.localRotation = Quaternion.Slerp(_dogFlap.localRotation, Quaternion.Euler(0, _opened && d < 5f ? 80 : 0, 0), Time.deltaTime * 4);
        }
    }

    sealed class JMannequin : JokeBase
    {
        Rig _m; readonly System.Collections.Generic.Queue<(float t, Pose p)> _hist = new System.Collections.Generic.Queue<(float, Pose)>();
        float _lastHeading, _hangerT; GameObject _hook;
        protected override void Build()
        {
            Part(Shape.Box, 0xE4ECF4u, L(1.7f, 1.5f, 0), new Vector3(0.4f, 3f, 3.6f));
            Part(Shape.Box, 0xBFD8F0u, L(1.0f, 1.3f, 0), new Vector3(0.05f, 2.4f, 2.6f), Along);
            Label("МОДА", L(1.45f, 2.75f, 0), 0.4f, FaceTrack * Quaternion.Euler(0, 180, 0));
            _m = Npc("mannequin_ex", L(1.35f, 0, 0), FaceTrack, Pose.Idle);
            _hook = Part(Shape.Cyl6, 0x808890u, L(1.35f, 2.2f, 0), new Vector3(0.04f, 0.4f, 0.04f)); _hook.SetActive(false);
            _lastHeading = 0;
        }
        void Update()
        {
            if (Hero == null) return;
            _hist.Enqueue((Time.time, Hero.rig.anim.pose));
            while (_hist.Count > 0 && Time.time - _hist.Peek().t > 0.6f) { var e = _hist.Dequeue(); if (_hangerT <= 0 && e.p != Pose.Lie) _m.anim.Set(e.p == Pose.Run ? Pose.Walk : e.p); }
            float dh = Mathf.Abs(Mathf.DeltaAngle(_lastHeading, Hero.heading)); _lastHeading = Hero.heading;
            if (HeroDist(_m.transform.position) < 9f && dh > 4f && _hangerT <= 0 && Hero.speed < 1f) { _hangerT = 2.2f; _hook.SetActive(true); }
            if (_hangerT > 0) { _hangerT -= Time.deltaTime; _m.anim.Set(Pose.Air); if (_hangerT <= 0) _hook.SetActive(false); }
        }
    }

    sealed class JElevator : JokeBase
    {
        Transform _l, _r, _tiny; bool _open; float _t;
        protected override void Build()
        {
            Part(Shape.Box, 0xC8D4E0u, L(1.6f, 1.5f, 0), new Vector3(0.6f, 3f, 2.4f));
            Part(Shape.Box, 0xE8EEF4u, L(1.75f, 1.1f, 0), new Vector3(0.3f, 2.2f, 1.4f));
            // внутри — ещё один подъезд
            Part(Shape.Box, 0x9A6A50u, L(1.85f, 0.7f, 0), new Vector3(0.05f, 1.2f, 0.6f));
            Part(Shape.Box, 0x2B2F3Au, L(1.84f, 1.0f, 0.4f), new Vector3(0.04f, 0.2f, 0.14f));
            Label("Подъезд 2", L(1.83f, 1.6f, 0), 0.14f, FaceTrack * Quaternion.Euler(0, 180, 0));
            _l = Part(Shape.Box, 0x9AA8B8u, L(1.3f, 1.1f, -0.35f), new Vector3(0.06f, 2.2f, 0.7f)).transform;
            _r = Part(Shape.Box, 0x9AA8B8u, L(1.3f, 1.1f, 0.35f), new Vector3(0.06f, 2.2f, 0.7f)).transform;
            _tiny = new GameObject("TinyLift").transform; _tiny.SetParent(transform, false); _tiny.SetPositionAndRotation(L(1.7f, 0, 0), FaceTrack);
            MeshKit.Part(_tiny, Shape.Box, 0x9AA8B8u, new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.5f, 0.3f));
            for (int i = 0; i < 4; i++) MeshKit.Part(_tiny, Shape.Cyl, 0x202020u, new Vector3(i % 2 == 0 ? -0.15f : 0.15f, 0.04f, i < 2 ? -0.1f : 0.1f), new Vector3(0.08f, 0.03f, 0.08f), new Vector3(0, 0, 90));
            _tiny.gameObject.SetActive(false);
        }
        void Update()
        {
            if (!_open && StillNear(L(1.3f, 0, 0), 3.2f) > 1.0f) { _open = true; Sfx.Ding(); }
            if (!_open) return;
            _t += Time.deltaTime;
            _l.position = Vector3.MoveTowards(_l.position, L(1.3f, 1.1f, -0.95f), Time.deltaTime); _r.position = Vector3.MoveTowards(_r.position, L(1.3f, 1.1f, 0.95f), Time.deltaTime);
            if (_t > 1.2f) { _tiny.gameObject.SetActive(true); _tiny.position += (F * 0.7f - Out * 0.2f) * Time.deltaTime; _tiny.rotation = Quaternion.LookRotation(F); if (_t > 9f) _tiny.gameObject.SetActive(false); }
        }
    }

    sealed class JCircleGuard : JokeBase
    {
        Rig _g; Transform _circle; bool _moved;
        protected override void Build()
        {
            _circle = Part(Shape.Disc, 0xFFFFFFu, L(0.6f, 0.02f, 0.9f), new Vector3(1.2f, 1, 1.2f)).transform;
            Part(Shape.Disc, Pal.Track, L(0.6f, 0.025f, 0.9f), new Vector3(1.0f, 1, 1.0f)).transform.SetParent(_circle, true);
            _g = Npc("helmet_guard", L(0.6f, 0, -0.4f), FaceTrack, Pose.Idle);
        }
        void Update()
        {
            if (_moved || Hero == null) return;
            var rel = Hero.transform.position - _g.transform.position; rel.y = 0;
            if (rel.magnitude < 2.4f && Vector3.Dot(rel, Out) > 0.6f)
            {
                _moved = true; _circle.position = _g.transform.position + Vector3.up * 0.02f; Speech.Say(_g.transform, "Порядок. Круг под охраной.", 2f);
            }
        }
    }

    sealed class JEndCredit : JokeBase
    {
        GameObject _t; float _d; bool _tired; Transform _root; Rig _legs;
        protected override void Build()
        {
            _root = new GameObject("Credit").transform; _root.SetParent(transform, false);
            _t = TextKit.Outlined(_root, "Конец", new Vector3(0, 1.6f, 0), 1.0f, Color.white, Mats.Hex(Pal.PanelDark));
            _legs = RigBuilder.Build(new Look { head = HeadKind.None, body = BodyKind.Tiny, prop = PropKind.None, a = Mats.Hex(0x2A2A3Au), b = Mats.Hex(0x2A2A3Au) }, _root, "Legs");
            _legs.transform.localScale = Vector3.one * 0.7f; _legs.anim.Set(Pose.Run); _d = slot.d + 4f;
        }
        void Update()
        {
            if (Hero == null) return;
            if (!_tired)
            {
                if (HeroD > slot.d - 30f) _d += Time.deltaTime * 5.3f;
                if (HeroD > _d + 1f) { _tired = true; TextKit.SetOutlined(_t, "Ладно"); _legs.anim.Set(Pose.Shrug); }
                if (_d > dir.plan.Length - 8f) _d = dir.plan.Length - 8f;
            }
            float hd = dir.plan.HeadingAt(_d);
            var p = V.U(dir.plan.PointAt(_d)) + Quaternion.Euler(0, hd, 0) * Vector3.right * (slot.side * (dir.plan.Width / 2 - 0.6f));
            _root.SetPositionAndRotation(p, Quaternion.Euler(0, hd, 0));
            _t.transform.localRotation = Quaternion.Euler(_tired ? 0 : 0, _tired ? 180 : 0, 0);
            _t.transform.localScale = Vector3.one * (_tired ? 1f + Mathf.Sin(Time.time * 6f) * 0.05f : 1f);
            if (_tired) _t.transform.localRotation = Quaternion.Euler(0, 0, 0);
        }
    }

    sealed class JPhonePigeon : JokeBase
    {
        Rig _p; float _d, _stopT; bool _asked, _allo, _active, _done;
        protected override void Build() { _p = Npc("pigeon_phone", L(2.5f, 2f, 0), Along, Pose.Phone); _p.gameObject.SetActive(false); }
        void Update()
        {
            if (Hero == null || _done) return;
            if (!_active && HeroD > slot.d - 8f && HeroD < slot.d + 4f) { _active = true; _d = HeroD; _p.gameObject.SetActive(true); }
            if (!_active) return;
            bool stopped = Hero.speed < 0.4f;
            if (!stopped) { _d = Mathf.MoveTowards(_d, HeroD + 0.5f, Time.deltaTime * Mamalyga.Game.Hero.RunSpeed * 1.05f); _stopT = 0; }
            else
            {
                _stopT += Time.deltaTime; // голубь тоже останавливается в воздухе и ждёт ответа
                if (_stopT > 2.4f && !_allo) { _allo = true; Speech.Say(_p.transform, "Алло?", 1.8f); }
            }
            if (!_asked && Mathf.Abs(_d - HeroD) < 3f) { _asked = true; Speech.Say(_p.transform, "(прикрыв трубку) Ты сейчас где?", 2.6f); }
            float hd = dir.plan.HeadingAt(_d);
            var p = V.U(dir.plan.PointAt(_d)) + Quaternion.Euler(0, hd, 0) * Vector3.right * (slot.side * (dir.plan.Width / 2 + 2.6f)) + Vector3.up * (1.6f + Mathf.Sin(Time.time * 2f) * 0.15f);
            var look = Hero.transform.position - p; look.y = 0;
            _p.transform.SetPositionAndRotation(p, Quaternion.Slerp(Quaternion.Euler(0, hd, 0), Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.forward), 0.5f));
            _p.anim.Set(Pose.Phone); _p.anim.speed01 = stopped ? 0.2f : 1f;
            if (_d > slot.d + 110f || HeroD > slot.d + 115f) { _done = true; _p.gameObject.SetActive(false); }
        }
    }

    sealed class JParkingCat : JokeBase
    {
        Transform _cat; GameObject _ticket; bool _paid;
        protected override void Build()
        {
            Part(Shape.Box, 0xFFFFFFu, L(0.4f, 0.02f, -1.1f), new Vector3(1.6f, 0.01f, 0.08f)); Part(Shape.Box, 0xFFFFFFu, L(0.4f, 0.02f, 1.1f), new Vector3(1.6f, 0.01f, 0.08f));
            Label("P  только для котов", L(1.3f, 1.6f, 0), 0.24f);
            _cat = new GameObject("Cat").transform; _cat.SetParent(transform, false); _cat.SetPositionAndRotation(L(0.4f, 0, 0), FaceTrack);
            MeshKit.Part(_cat, Shape.Sphere, 0xE09A50u, new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.4f, 0.8f));
            MeshKit.Part(_cat, Shape.Sphere, 0xE09A50u, new Vector3(0, 0.5f, 0.35f), new Vector3(0.34f, 0.3f, 0.3f));
            MeshKit.Part(_cat, Shape.Cone, 0xE09A50u, new Vector3(-0.1f, 0.68f, 0.35f), new Vector3(0.1f, 0.14f, 0.08f)); MeshKit.Part(_cat, Shape.Cone, 0xE09A50u, new Vector3(0.1f, 0.68f, 0.35f), new Vector3(0.1f, 0.14f, 0.08f));
            MeshKit.Part(_cat, Shape.Cyl6, 0xE09A50u, new Vector3(0, 0.35f, -0.5f), new Vector3(0.06f, 0.4f, 0.06f), new Vector3(-40, 0, 0));
            _ticket = MeshKit.Part(_cat, Shape.Box, 0xFFF0A0u, new Vector3(0, 0.47f, 0), new Vector3(0.2f, 0.01f, 0.26f));
            Act(_cat.gameObject, h =>
            {
                if (_paid) { Speech.Say(_cat, "Мяу. Оплачено до четверга.", 1.6f, 1.0f); return; }
                _paid = true; var fish = MeshKit.Part(_cat, Shape.Sphere, 0x7AB0D8u, new Vector3(0, 0.5f, 0.6f), new Vector3(0.1f, 0.12f, 0.34f));
                _ticket.AddComponent<Thrown>().vel = Vector3.up * 3 + Out; Speech.Say(_cat, "Оплачу рыбой.", 1.6f, 1.0f);
                dir.Award("deed_cat", 1, _cat.position);
            }, 1.6f, 0.4f);
        }
    }

    sealed class JQueueWall : JokeBase
    {
        Rig[] _q = new Rig[4]; bool _asked; float _shuffle;
        protected override void Build()
        {
            Part(Shape.Box, 0xE4ECF4u, L(1.8f, 1.5f, 1.6f), new Vector3(0.4f, 3f, 2f));
            Look[] l = { Look.Plain(Mats.Hex(0xC07050u)), Look.Of(CharacterCatalog.Get("crown_queen")), Look.Plain(Mats.Hex(0x70A0C0u)), Look.Plain(Mats.Hex(0xA0A060u)) };
            for (int i = 0; i < 4; i++) _q[i] = Npc(l[i], L(1.2f - i * 0.0f, 0, 0.9f - i * 0.75f), Along, Pose.Idle);
        }
        void Update()
        {
            if (!_asked && StillNear(_q[3].transform.position, 2.6f) > 1.0f)
            {
                _asked = true; Face(_q[3].transform, Hero.transform.position); Speech.Say(_q[3].transform, "Вы за кем? Тут в стену.", 2.2f); _shuffle = 1.2f;
            }
            if (_shuffle > 0)
            {
                _shuffle -= Time.deltaTime;
                for (int i = 0; i < 3; i++) { _q[i].transform.position += F * Time.deltaTime * 0.15f; _q[i].anim.Set(_shuffle > 0 ? Pose.Walk : Pose.Idle); }
                if (_shuffle <= 0) Speech.Say(_q[0].transform, "Ай. Стена.", 1.4f);
            }
        }
    }

    sealed class JHydrant : JokeBase
    {
        GameObject _h; float _t, _spray; bool _bis;
        protected override void Build()
        {
            _h = Part(Shape.Cyl, 0xD83A3Au, L(0.6f, 0.45f, 0), new Vector3(0.4f, 0.9f, 0.4f));
            Part(Shape.Sphere, 0xD83A3Au, L(0.6f, 0.95f, 0), new Vector3(0.42f, 0.3f, 0.42f));
            Part(Shape.Cyl6, 0x404040u, L(0.2f, 0.6f, 0.2f), new Vector3(0.03f, 1.2f, 0.03f)); Part(Shape.Sphere, 0x202020u, L(0.25f, 1.25f, 0.15f), new Vector3(0.1f, 0.14f, 0.1f));
            Act(_h, h => { _spray = 1.6f; if (!_bis) { _bis = true; dir.Award("deed_bis", 1, _h.transform.position, "бис"); } Speech.Say(_h.transform, "Бис? Бис!", 1.6f, 1.6f); }, 1.8f, 0.9f);
        }
        void Update()
        {
            _t += Time.deltaTime;
            if (_t > 4.5f && HeroDist(_h.transform.position) < 12f) { _t = 0; Speech.Say(_h.transform, "Ля-ля-ля, я гидрант", 1.6f, 1.6f, 0.24f); }
            if (_spray > 0)
            {
                _spray -= Time.deltaTime;
                if (Random.value < 0.5f) { var d = Part(Shape.Sphere, 0x7AC0F0u, _h.transform.position + Vector3.up, Vector3.one * 0.12f); var th = d.AddComponent<Thrown>(); th.vel = Vector3.up * 5 + Random.insideUnitSphere * 2.5f; Destroy(d, 1.5f); }
            }
        }
    }

    sealed class JPothole : JokeBase
    {
        Rig _sw; bool _said;
        protected override void Build()
        {
            Part(Shape.Disc, 0x5AA8E0u, L(0.6f, 0.02f, 0), new Vector3(2f, 1, 2.4f));
            Part(Shape.Cyl6, 0xC0C8D0u, L(-0.3f, 0.4f, -0.6f), new Vector3(0.05f, 0.8f, 0.05f)); Part(Shape.Cyl6, 0xC0C8D0u, L(-0.3f, 0.4f, -0.2f), new Vector3(0.05f, 0.8f, 0.05f));
            Part(Shape.Box, 0xF0F0F0u, L(1.5f, 1.2f, 0.6f), new Vector3(0.2f, 2.4f, 0.2f)); Part(Shape.Box, 0x4A90D0u, L(1.1f, 2.4f, 0.6f), new Vector3(0.8f, 0.06f, 0.3f));
            _sw = Npc(new Look { head = HeadKind.Helmet, body = BodyKind.Tiny, prop = PropKind.None, a = Mats.Hex(0xE04040u), b = Mats.Hex(0xE6B894u) }, L(0.6f, -0.8f, 0), FaceTrack, Pose.Idle);
            Label("Яма. Глубина 1,2 м. Вышка 3 м", L(1.2f, 2.9f, 0), 0.2f);
        }
        void Update()
        {
            _sw.transform.position = L(0.6f, -0.7f + Mathf.Sin(Time.time * 1.5f) * 0.05f, Mathf.Sin(Time.time * 0.4f) * 0.4f);
            if (!_said && HeroDist(_sw.transform.position) < 3f) { _said = true; Speech.Say(_sw.transform, "Занято. Дорожка платная.", 2f, 1.6f); }
        }
    }

    sealed class JWifiGrandpa : JokeBase
    {
        Rig _g; bool _said;
        protected override void Build()
        {
            Part(Shape.Cyl6, 0x8A6A4Au, L(0.8f, 0.25f, 0), new Vector3(0.4f, 0.5f, 0.4f));
            _g = Npc(new Look { head = HeadKind.Router, body = BodyKind.Robe, prop = PropKind.None, a = Mats.Hex(0x303038u), b = Mats.Hex(0x7A6A55u) }, L(0.8f, 0.05f, 0), FaceTrack, Pose.Sit);
            Label("Вайфай: ДЕД. Пароль: уважение", L(1.6f, 1.9f, 0), 0.2f);
        }
        void Update() { if (!_said && StillNear(_g.transform.position, 2.8f) > 1.0f) { _said = true; Speech.Say(_g.transform, "Подключился? Позвони матери.", 2.4f); } }
    }

    sealed class JTiredSign : JokeBase
    {
        Transform _sign; bool _up;
        protected override void Build()
        {
            Part(Shape.Box, 0xC8A070u, L(0.9f, 0.45f, 0), new Vector3(0.5f, 0.08f, 1.6f));
            _sign = new GameObject("TiredSign").transform; _sign.SetParent(transform, false); _sign.SetPositionAndRotation(L(0.9f, 0.5f, 0), FaceTrack * Quaternion.Euler(-35, 0, 0));
            MeshKit.Part(_sign, Shape.Cyl6, 0x808890u, new Vector3(0, 0.6f, 0), new Vector3(0.07f, 1.2f, 0.07f));
            MeshKit.Part(_sign, Shape.Box, 0x2A6FD0u, new Vector3(0, 1.45f, 0), new Vector3(0.7f, 0.7f, 0.04f));
            var t = TextKit.Make(_sign, "Переход", new Vector3(0, 1.45f, -0.03f), 0.18f, Color.white); t.transform.localRotation = Quaternion.Euler(0, 180, 0);
        }
        void Update()
        {
            bool near = HeroDist(_sign.position) < 4.5f;
            if (near && !_up) { _up = true; Speech.Say(_sign, "Я на работе. Я на работе.", 1.6f, 2.1f); }
            _sign.localRotation = Quaternion.Slerp(_sign.localRotation, near ? Quaternion.Euler(0, 0, 0) * FaceTrack : FaceTrack * Quaternion.Euler(-35, 0, 0), Time.deltaTime * 5);
            _sign.position = Vector3.Lerp(_sign.position, near ? L(0.9f, 0f, 0) : L(0.9f, 0.5f, 0), Time.deltaTime * 5);
        }
    }

    // ———————————————————————————————— фон

    sealed class JCursor : JokeBase
    {
        Transform _cursor, _victim; GameObject _sel; float _t;
        protected override void Build()
        {
            Part(Shape.Box, 0xE8F0F8u, L(4f, 5f, 4f), new Vector3(8f, 10f, 7f));
            _victim = Npc(Look.Plain(Mats.Hex(0x70A050u)), L(-1f, 0, -1f), Along, Pose.Walk).transform;
            _cursor = new GameObject("Cursor").transform; _cursor.SetParent(transform, false);
            MeshKit.Part(_cursor, Shape.Cone, 0xFFFFFFu, new Vector3(0, 0, 0), new Vector3(1.2f, 2.2f, 0.25f), new Vector3(0, 0, 155));
            MeshKit.Part(_cursor, Shape.Box, 0xFFFFFFu, new Vector3(0.5f, -1.2f, 0), new Vector3(0.4f, 1.2f, 0.2f), new Vector3(0, 0, 25));
            _sel = Part(Shape.Box, Mats.Get(0x3A8AF0u, 0.25f).color, L(4f, 5f, 4f), new Vector3(8.4f, 10.4f, 7.4f)); _sel.SetActive(false);
        }
        void Update()
        {
            _t += Time.deltaTime; float c = _t % 7f;
            _victim.position = L(-1f, 0, -2f + (c / 7f) * 4f); _victim.rotation = Along;
            var aim = _victim.position + Vector3.up * 3f + Out * -0.3f;
            _cursor.position = Vector3.Lerp(L(-4f, 8f, -6f), aim, Mathf.Clamp01(c / 3f));
            _cursor.rotation = Quaternion.LookRotation(FaceTrack * Vector3.forward);
            _sel.SetActive(c > 3.3f && c < 6f);
            if (c > 3.3f && c < 3.4f && HeroDist(P0) < 25f) Speech.Say(_cursor, "клик", 0.8f, 1.6f, 0.4f);
        }
    }

    sealed class JRouteLeash : JokeBase
    {
        Rig _man; Transform _pole; readonly System.Collections.Generic.List<Transform> _line = new System.Collections.Generic.List<Transform>(); float _t;
        protected override void Build()
        {
            _man = Npc("leash_walker", L(0, 0, -3f), Along, Pose.Walk);
            _pole = Part(Shape.Cyl6, 0x7A8A9Au, L(0.5f, 2f, 2.5f), new Vector3(0.18f, 4f, 0.18f)).transform;
            for (int i = 0; i < 12; i++) _line.Add(Part(Shape.Box, 0xF0A020u, L(0, 0.03f, 0), new Vector3(0.18f, 0.02f, 0.5f)).transform);
            Label("Маршрут №7 на выгуле", L(0, 3.2f, -3f), 0.3f);
        }
        void Update()
        {
            _t += Time.deltaTime; float c = (_t % 10f) / 10f;
            var manP = L(0, 0, -3f + c * 3f); _man.transform.position = manP;
            for (int i = 0; i < _line.Count; i++)
            {
                float k = i / (float)_line.Count;
                Vector3 p;
                if (c < 0.5f) p = Vector3.Lerp(manP + F * 0.5f, L(0.5f, 0, 2.5f), k);
                else { float a = k * Mathf.PI * 6 + _t; p = _pole.position + new Vector3(Mathf.Cos(a) * 0.25f, -1.95f + k * 1.6f, Mathf.Sin(a) * 0.25f); }
                if (c < 0.5f) p.y = 0.03f;
                _line[i].position = p;
            }
        }
    }

    sealed class JLoneLeg : JokeBase
    {
        Rig _leg, _rest; float _d; bool _joined;
        protected override void Build()
        {
            _leg = Npc(Look.Plain(Mats.Hex(0x8A5AC0u)), L(0, 0, 0), Along, Pose.Run);
            _leg.spine.gameObject.SetActive(false); _leg.hipL.gameObject.SetActive(false);
            _rest = Npc(Look.Plain(Mats.Hex(0x8A5AC0u)), L(0, 0, -20f), Along, Pose.Run); _rest.hipR.gameObject.SetActive(false); _rest.gameObject.SetActive(false);
            _d = slot.d - 10f;
        }
        void Update()
        {
            if (HeroD < slot.d - 40f) return;
            _d += Time.deltaTime * 5.5f;
            float hd = dir.plan.HeadingAt(Mathf.Min(_d, dir.plan.Length));
            var basePos = V.U(dir.plan.PointAt(Mathf.Min(_d, dir.plan.Length))) + Quaternion.Euler(0, hd, 0) * Vector3.right * (slot.side * 12f); basePos.y = 0;
            _leg.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0, hd, 0));
            if (_d > slot.d + 25f && !_joined)
            {
                _rest.gameObject.SetActive(true);
                _rest.transform.position = Vector3.MoveTowards(_rest.transform.position.y < -5 ? basePos : _rest.transform.position, basePos, Time.deltaTime * 9f);
                if (!_rest.gameObject.activeSelf || _rest.transform.position == basePos) { }
                if (Vector3.Distance(_rest.transform.position, basePos) < 0.3f) { _joined = true; _leg.gameObject.SetActive(false); _rest.hipR.gameObject.SetActive(true); }
            }
            else if (!_joined) _rest.transform.position = basePos - Quaternion.Euler(0, hd, 0) * Vector3.forward * 18f;
            if (_joined) _rest.transform.SetPositionAndRotation(basePos, Quaternion.Euler(0, hd, 0));
            if (_d > slot.d + 90f) gameObject.SetActive(false);
        }
    }

    sealed class JFishRoof : JokeBase
    {
        protected override void Build()
        {
            Part(Shape.Box, 0xE2EAF2u, L(2f, 3f, 0), new Vector3(5f, 6f, 5f));
            var f = Npc("fish_angler", L(-0.3f, 6f, 0), FaceTrack, Pose.Sit);
            Part(Shape.Cyl6, 0x5A3A1Au, L(-1.6f, 7f, 0), new Vector3(0.04f, 3f, 0.04f), FaceTrack * Quaternion.Euler(50, 0, 0));
            Part(Shape.Cyl6, 0xFFFFFFu, L(-2.7f, 4.3f, 0), new Vector3(0.01f, 3.6f, 0.01f));
        }
    }

    sealed class JPresident : JokeBase
    {
        Rig _p; float _t; int _last = -1;
        protected override void Build()
        {
            Part(Shape.Box, 0xE8F0F8u, L(2.5f, 4f, 0), new Vector3(2f, 8f, 12f));
            for (int i = 0; i < 5; i++) Part(Shape.Box, 0x2B2F3Au, L(1.45f, 1.3f, -4f + i * 2f), new Vector3(0.1f, 0.5f, 0.35f));
            _p = Npc("president_entr", L(0.6f, 0, -4f), Along, Pose.Walk);
        }
        void Update()
        {
            _t += Time.deltaTime; float c = _t % 12f; int idx = Mathf.Clamp((int)(c / 2.4f), 0, 4);
            float local = (c % 2.4f);
            _p.transform.position = Vector3.MoveTowards(_p.transform.position, L(0.6f, 0, -4f + idx * 2f), Time.deltaTime * 3f);
            _p.anim.Set(local > 1.2f ? Pose.Wave : Pose.Walk);
            if (idx != _last && local > 1.2f) { _last = idx; if (HeroDist(P0) < 30f) Speech.Say(_p.transform, idx % 2 == 0 ? "Здравствуй, домофон." : "Здравствуй, второй домофон.", 1.4f); }
            if (c < 0.1f) _p.transform.position = L(0.6f, 0, -4f);
        }
    }

    sealed class JFridge : JokeBase
    {
        Rig _f; float _d; bool _said;
        protected override void Build() { _f = Npc("fridge", L(0, 0, 0), Along, Pose.Run); _d = slot.d - 6f; }
        void Update()
        {
            if (HeroD < slot.d - 35f) return;
            _d += Time.deltaTime * 5.8f;
            float hd = dir.plan.HeadingAt(Mathf.Min(_d, dir.plan.Length));
            var p = V.U(dir.plan.PointAt(Mathf.Min(_d, dir.plan.Length))) + Quaternion.Euler(0, hd, 0) * Vector3.right * (slot.side * 10f); p.y = 0;
            _f.transform.SetPositionAndRotation(p, Quaternion.Euler(0, hd, 0));
            if (!_said && HeroDist(p) < 16f) { _said = true; Speech.Say(_f.transform, "Я работаю. Лови меня.", 2f); }
            if (_d > slot.d + 80f) gameObject.SetActive(false);
        }
    }

    sealed class JUmbrellaCloud : JokeBase
    {
        Transform[] _drops = new Transform[8];
        protected override void Build()
        {
            Npc(Look.Of(CharacterCatalog.Get("witness_peep")), L(0, 0, 0), FaceTrack, Pose.Idle);
            for (int i = 0; i < 3; i++) Part(Shape.Sphere, 0x8A96A8u, L(-0.3f + i * 0.35f, 3.6f, 0), new Vector3(0.9f, 0.5f, 0.7f));
            for (int i = 0; i < _drops.Length; i++) _drops[i] = Part(Shape.Box, 0x7AB0E0u, L(0, 3f, 0), new Vector3(0.03f, 0.25f, 0.03f)).transform;
            Part(Shape.Sphere, 0xFFE070u, L(-6f, 14f, 6f), new Vector3(3f, 3f, 3f));
        }
        void Update()
        {
            for (int i = 0; i < _drops.Length; i++)
            {
                float t = (Time.time * 1.4f + i * 0.37f) % 1f;
                _drops[i].position = L(-0.5f + (i % 4) * 0.33f, 3.3f - t * 1.5f, -0.3f + (i / 4) * 0.6f);
            }
        }
    }

    sealed class JBillboard : JokeBase
    {
        Rig _mini;
        protected override void Build()
        {
            Part(Shape.Cyl6, 0x808890u, L(0, 3f, 0), new Vector3(0.4f, 6f, 0.4f));
            Part(Shape.Box, 0x2A3A5Au, L(0, 8f, 0), new Vector3(0.3f, 4f, 7f));
            Part(Shape.Box, 0xBFE0FFu, L(-0.16f, 8f, 0), new Vector3(0.02f, 3.6f, 6.6f));
            Label("Реклама бега", L(-0.2f, 9.4f, 0), 0.6f, FaceTrack * Quaternion.Euler(0, 180, 0));
            _mini = RigBuilder.Build(Look.Of(SkinCatalog.Get(dir.saves.Data.equippedSkin)), transform, "Mini");
            _mini.transform.SetPositionAndRotation(L(-0.2f, 6.4f, 0), FaceTrack); _mini.transform.localScale = Vector3.one * 1.3f;
        }
        void Update() { if (Hero != null) { _mini.anim.Set(Hero.rig.anim.pose); _mini.anim.speed01 = Hero.rig.anim.speed01; } }
    }

    sealed class JSnowman : JokeBase
    {
        protected override void Build()
        {
            Part(Shape.Box, 0x5AA8E0u, L(0, 0.35f, 0), new Vector3(1f, 0.1f, 2.2f), Along * Quaternion.Euler(-15, 0, 0));
            Part(Shape.Sphere, 0xFFFFFFu, L(0, 0.75f, -0.2f), new Vector3(0.9f, 0.7f, 0.9f));
            Part(Shape.Sphere, 0xFFFFFFu, L(0, 1.25f, 0.2f), new Vector3(0.6f, 0.55f, 0.6f));
            Part(Shape.Box, 0x101010u, L(-0.28f, 1.32f, 0.2f), new Vector3(0.05f, 0.1f, 0.4f), FaceTrack);
            Part(Shape.Cone, 0xF08030u, L(-0.38f, 1.22f, 0.2f), new Vector3(0.08f, 0.24f, 0.08f), FaceTrack * Quaternion.Euler(90, 0, 0));
            Part(Shape.Sphere, 0xFFFFFFu, L(-0.45f, 1.0f, -0.25f), new Vector3(0.16f, 0.16f, 0.16f)); Part(Shape.Sphere, 0xFFFFFFu, L(-0.45f, 1.18f, -0.25f), new Vector3(0.1f, 0.1f, 0.1f));
            Part(Shape.Cyl6, 0xF0F0F0u, L(0.5f, 1.2f, -1f), new Vector3(0.05f, 2.4f, 0.05f)); Part(Shape.Cone, 0xF06080u, L(0.5f, 2.4f, -1f), new Vector3(2.2f, 0.6f, 2.2f));
            Label("Загорает", L(0, 2.9f, 0), 0.3f);
        }
    }

    sealed class JWalkingHouse : JokeBase
    {
        Rig _h;
        protected override void Build()
        {
            _h = Npc(new Look { head = HeadKind.None, body = BodyKind.Cabinet, prop = PropKind.None, a = Mats.Hex(0xE6EEF6u), b = Mats.Hex(0x9DB9D8u) }, L(4f, 0, -6f), Along, Pose.Walk, 3.2f);
            MeshKit.Part(_h.spine, Shape.Cone, 0xC05A4Au, new Vector3(0, 1.15f, 0), new Vector3(0.9f, 0.5f, 0.7f));
        }
        void Update() { _h.transform.position += F * Time.deltaTime * 0.9f; _h.anim.speed01 = 0.2f; if (Vector3.Distance(_h.transform.position, P0) > 30f) _h.transform.position = L(4f, 0, -6f); }
    }

    sealed class JBenchPress : JokeBase
    {
        Rig _man; Transform _bench;
        protected override void Build()
        {
            _bench = new GameObject("BenchBody").transform; _bench.SetParent(transform, false); _bench.SetPositionAndRotation(L(0, 0, 0), Along);
            var legs = RigBuilder.Build(Look.Plain(Mats.Hex(0x8A6A4Au)), _bench, "BenchRig");
            legs.transform.localRotation = Quaternion.Euler(-90, 0, 0); legs.transform.localPosition = new Vector3(0, 0.3f, -0.9f); legs.anim.Set(Pose.Pump);
            legs.head.gameObject.SetActive(false);
            MeshKit.Part(_bench, Shape.Box, 0xC8A070u, new Vector3(0, 0.55f, 0), new Vector3(0.6f, 0.12f, 1.8f));
            _man = RigBuilder.Build(Look.Plain(Mats.Hex(0xE0B090u)), _bench, "Lifted"); _man.transform.localRotation = Quaternion.Euler(-90, 0, 0); _man.anim.Set(Pose.Lie);
            Label("Скамейка: 3 подхода", L(0, 3.2f, 0), 0.3f);
        }
        void Update() { _man.transform.localPosition = new Vector3(0, 1.2f + Mathf.Abs(Mathf.Sin(Time.time * 2f)) * 0.6f, -0.9f); }
    }

    sealed class JSignSpinner : JokeBase
    {
        protected override void Build()
        {
            Part(Shape.Cyl6, 0x808890u, L(0, 1.6f, 0), new Vector3(0.12f, 3.2f, 0.12f));
            var s = new GameObject("Spinner").transform; s.SetParent(transform, false); s.position = L(0, 3.4f, 0);
            MeshKit.Part(s, Shape.Box, 0xD83A3Au, Vector3.zero, new Vector3(2.4f, 0.7f, 0.06f));
            var t1 = TextKit.Make(s, "НЕ КРУТИТЬ", new Vector3(0, 0, -0.05f), 0.35f, Color.white);
            var t2 = TextKit.Make(s, "НЕ КРУТИТЬ", new Vector3(0, 0, 0.05f), 0.35f, Color.white); t2.transform.localRotation = Quaternion.Euler(0, 180, 0);
            s.gameObject.AddComponent<Spin>().speed = new Vector3(0, 220, 0);
        }
    }

    sealed class JChoir : JokeBase
    {
        Rig[] _s = new Rig[6]; float _t; int _k;
        protected override void Build()
        {
            Part(Shape.Box, 0xE8F0F8u, L(2.5f, 6f, 0), new Vector3(2f, 12f, 8f));
            for (int i = 0; i < 6; i++)
            {
                var bp = L(1.1f, 2.2f + (i / 2) * 3f, -1.8f + (i % 2) * 3.6f);
                Part(Shape.Box, 0xC4D2E2u, bp + Vector3.down * 0.1f, new Vector3(1.2f, 0.15f, 2f));
                Part(Shape.Box, 0xC4D2E2u, bp + Vector3.up * 0.4f - Out * 0.55f, new Vector3(0.08f, 0.8f, 2f));
                _s[i] = Npc(Look.Plain(Mats.Hex(i % 2 == 0 ? 0xC07050u : 0x7090C0u)), bp, FaceTrack, Pose.Idle, 0.8f);
            }
        }
        void Update()
        {
            _t += Time.deltaTime; if (_t < 0.8f || HeroDist(P0) > 30f) return; _t = 0;
            var r = _s[_k % 6]; r.anim.Set(Pose.Open); Speech.Say(r.transform, _k % 6 == 5 ? "А-а-аминь… в смысле, ЖЭК" : "А-а-а", 0.9f, 1.8f, 0.26f);
            _s[(_k + 5) % 6].anim.Set(Pose.Idle); _k++;
        }
    }

    sealed class JCloudRent : JokeBase
    {
        Rig _mover; float _t;
        protected override void Build()
        {
            for (int i = 0; i < 4; i++) Part(Shape.Sphere, 0xFFFFFFu, L(1f + i * 0.9f, 6f, 0), new Vector3(2.2f, 1.4f, 1.8f));
            Part(Shape.Cyl6, 0x8A6A4Au, L(2f, 5.2f, 0), new Vector3(0.03f, 1f, 0.03f));
            Label("Сдаётся. Без животных и града", L(2f, 4.6f, 0), 0.22f);
            for (int i = 0; i < 10; i++) Part(Shape.Box, 0xC8A070u, L(0.2f, 0.6f + i * 0.55f, 0.6f), new Vector3(0.5f, 0.08f, 0.5f)); // лестница к облаку
            _mover = Npc(Look.Plain(Mats.Hex(0x50A0A0u)), L(0, 0, 0.6f), Along, Pose.Carry);
            RigBuilder.Hold(_mover, Shape.Box, Mats.Hex(0xC8955Au), new Vector3(-0.25f, -0.05f, 0.25f), new Vector3(0.5f, 0.4f, 0.4f));
        }
        void Update() { _t += Time.deltaTime; float c = (_t % 8f) / 8f; _mover.transform.position = L(0.2f, c * 5.6f, 0.6f - 0.3f); }
    }

    /// <summary>Иногда раунд начинается с пустой прямой, по которой в панике бежит один кассовый чек.</summary>
    public sealed class JPanicReceipt : MonoBehaviour
    {
        RunDirector _d; Transform _r; float _dd = 8f, _t;
        public void Init(RunDirector d)
        {
            _d = d; _r = new GameObject("Receipt").transform; _r.SetParent(transform, false);
            for (int i = 0; i < 5; i++) MeshKit.Part(_r, Shape.Box, 0xF6F3E8u, new Vector3(0, 0.5f + i * 0.28f, 0), new Vector3(0.5f, 0.26f, 0.02f), new Vector3(0, 0, (i % 2 == 0 ? 4 : -4)));
            TextKit.Make(_r, "ИТОГ", new Vector3(0, 1.4f, -0.02f), 0.14f, Color.black);
            var legs = RigBuilder.Build(new Look { head = HeadKind.None, body = BodyKind.Tiny, a = Color.black, b = Color.black }, _r, "Legs");
            legs.spine.gameObject.SetActive(false); legs.transform.localScale = Vector3.one * 0.55f; legs.anim.Set(Pose.Run);
        }
        void Update()
        {
            if (_d == null || _d.hero == null) return;
            _t += Time.deltaTime; _dd += Time.deltaTime * (_d.HeroD > _dd - 6f ? 7.5f : 3f);
            if (_dd > 90f) { gameObject.SetActive(false); return; }
            float hd = _d.plan.HeadingAt(_dd);
            var p = V.U(_d.plan.PointAt(_dd)) + Quaternion.Euler(0, hd, 0) * Vector3.right * Mathf.Sin(_t * 3f) * 1.6f;
            _r.SetPositionAndRotation(p, Quaternion.Euler(0, hd + Mathf.Cos(_t * 3f) * 35f, 0));
            if (_t > 1.5f && _t < 1.6f) Speech.Say(_r, "Меня не пробили! Меня не пробили!", 2f, 1.9f);
        }
    }
}
