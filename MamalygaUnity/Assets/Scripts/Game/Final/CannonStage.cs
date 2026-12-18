using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Финал: пушка → сальто → вершина. Потяни назад как рогатку (направление — угол, длина — сила), отпусти — выстрел.
    /// Удержание в полёте — группировка и вращение вперёд, отпускание — раскрытие. Горизонтальным движением — чуть подправить посадку.</summary>
    public sealed class CannonStage : MonoBehaviour
    {
        public enum Phase { Waiting, Gathering, Aim, Flying, Landed, Done }
        public Phase phase = Phase.Waiting;
        RunDirector _d; public MountainVariant mountain; Dictionary<int, ShotSolution> _solutions;
        Vector3 _base, _F, _R; Transform _barrel, _ballCover; GameObject _counter;
        readonly List<GameObject> _preview = new List<GameObject>(); GameObject _landMark;
        Flight _flight; float _acc, _holdT, _boomT = -1, _flipShown, _endT; Flight.Outcome _out;
        public float aimAngle = 45f, aimPower = 0.5f; public bool aiming, cancelHint;
        Rig _summitMan; GameObject _summitSign; GameObject _shadow; Rig _fish; Transform _fishLine;
        public string hint = "";
        public Flight Flight => _flight;

        public static CannonStage Build(RunDirector d)
        {
            var go = new GameObject("CannonStage"); go.transform.SetParent(d.world, false);
            var c = go.AddComponent<CannonStage>(); c._d = d; c.Construct(); return c;
        }

        Vector3 W(float x, float y) => _base + _F * x + Vector3.up * y;

        void Construct()
        {
            var plan = _d.plan; float hd = plan.HeadingAt(plan.Length);
            _F = Quaternion.Euler(0, hd, 0) * Vector3.forward; _R = Quaternion.Euler(0, hd, 0) * Vector3.right;
            _base = V.U(plan.PointAt(plan.Length)) + _F * 1.5f; _base.y = plan.Height;
            mountain = Mountain.GenerateVerified(_d.rng, out _solutions);
            SaveData.PushCapped(_d.saves.Data.recentMountains, mountain.Id, 5);
            var rot = Quaternion.LookRotation(_F);
            // площадка пушки и «яма» до горы на высоте трассы
            MeshKit.Solid(transform, Shape.Box, Pal.Track, Vector3.zero, new Vector3(8f, 0.6f, 6f), Quaternion.identity, "CannonPad").transform.SetPositionAndRotation(_base - Vector3.up * 0.3f, rot);
            var last = mountain.Terraces[mountain.Terraces.Count - 1];
            float len = last.x1 + 8f;
            var pit = MeshKit.Solid(transform, Shape.Box, 0xF0E6C8u, Vector3.zero, new Vector3(18f, 0.6f, len), Quaternion.identity, "SoftPit");
            pit.transform.SetPositionAndRotation(W(len / 2 + 2f, -0.3f), rot);
            for (float z = 0; z < len; z += 9f) MeshKit.Part(transform, Shape.Cyl6, Pal.Pillar, Vector3.zero, new Vector3(1f, _base.y, 1f)).transform.position = W(z + 3f, -_base.y / 2) + _R * 7f;
            uint[] cols = { 0xCFE3D2u, 0xC4DCCAu, 0xB8D4C0u, 0xF2D27Au };
            foreach (var t in mountain.Terraces)
            {
                var blk = MeshKit.Solid(transform, Shape.Box, cols[t.zone - 1], Vector3.zero, new Vector3(14f, t.y, t.x1 - t.x0), Quaternion.identity, "Terrace" + t.zone);
                blk.transform.SetPositionAndRotation(W(t.Center, t.y / 2), rot);
                string label = t.zone == 4 ? "×5\nВЕРШИНА" : "×" + t.Multiplier;
                var lab = TextKit.Outlined(transform, label, Vector3.zero, t.zone == 4 ? 1.6f : 1.9f, Color.white, Mats.Hex(Pal.PanelDark));
                lab.transform.SetPositionAndRotation(W(t.Center, t.y + 1.9f) + _R * 3.5f, Quaternion.LookRotation(-_R)); lab.AddComponent<Billboard>();
                // полоска-маркировка края площадки
                MeshKit.Part(transform, Shape.Box, 0xFFFFFFu, Vector3.zero, new Vector3(14.02f, 0.06f, t.x1 - t.x0)).transform.SetPositionAndRotation(W(t.Center, t.y + 0.01f), rot);
            }
            var top = mountain.Zone(4);
            _summitMan = RigBuilder.Build(Look.Plain(Mats.Hex(0x4A6FA0u)), transform, "NoStanding"); _summitMan.transform.SetPositionAndRotation(W(top.Center, top.y) - _R * 1.6f, Quaternion.LookRotation(-_F));
            _summitSign = RigBuilder.Hold(_summitMan, Shape.Box, Color.white, new Vector3(0, 0.3f, 0.1f), new Vector3(0.7f, 0.45f, 0.03f));
            var st = TextKit.Make(_summitSign.transform, "Здесь нельзя\nстоять", new Vector3(0, 0, 0.8f), 0.09f, Color.black); st.transform.localScale = new Vector3(1.4f, 2.2f, 1); st.transform.localRotation = Quaternion.Euler(0, 180, 0);
            _summitMan.anim.Set(Pose.Idle);

            // пушка
            var cannon = new GameObject("Cannon").transform; cannon.SetParent(transform, false); cannon.SetPositionAndRotation(_base, rot);
            _barrel = new GameObject("Barrel").transform; _barrel.SetParent(cannon, false); _barrel.localPosition = new Vector3(0, 1.0f, 0);
            // пушка Hornbill (hc_crowd crowd_cannon) наклоняется целиком вслед за прицелом; без ассетов — процедурный ствол на колёсах
            var cm = AssetLib.Spawn("Props/hb/crowd_cannon", _barrel, _base, rot, 1.2f, true, "CrowdCannon");
            if (cm == null)
            {
                MeshKit.Part(cannon, Shape.Cyl, 0x30343Cu, new Vector3(-0.8f, 0.5f, 0), new Vector3(1f, 0.25f, 1f), new Vector3(0, 0, 90));
                MeshKit.Part(cannon, Shape.Cyl, 0x30343Cu, new Vector3(0.8f, 0.5f, 0), new Vector3(1f, 0.25f, 1f), new Vector3(0, 0, 90));
                MeshKit.Part(_barrel, Shape.Cyl, 0x4A5060u, new Vector3(0, 0, 0.6f), new Vector3(0.9f, 2.4f, 0.9f), new Vector3(90, 0, 0));
                MeshKit.Part(_barrel, Shape.Cyl, 0x2A2E38u, new Vector3(0, 0, 1.8f), new Vector3(1.0f, 0.2f, 1.0f), new Vector3(90, 0, 0));
            }
            _counter = TextKit.Outlined(transform, "Собрано: 0", Vector3.zero, 0.5f, Color.white, Mats.Hex(Pal.PanelDark));
            _counter.transform.SetPositionAndRotation(W(-2.5f, 3.4f), rot);
            if (_d.rng.Chance(0.4f))
            {
                // в очереди к пушке стоит сама пушка
                var q = new GameObject("CannonInQueue").transform; q.SetParent(transform, false); q.SetPositionAndRotation(W(-5f, 0) - _R * 2.2f, rot);
                MeshKit.Part(q, Shape.Cyl, 0x4A5060u, new Vector3(0, 0.6f, 0.2f), new Vector3(0.5f, 1.2f, 0.5f), new Vector3(70, 0, 0));
                MeshKit.Part(q, Shape.Cyl, 0x30343Cu, new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.12f, 0.5f), new Vector3(0, 0, 90));
                var ql = TextKit.Outlined(q, "Очередь", new Vector3(0, 1.8f, 0), 0.3f, Color.white, Mats.Hex(Pal.PanelDark));
            }
            _shadow = MeshKit.Part(transform, Shape.Disc, new Color(0.2f, 0.24f, 0.32f), Vector3.zero, new Vector3(0.9f, 1, 0.9f)); _shadow.SetActive(false);
        }

        void Update()
        {
            if (_d == null || !_d.Active) return;
            var hero = _d.hero;
            if (phase == Phase.Waiting)
            {
                TextKit.SetOutlined(_counter, "Собрано: " + _d.run.Collected);
                var rel = hero.transform.position - _base; rel.y = 0;
                if (Vector3.Dot(rel, _F) > -3.5f && rel.magnitude < 5f && hero.transform.position.y > _base.y - 0.5f && hero.state == HeroState.Move) Gather();
                return;
            }
            if (phase == Phase.Aim) TickAim();
            else if (phase == Phase.Flying) TickFlight(Time.deltaTime);
            else if (phase == Phase.Landed)
            {
                _endT -= Time.deltaTime;
                if (_endT <= 0) { phase = Phase.Done; _d.ShowFinal(); }
            }
            if (_boomT > 0) { _boomT -= Time.deltaTime; if (_boomT <= 0) Sfx.Pum(); }
        }

        void Gather()
        {
            var hero = _d.hero; phase = Phase.Aim;
            hero.state = HeroState.Cannon; hero.speed = 0; hero.rig.gameObject.SetActive(false);
            TextKit.SetOutlined(_counter, "Собрано: " + _d.run.Collected);
            _d.cam.mode = CamMode.Side; _d.cam.sideOrigin = _base; _d.cam.sideForward = _F; _d.cam.sideSpan = mountain.Zone(4).x1 + 6f; _d.cam.sideHeight = mountain.Zone(4).y + 3f; _d.cam.sideDistance = 30f;
            RenderSettings.fogStartDistance = 140f; RenderSettings.fogEndDistance = 420f; // дальний ракурс не должен тонуть в тумане
            // попутчики занимают места вокруг орудия; размер компании на дальность не влияет
            var fl = _d.trail.followers;
            for (int i = 0; i < fl.Count; i++)
            {
                var f = fl[i]; Vector3 p; Pose pose;
                if (i == 0) { p = W(-1.2f, 0) - _R * 1.4f; pose = Pose.Pump; MeshKit.Part(f.rig.handR, Shape.Cyl6, 0xD83A3Au, new Vector3(0, -0.3f, 0.1f), new Vector3(0.12f, 0.6f, 0.12f)); }
                else if (i == 1) { p = W(-2.2f, 0) + _R * 1.9f; pose = Pose.CoverEars; }
                else if (i == 2) { p = W(-1.6f, 0) + _R * 1.9f; pose = Pose.EyesShut; }
                else { float a = (i - 3) * 0.7f; p = W(-3f - (i - 3) * 0.6f, 0) + _R * Mathf.Sin(a) * 3f; pose = i % 2 == 0 ? Pose.Wave : Pose.Idle; }
                if (f.def.Flies) p += Vector3.up * 1.6f;
                f.pos = p; f.rig.transform.SetPositionAndRotation(p, Quaternion.LookRotation(_base - p + Vector3.up * 0.01f - Vector3.up * (p.y - _base.y)));
                f.rig.anim.Set(pose);
            }
            if (fl.Count == 0)
            {
                // герой пришёл один: пушка сама вставляет беруши
                MeshKit.Part(_barrel, Shape.Cyl6, 0xF0D040u, new Vector3(-0.55f, 0.1f, 0.2f), new Vector3(0.14f, 0.18f, 0.14f), new Vector3(0, 0, 90));
                MeshKit.Part(_barrel, Shape.Cyl6, 0xF0D040u, new Vector3(0.55f, 0.1f, 0.2f), new Vector3(0.14f, 0.18f, 0.14f), new Vector3(0, 0, 90));
                Speech.Say(_barrel, "Беруши вставлены. Себе.", 2.4f, 1.2f);
            }
            if (fl.Count > 1) Speech.Say(fl[1].rig.transform, "Закрываю уши. Чужие.", 2f);
            Callbacks();
            hint = "Потяни назад и отпусти. Вернёшь палец к началу — отмена.";
        }

        /// <summary>Продолжения историй — только если игрок их начинал.</summary>
        void Callbacks()
        {
            var run = _d.run; var rot = Quaternion.LookRotation(-_R);
            if (run.Has("pigeon_fed"))
            {
                var p = RigBuilder.Build(Look.Of(CharacterCatalog.Get("muscle_pigeon")), transform, "PigeonOnCannon");
                p.transform.SetPositionAndRotation(_base + Vector3.up * 1.5f - _F * 0.3f, rot); p.transform.localScale = Vector3.one * 0.6f; p.anim.Set(Pose.Sit);
                MeshKit.Part(p.head, Shape.Box, 0xE8C890u, new Vector3(0.12f, 0.2f, 0.24f), new Vector3(0.06f, 0.05f, 0.03f)); // крошка на щеке
            }
            if (run.Has("granny_seen"))
            {
                var g = RigBuilder.Build(Look.Of(CharacterCatalog.Get("granny_chair")), transform, "GrannyKnits");
                g.transform.SetPositionAndRotation(W(-1.5f, 0) + _R * 3.2f, rot); g.anim.Set(Pose.Knit);
                _ballCover = MeshKit.Part(transform, Shape.Sphere, 0x30343Cu, W(-1.4f, 0.35f) + _R * 2.4f, Vector3.one * 0.7f).transform;
                MeshKit.Part(_ballCover, Shape.Sphere, 0xD05A8Au, new Vector3(0, 0.12f, 0), new Vector3(1.05f, 0.8f, 1.05f));
                Speech.Say(g.transform, "Чехол на ядро. Чтоб не простыло.", 2.4f);
            }
            if (run.Has("fence_home"))
            {
                var fence = new GameObject("FenceGoingHome").transform; fence.SetParent(transform, false);
                for (int i = 0; i < 5; i++) MeshKit.Part(fence, Shape.Box, 0xA07848u, new Vector3(0, 0.6f, -0.8f + i * 0.4f), new Vector3(0.08f, 1.2f, 0.14f));
                var t = mountain.Zone(2); fence.position = W(t.Center, t.y) + _R * 5f; fence.gameObject.AddComponent<ZigzagWalker>().dir = _F;
                TextKit.Outlined(fence, "домой", new Vector3(0, 1.6f, 0), 0.3f, Color.white, Mats.Hex(Pal.PanelDark)).transform.localRotation = Quaternion.Euler(0, 90, 0);
            }
            if (run.Has("pvz_helped") || run.Has("pvz_waiting"))
            {
                var c = RigBuilder.Build(Look.Plain(Mats.Hex(0xB02A2Au)), transform, "PvzCustomer"); c.transform.SetPositionAndRotation(W(-4f, 0) - _R * 3f, rot);
                if (run.Has("pvz_helped")) { RigBuilder.Hold(c, Shape.Box, Mats.Hex(0xC8955Au), new Vector3(-0.25f, -0.05f, 0.25f), new Vector3(0.5f, 0.45f, 0.5f)); c.anim.Set(Pose.Carry); Speech.Say(c.transform, "Дошла! Распаковываю на камеру.", 2.6f); }
                else { c.anim.Set(Pose.Phone); Speech.Say(c.transform, "Я всё ещё жду посылку.", 2.6f); }
            }
            if (run.Has("duck_out"))
            {
                var duck = new GameObject("DuckInLine").transform; duck.SetParent(transform, false); duck.SetPositionAndRotation(W(-3.5f, 0) + _R * 1.2f, Quaternion.LookRotation(_F));
                MeshKit.Part(duck, Shape.Sphere, 0xF0D040u, new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.22f, 0.4f)); MeshKit.Part(duck, Shape.Sphere, 0xF0D040u, new Vector3(0, 0.3f, 0.14f), new Vector3(0.16f, 0.16f, 0.16f));
                Speech.Say(duck, "Мне тоже на следующей.", 2.2f, 0.8f);
            }
            if (run.JokesSeen.Contains("fish_roof"))
            {
                _fish = RigBuilder.Build(Look.Of(CharacterCatalog.Get("fish_angler")), transform, "FishCasts");
                var t = mountain.Zone(3); _fish.transform.SetPositionAndRotation(W(t.Center, t.y) + _R * 4.5f, Quaternion.LookRotation(-_R)); _fish.anim.Set(Pose.Idle);
                _fishLine = MeshKit.Part(transform, Shape.Cyl6, 0xFFFFFFu, Vector3.zero, new Vector3(0.02f, 1f, 0.02f)).transform; _fishLine.gameObject.SetActive(false);
            }
        }

        // ——— прицел
        void TickAim()
        {
            var g = GestureInput.I;
            if (g.Held)
            {
                var pull = g.StartPos - g.Pos; // тянем назад — летим вперёд
                float H = Mathf.Max(480, Screen.height);
                float len = pull.magnitude;
                cancelHint = len < H * 0.04f;
                aiming = true;
                if (!cancelHint)
                {
                    // боковой ракурс: вперёд по F — вправо на экране
                    float ang = Mathf.Atan2(pull.y, Mathf.Max(1f, pull.x)) * Mathf.Rad2Deg;
                    aimAngle = Mathf.Clamp(ang, 12f, 80f); aimPower = Mathf.Clamp01(len / (H * 0.38f));
                }
                ShowPreview(!cancelHint);
            }
            else if (g.Up && aiming)
            {
                aiming = false; ShowPreview(false);
                if (cancelHint) { hint = "Прицел отменён. Тяни ещё раз."; return; }
                Fire();
            }
            _barrel.localRotation = Quaternion.Slerp(_barrel.localRotation, Quaternion.Euler(-aimAngle, 0, 0), Time.deltaTime * 10f);
        }

        void ShowPreview(bool on)
        {
            while (_preview.Count < 14) { var dot = MeshKit.Part(transform, Shape.Sphere, 0xFFFFFFu, Vector3.zero, Vector3.one * 0.22f); _preview.Add(dot); }
            if (_landMark == null) { _landMark = MeshKit.Part(transform, Shape.Box, Mats.Get(0xFFFFFFu, 0.45f).color, Vector3.zero, new Vector3(14.1f, 0.08f, 2.4f)); }
            if (!on) { foreach (var p in _preview) p.SetActive(false); _landMark.SetActive(false); return; }
            // короткий пунктир начала траектории
            var pts = Flight.Preview(mountain, aimAngle, aimPower, 0.42f);
            for (int i = 0; i < _preview.Count; i++)
            {
                int k = i * Mathf.Max(1, pts.Count / _preview.Count);
                bool vis = k < pts.Count && i % 1 == 0; _preview[i].SetActive(vis);
                if (vis) _preview[i].transform.position = W(pts[k].x, pts[k].y);
            }
            // предполагаемая область полёта
            float lx = Flight.PredictLandingX(mountain, aimAngle, aimPower);
            float ly = 0; foreach (var t in mountain.Terraces) if (lx >= t.x0 - Flight.EdgeGrace && lx <= t.x1 + Flight.EdgeGrace) ly = t.y;
            _landMark.SetActive(true); _landMark.transform.SetPositionAndRotation(W(lx, ly + 0.06f), Quaternion.LookRotation(_F));
        }

        void Fire()
        {
            var hero = _d.hero; phase = Phase.Flying; hint = "Держи — сальто. Отпусти — раскрыться!";
            _flight = new Flight(mountain, aimAngle, aimPower); _acc = 0; _flipShown = 0;
            hero.state = HeroState.Flight; hero.rig.gameObject.SetActive(true); hero.cc.enabled = false;
            hero.heading = Quaternion.LookRotation(_F).eulerAngles.y;
            Sfx.Boom(); if (WasteShop.EffectOn(_d.saves.Data, "second_boom")) _boomT = 0.9f;
            foreach (var f in _d.trail.followers) if (f.rig.anim.pose == Pose.EyesShut || f.rig.anim.pose == Pose.CoverEars) { } else f.rig.anim.Set(Pose.Wave);
            if (_fish) { _fishLine.gameObject.SetActive(true); Speech.Say(_fish.transform, "Клюёт! Тень клюёт!", 2f); }
            _d.Log("Выстрел: угол " + aimAngle.ToString("0") + "°, сила " + (aimPower * 100).ToString("0") + "%");
        }

        void TickFlight(float dt)
        {
            var g = GestureInput.I; var hero = _d.hero;
            bool tuck = g.Held; float steer = Mathf.Clamp(g.DragX / 10f, -1f, 1f);
            _acc += dt;
            while (_acc >= Flight.Dt && _out == null)
            {
                _acc -= Flight.Dt;
                _out = _flight.Step(tuck, steer);
            }
            // поза и поворот вокруг центра тела
            var rig = hero.rig;
            rig.anim.Set(_flight.Tucked ? Pose.Tuck : (_flight.EverTucked ? Pose.Open : Pose.Air));
            var q = Quaternion.Euler(_flight.Rotation, 0, 0); var pivot = new Vector3(0, 1.0f, 0);
            rig.model.localRotation = q; rig.model.localPosition = pivot - q * pivot;
            hero.transform.SetPositionAndRotation(W(_flight.X, _flight.Y), Quaternion.LookRotation(_F));
            // тень на земле
            float ground = 0; foreach (var t in mountain.Terraces) if (_flight.X >= t.x0 && _flight.X <= t.x1) ground = t.y;
            _shadow.SetActive(true); _shadow.transform.SetPositionAndRotation(W(_flight.X, ground + 0.04f), Quaternion.identity);
            if (_fish && _fishLine) { var a = _fish.handR.position; var b = _shadow.transform.position; _fishLine.position = (a + b) / 2; _fishLine.up = (b - a).normalized; _fishLine.localScale = new Vector3(0.02f, (b - a).magnitude, 0.02f); }
            // визуально подтверждаем первый оборот
            if (_flight.Rotation >= 360f && _flipShown < 1) { _flipShown = 1; Popup.At(hero.transform.position + Vector3.up * 2.4f, "САЛЬТО!", Color.white, 1.0f); Sfx.Ding(); }
            if (_flight.Rotation >= 720f && _flipShown < 2) { _flipShown = 2; Popup.At(hero.transform.position + Vector3.up * 2.4f, "ДВОЙНОЕ!", Color.white, 1.0f); }
            if (_out != null) Land();
        }

        void Land()
        {
            var hero = _d.hero; var rig = hero.rig; phase = Phase.Landed; hint = "";
            _shadow.SetActive(false); if (_fishLine) _fishLine.gameObject.SetActive(false);
            int mult = FinalScoring.Multiplier(_out);
            _d.Commit(_out, mountain);
            hero.transform.position = W(_out.x, _out.y);
            if (mult > 1)
            {
                rig.model.localRotation = Quaternion.identity; rig.model.localPosition = Vector3.zero; rig.anim.Set(Pose.Land);
                Popup.At(hero.transform.position + Vector3.up * 2.6f, "×" + mult, Pal.Mamalyga, 1.4f); Sfx.Thud();
                if (_out.terrace.zone == 4)
                {
                    // человек с табличкой делает полшага в сторону и отдаёт табличку герою
                    _summitMan.transform.position += _R * -0.5f; _summitMan.anim.Set(Pose.Shrug);
                    _summitSign.transform.SetParent(rig.handR, false); _summitSign.transform.localPosition = new Vector3(0, 0.3f, 0.1f);
                    Speech.Say(_summitMan.transform, "Ну раз так точно — держите.", 2.2f);
                }
                foreach (var f in _d.trail.followers) f.rig.anim.Set(Pose.Wave);
                _endT = 1.6f;
            }
            else
            {
                // смешная поза на мгновение, затем быстро результат
                float mod = Flight.Mod360(_out.rotation);
                rig.anim.Set(_out.tucked ? Pose.Tuck : Pose.Lie);
                rig.model.localRotation = Quaternion.Euler(mod > 120 && mod < 240 ? 180 : 88, 0, 0); rig.model.localPosition = new Vector3(0, mod > 120 && mod < 240 ? 1.8f : 0.2f, 0);
                Sfx.Thud();
                foreach (var f in _d.trail.followers) f.rig.anim.Set(f.id.StartsWith("witness_") ? Pose.TurnAway : Pose.Shrug);
                _endT = 1.4f;
            }
            if (_d.trail.Has("tax_tape"))
            {
                // чек длиной с траекторию полёта
                var pts = Flight.Preview(mountain, aimAngle, aimPower, 4f);
                for (int i = 0; i < pts.Count; i += 4) MeshKit.Part(transform, Shape.Box, 0xF6F3E8u, W(pts[i].x, pts[i].y), new Vector3(0.6f, 0.02f, 0.45f)).transform.rotation = Quaternion.LookRotation(_F);
                Speech.Say(_d.trail.Get("tax_tape").rig.transform, "Чек: полёт — 1 шт. Очки остаются у игрока.", 2.6f);
            }
            if (_d.trail.Has("bubble_spare")) _d.trail.OnHeroLanded(5f);
        }
    }

    /// <summary>Уходит зигзагами (забор после помощи у киоска идёт домой — прямо через гору).</summary>
    public sealed class ZigzagWalker : MonoBehaviour
    {
        public Vector3 dir = Vector3.forward; float _t;
        void Update()
        {
            _t += Time.deltaTime; var zig = Quaternion.Euler(0, Mathf.Sin(_t * 3f) * 50f, 0) * dir;
            transform.position += zig * Time.deltaTime * 0.8f; transform.rotation = Quaternion.LookRotation(zig) * Quaternion.Euler(0, 90, Mathf.Sin(_t * 5f) * 15f);
            if (_t > 20f) gameObject.SetActive(false);
        }
    }
}
