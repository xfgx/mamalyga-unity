using System;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>СДВГ-слой: всё, что происходит не по делу. Голуби, НЛО, Валера, прыгающий дом, уведомления, мама звонит, окна ошибок, чат стрима.
    /// Ничего из этого не отнимает управление надолго и не наказывает. В спокойном режиме остаются только редкие события вдалеке.</summary>
    public sealed class Adhd
    {
        readonly Round _g; readonly Rng _r; readonly Transform _ui, _world; float _nextEvent = 5, _nextMission = 9, _nextIdle = 8; int _lastM = -1; readonly List<int> _bag = new List<int>(); bool Calm => _g.App.Save.calm;
        static string[] Notes => Loc.A("Мама: ты поел?|Мама: надень шапку|Банк: мы заметили, что вы живёте|Доставка: курьер — это вы|Шарик: я лопнул|Будильник: уже поздно|Ты забыл, зачем зашёл|Сосед: хватит бегать|Погода: синяя|Напоминание: напомнить|Домовой чат: КТО?|Зарядка: 1%|Голубь подписался на вас|Холодильник: я всё видел|Вы выиграли! Что — не скажем|Память заполнена. чем? мамалыгой", "Mom: did you eat?|Mom: wear a hat|Bank: we noticed you exist|Delivery: the courier is you|Balloon: I popped|Alarm: it's already late|You forgot why you came here|Neighbour: stop running|Weather: blue|Reminder: remind me|House chat: WHO DID THIS?|Battery: 1%|A pigeon is now following you|Fridge: I saw everything|You won! We won't say what|Storage full of mamalyga");
        static string[] Thoughts => Loc.A("НЕ ОТВЛЕКАЙСЯ|ТЫ ПОЕЛ?|УТЮГ?|ПОЗВОНИ МАМЕ|ДЫШИ|А ЕСЛИ НАЛЕВО?|ЗАЧЕМ МЫ ТУТ|СЪЕЛ БЫ МАМАЛЫГИ|СЕГОДНЯ ЧЕТВЕРГ?|У ГОЛУБЕЙ ЕСТЬ ПЛАН", "FOCUS|DID YOU EAT?|THE IRON?|CALL MOM|BREATHE|WHAT IF WE GO LEFT?|WHY ARE WE HERE|COULD USE SOME MAMALYGA|IS IT THURSDAY?|THE PIGEONS HAVE A PLAN");

        public Adhd(Round g, Transform world, Rng r) { _g = g; _r = r; _world = world; _ui = Ui.Group(Ui.Root, Vector2.zero, "adhd"); if (g.Plan.Number == 1) { _nextEvent = 7; _nextMission = 1000; } }
        public void Destroy() { Ui.Destroy(_ui); }
        /// <summary>Любое событие по номеру — для автоигрока и для мешка случайностей.</summary>
        public const int Kinds = 20; static bool OnScreen(int e) => e >= 9 && e <= 13 || e == 19; /// <summary>На экране уже что-то висит: второе не лезет поверх.</summary>
        public bool Showing => _ui.childCount > 0; bool Crowded => Showing || _g.Hud.Titled || _g.App.Toasting || _g.Phoning;
        public void Do(int e)
        {
            switch (e) { case 0: Pigeon(); break; case 1: Chaser(); break; case 2: Balloon(); break; case 3: Flock(); break; case 4: BigPigeon(); break; case 5: Ufo(); break; case 6: Valera(); break; case 7: House(); break; case 8: _g.Rain(4.5f); break; case 9: Note(); break; case 10: Chat(); break; case 11: Errors(); break; case 12: Call(); break; case 13: Loading(); break; case 14: Paracows(); break; case 15: Police(); break; case 16: Marathon(); break; case 17: GoldPigeon(); break; case 18: Launch(); break; default: Battery(); break; }
        }

        public void Tick()
        {
            TickBall(); TickActors(); bool run = _g.State == Mode.Run; if (!run && _g.State != Mode.Roam || _g.Dancing || run && _g.App.Fade > 0.05f) return; // под чёрным экраном ничего не начинается
            float dt = Clock.Dt; if ((_nextIdle -= dt) < 0) { _nextIdle = _r.Range(10, 17); _g.Hud.Say("idle", 0); }
            if ((_nextEvent -= dt) < 0) { _nextEvent = Calm ? _r.Range(17, 26) : _g.Plan.Law == Law.Pigeons ? _r.Range(4, 6) : _r.Range(6, 9.5f); if (_bag.Count == 0) for (int i = 0; i < Kinds; i++) if ((!Calm || i != 8 && !OnScreen(i)) && (_g.Plan.Number > 1 || i < 10 || i == 14)) _bag.Add(i); if (_g.Plan.Law == Law.Pigeons && _r.Chance(0.55f)) { if (_r.Chance(0.3f)) BigPigeon(); else Flock(); return; } int k = _r.Int(0, _bag.Count), e = _bag[k]; if (OnScreen(e) && (Crowded || run && !_g.Clear(11)) || (e == 16 || e == 17) && (!run || !_g.Clear(26) || _g.Aloft || _g.Beamed)) { _nextEvent = 0.7f; return; } _bag.RemoveAt(k); Do(e); }
            if (run && !Calm && _g.Hud.Mission == null && (_nextMission -= dt) < 0 && !Crowded && _g.Clear(16)) { _nextMission = _r.Range(11, 17); int k; do k = _r.Int(0, Enum.GetValues(typeof(MissionKind)).Length); while (k == _lastM); _lastM = k; _g.Hud.StartMission(Mission.Make((MissionKind)k)); }
        }

        // ================================================================= экранное
        /// <summary>Уведомление: тап даёт +3, само уезжает.</summary>
        public void Note()
        {
            var g = Ui.Group(_ui, new Vector2(0, Ui.Top + 200), "note"); var b = new Btn(g, Vector2.zero, new Vector2(860, 124), "", Ui.Solid, null, 40, 40, null, 42); new Label(g, "🔔", new Vector3(-360, 0, 0), 78, Color.white, Color.clear, 0, true, 46); Ui.Text(g, _r.Pick(Notes), new Vector2(-292, 1), 44, Color.white, 46, -690, -1); bool taken = false;
            b.OnClick = () => { if (taken) return; taken = true; _g.AddCoins(3); Sfx.Play("coin", 0.8f); Tween.Go(0.25f, k => { if (g) g.localScale = new Vector3(1 + k * 0.1f, 1 - k, 1); }, () => Ui.Destroy(g)); }; Sfx.Play("notif", 0.5f); Haptics.Light();
            float y = Ui.Top - 290; Tween.Go(0.35f, k => { if (g) g.localPosition = new Vector3(0, Mathf.Lerp(Ui.Top + 200, y, Ease.Back(k)), 0); }); Tween.Go(0.25f, k => { if (g && !taken) g.localPosition = new Vector3(0, Mathf.Lerp(y, Ui.Top + 200, k), 0); }, () => { if (g && !taken) Ui.Destroy(g); }, 2.6f);
        }
        /// <summary>Чат стрима: зрителей трое, и все против.</summary>
        public void Chat()
        {
            if (Calm) return; var g = Ui.Group(_ui, new Vector2(-Ui.W * 0.5f + 30, Ui.Bottom + 640), "chat"); var who = Loc.A("толян_007|мама|голубь_228|вадос|серёга1987|zz_утюг_zz|сосед снизу", "tolyan_007|mom|pigeon_228|vados|serge1987|zz_iron_zz|neighbour below"); var say = Loc.A("БЕГИ|шапку надень|курлык|а чё он синий|налево!!|направо!!|прыгни|это монтаж|привет из 2014|кто-нибудь ел мамалыгу?|отпишусь|он опять не поел|F|я бы не так бежал|стрим норм", "RUN|wear a hat|coo|why is he blue|LEFT!!|RIGHT!!|jump|this is fake|hi from 2014|anyone tried mamalyga?|unfollowing|he didn't eat again|F|I'd run differently|nice stream"); var col = new[] { 0xFF8AC2, 0xFFE14A, 0x7BFF9B, 0x7FD4FF, 0xFFB07A }; var rows = new List<Transform>(); int last = -1;
            var hd = Ui.Rect(g, new Vector2(112, 420), new Vector2(224, 56), 28, Ui.Red, 45); Ui.Stroke(hd.tr, Loc.T("ЭФИР · 👁 3", "LIVE · 👁 3"), new Vector2(0, 1), 34, Color.white, new Color(0, 0, 0, 0), 47, 210, 0, 0.02f); for (int i = 0; i < 9; i++) Tween.Go(0.01f, k => { }, () =>
            {
                if (!g) return; int q; do q = _r.Int(0, say.Length); while (q == last); last = q; foreach (var o in rows) if (o) o.localPosition += new Vector3(0, 66, 0); var row = Ui.Group(g, new Vector2(0, 0), "row"); rows.Add(row); var nm = Ui.Stroke(row, _r.Pick(who), Vector2.zero, 38, Palette.Hex(_r.Pick(col)), Ui.Ink, 47, 0, -1, 0.3f); Ui.Stroke(row, say[q], new Vector2(nm.Width + 16, 0), 38, Color.white, Ui.Ink, 47, 0, -1, 0.3f); Sfx.Play("pop", 0.12f, 1.4f); if (rows.Count > 5) { var o = rows[0]; rows.RemoveAt(0); Ui.Destroy(o); }
            }, 0.3f + i * 0.85f); Tween.Go(0.3f, k => { if (g) g.localScale = new Vector3(1 - k, 1 - k, 1); }, () => { if (g) Ui.Destroy(g); }, 9);
        }
        /// <summary>Окна ошибок: закрывать не обязательно, но приятно.</summary>
        public void Errors()
        {
            if (Calm) return; var text = Loc.A("мамалыга.exe\nслишком вкусная|Ошибка 404:\nсмысл не найден|Ошибки нет.\nЭто и пугает|Недостаточно\nголубей|Нога не отвечает.\nПодождать?|Вы уверены,\nчто вы уверены?", "mamalyga.exe\nis too tasty|Error 404:\nmeaning not found|There is no error.\nThat's what worries us|Not enough\npigeons|Leg is not responding.\nWait?|Are you sure\nyou are sure?"); int o = _r.Int(0, text.Length);
            for (int i = 0; i < 5; i++)
            {
                int n = i; Tween.Go(0.01f, k => { }, () =>
                {
                    if (_g.State != Mode.Run && _g.State != Mode.Roam) return; var at = new Vector2(_r.Range(-260, 260), Mathf.Lerp(Ui.Top - 420, 120, n / 4f)); var g = Ui.Group(_ui, at, "err"); int o0 = 70 + n * 8; Ui.Pane(g, Vector2.zero, new Vector2(520, 270), 34, o0, true); Ui.Rect(g, new Vector2(212, 105), new Vector2(26, 26), 13, Ui.Red, o0 + 3); Ui.Rect(g, new Vector2(176, 105), new Vector2(26, 26), 13, Ui.Main, o0 + 3); Ui.Rect(g, new Vector2(0, 74), new Vector2(470, 2), 0, Ui.Line, o0 + 3); Ui.Text(g, Loc.T("Внимание", "Warning"), new Vector2(-226, 105), 36, Ui.Soft, o0 + 3, 360, -1); Ui.Text(g, text[(o + n) % text.Length], new Vector2(0, 16), 38, Color.white, o0 + 3, 480); bool closed = false; Action close = () => { if (closed) return; closed = true; Ui.Destroy(g); };
                    new Btn(g, new Vector2(0, -82), new Vector2(190, 66), n % 2 == 0 ? Loc.T("ОК", "OK") : Loc.T("НЕ ОК", "NOT OK"), Ui.Dim, () => { _g.AddCoins(1); Sfx.Coin(); close(); }, o0 + 4, 36, null, 20); Sfx.Play("error", 0.35f, 0.9f + 0.08f * n); Tween.Go(0.16f, k => { if (g) { float s = Ease.Back(k); g.localScale = new Vector3(s, s, 1); } }); Tween.Go(0.01f, k => { }, close, 3.2f - n * 0.1f);
                }, 0.05f + i * 0.17f);
            }
        }
        /// <summary>Звонит мама. Оба ответа правильные.</summary>
        public void Call()
        {
            if (Calm) return; var g = Ui.Group(_ui, new Vector2(0, Ui.Top + 260), "call"); Ui.Pane(g, Vector2.zero, new Vector2(900, 190), 56, 37, true); new Label(g, "📱", new Vector3(-362, 0, 0), 116, Color.white, Color.clear, 0, true, 42); Ui.Text(g, Loc.T("Мама", "Mom"), new Vector2(-280, 38), 60, Color.white, 42, 260, -1); Ui.Text(g, Loc.T("ты поел?", "did you eat?"), new Vector2(-280, -32), 42, Ui.Soft, 42, 300, -1); bool done = false; float y = Ui.Top - 330;
            Action<string> end = s => { if (done) return; done = true; if (s != null) { _g.AddCoins(5); Sfx.Coin(); _g.Hud.Say(s, 3); } Tween.Go(0.25f, k => { if (g) g.localPosition = new Vector3(0, Mathf.Lerp(y, Ui.Top + 260, k), 0); }, () => { if (g) Ui.Destroy(g); }); };
            new Btn(g, new Vector2(110, 0), new Vector2(190, 110), Loc.T("ДА", "YES"), Ui.Green, () => end(Loc.T("врёшь. надень шапку", "liar. wear a hat")), 42, 56); new Btn(g, new Vector2(320, 0), new Vector2(190, 110), Loc.T("НЕТ", "NO"), Ui.Red, () => end(Loc.T("я так и знала. езжай домой", "I knew it. come home")), 42, 56); for (int i = 0; i < 3; i++) Tween.Go(0.01f, k => { }, () => { if (!done) { Sfx.Play("ring", 0.5f); Haptics.Light(); } }, 0.1f + i * 1.3f);
            Tween.Go(0.35f, k => { if (g && !done) g.localPosition = new Vector3(0, Mathf.Lerp(Ui.Top + 260, y, Ease.Back(k)), 0); }); Tween.Go(0.01f, k => { }, () => end(null), 4.6f);
        }
        /// <summary>Загрузка доходит до 99 % и передумывает.</summary>
        public void Loading()
        {
            if (Calm) return; var g = Ui.Group(_ui, new Vector2(0, 430), "load"); Ui.Pane(g, Vector2.zero, new Vector2(760, 170), 44, 58, true); var t = Ui.Text(g, "", new Vector2(0, 34), 46, Color.white, 63, 700); Ui.Rect(g, new Vector2(0, -34), new Vector2(660, 34), 17, new Color(1, 1, 1, 0.2f), 61); var b = Ui.Rect(g, new Vector2(0, -34), new Vector2(660, 34), 17, Ui.Gold, 62).tr; var w = Loc.A("загружаем дорогу|прогреваем голубей|вспоминаем, что хотели", "loading the road|warming up the pigeons|remembering what we wanted"); string s = _r.Pick(w); Sfx.Play("notif", 0.4f, 0.8f);
            Tween.Go(1.5f, k => { if (!g) return; float q = Mathf.Max(0.05f, 0.99f * Ease.Out(k)); b.localScale = new Vector3(q, 1, 1); b.localPosition = new Vector3(-330 * (1 - q), -34, 0); t.Set(s + "… " + (int)(q * 100) + "%"); }); Tween.Go(0.01f, k => { }, () => { if (g) { t.Set(Loc.T("ладно, и так сойдёт", "eh, good enough")); Sfx.Play("bad", 0.4f); } }, 2.6f); Tween.Go(0.3f, k => { if (g) { g.localRotation = Quaternion.Euler(0, 0, 24 * k); g.localPosition = new Vector3(0, 430 - 1500 * k * k, 0); } }, () => { if (g) Ui.Destroy(g); }, 3.5f);
        }
        /// <summary>«Автоматическая победа».</summary>
        public void FakeWin()
        {
            Clock.Slow(0.12f, 1.5f); Sfx.Play("win", 0.8f); var p = _g.Hero.HeadPos; Fx.Confetti(p + Vector3.up, 60, 8, 2); var g = Ui.Group(_ui, new Vector2(0, 330), "fakewin"); Ui.Stroke(g, Loc.T("ПОБЕДА!", "YOU WIN!"), Vector2.zero, 200, Ui.Gold, Palette.Hex(0x9A4A00), 70, 1000, 0, 0.36f); Ui.Stroke(g, "×1000", new Vector2(0, -170), 130, Color.white, Palette.Hex(0x9A4A00), 70);
            Tween.Go(0.35f, k => { if (g) { float s = Ease.Back(k); g.localScale = new Vector3(s, s, 1); } }); Tween.Go(0.7f, k => { if (g) { g.localRotation = Quaternion.Euler(0, 0, -38 * k * k); g.localPosition = new Vector3(120 * k, 330 - 1900 * k * k, 0); } }, () => { if (g) Ui.Destroy(g); }, 1.35f); Tween.Go(0.01f, k => { }, () => { Sfx.Play("crack", 0.8f); _g.Hud.Say("fakewin", 3); }, 1.35f);
        }

        // --- фальшивая реклама несуществующих игр: крестик убегает дважды
        Transform _ad; Btn _x; float _adT; int _dodge; public bool AdOpen => _ad != null; public Vector2 AdClose => _x != null ? _x.Center : Vector2.zero;
        public void Ad()
        {
            if (_ad != null) return; Clock.Paused = true; Sfx.Play("horn", 0.6f); _adT = 6; _dodge = 0; _ad = Ui.Group(_ui, Vector2.zero, "ad"); Ui.Rect(_ad, Vector2.zero, new Vector2(Ui.W + 120, Ui.H + 100), 0, new Color(0, 0.05f, 0.2f, 0.72f), 200); Ui.Rect(_ad, Vector2.zero, new Vector2(960, 1360), 60, Palette.Hex(0x9B5CFF), Palette.Hex(0x4B1FC4), 201); Ui.Edge(_ad, Vector2.zero, new Vector2(960, 1360), 60, new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0.12f), 202, 5); var dk = Palette.Hex(0x2A0C7A); int n = _r.Int(0, 5);
            var h = Loc.A("ТОЛЬКО 1% ЛЮДЕЙ ПРОЙДЁТ!|ВРАЧИ В ШОКЕ ОТ ЭТОЙ ИГРЫ|МОЙ IQ БЫЛ 12. СТАЛ 11|ОН ПРОДАЛ ВСЁ РАДИ ГОЛУБЯ|ЭТА КНОПКА НИЧЕГО НЕ ДЕЛАЕТ", "ONLY 1% CAN BEAT THIS!|DOCTORS ARE SHOCKED|MY IQ WAS 12. NOW IT'S 11|HE SOLD IT ALL FOR A PIGEON|THIS BUTTON DOES NOTHING")[n]; var nm = Loc.A("МАМАЛЫГА 2: ЕЩЁ МАМАЛЫЖНЕЕ|СИМУЛЯТОР ОЧЕРЕДИ|ШЕСТЬ В РЯД, НО ПЯТЬ|ГОЛУБЬ-ТАЙКУН|КЛИКЕР КЛИКЕРОВ", "MAMALYGA 2: MORE MAMALYGA|QUEUE SIMULATOR|MATCH SIX, BUT FIVE|PIGEON TYCOON|CLICKER OF CLICKERS")[n];
            Ui.Stroke(_ad, h, new Vector2(0, 470), 100, Ui.Gold, dk, 203, 860); new Label(_ad, new[] { "🗿", "🤡", "🧠", "🐦", "👇" }[n], new Vector3(0, 90, 0), 420, Color.white, Color.clear, 0, true, 203); Ui.Stroke(_ad, nm, new Vector2(0, -230), 66, Color.white, dk, 203, 860); Ui.Text(_ad, Loc.T("такой игры нет. мы проверили", "this game doesn't exist. we checked"), new Vector2(0, -600), 36, new Color(1, 1, 1, 0.75f), 203, 860);
            Btn inst = null; inst = new Btn(_ad, new Vector2(0, -450), new Vector2(720, 170), Loc.T("УСТАНОВИТЬ", "INSTALL"), Ui.Green, () => { inst.Title.Set(Loc.T("УСТАНОВЛЕНО. ШУТКА", "INSTALLED. JUST KIDDING")); Sfx.Play("good"); _adT = Mathf.Min(_adT, 1f); }, 210, 84); _x = new Btn(_ad, new Vector2(410, 610), new Vector2(84, 84), "×", Palette.Hex(0x6C7A99), CloseX, 220, 70, null, 42) { Pad = 26 };
            Tween.Go(0.3f, k => { if (_ad) { float s = Ease.Back(k); _ad.localScale = new Vector3(s, s, 1); } });
        }
        void CloseX() { if (_dodge++ < 2 && _adT > 1.2f) { var to = _dodge == 1 ? new Vector2(-410, 610) : new Vector2(-410, -600); var from = (Vector2)_x.tr.localPosition; var t = _x.tr; Sfx.Play("boing", 0.7f); Tween.Go(0.22f, k => { if (t) t.localPosition = Vector2.Lerp(from, to, Ease.Out(k)); }); return; } _g.AddCoins(5); _g.App.Give(Feat.Ad); Sfx.Play("coin"); EndAd(); }
        void EndAd() { if (_ad == null) return; Ui.Destroy(_ad); _ad = null; _x = null; if (!_g.App.Paused) Clock.Paused = false; _g.Hud.Say("miss", 2); }

        // --- «шарик»: успокаивающее окошко, которое успокаивает плохо
        Transform _ball; float _ballT; readonly List<Transform> _bs = new List<Transform>(); readonly List<Vector2> _bv = new List<Vector2>(); const float RR = 150;
        public void Ball()
        {
            if (_ball != null || Calm) return; _ballT = 10; _ball = Ui.Group(_ui, new Vector2(350, 250), "ball"); Ui.Pane(_ball, new Vector2(0, -8), new Vector2(360, 420), 40, 47, true); var m = new MeshB(); m.RingXY(RR - 6, RR, new Color(1, 1, 1, 0.75f)); new Shape(_ball, new Vector2(0, -24), m, 51); Ui.Stroke(_ball, Loc.T("о, шарик", "ooh, a ball"), new Vector2(0, 162), 42, Color.white, new Color(0, 0, 0, 0), 52, 0, 0, 0.02f); AddBall(new Vector2(0, 40), new Vector2(140, 0)); Tween.Go(0.3f, k => { if (_ball) { float s = Ease.Back(k); _ball.localScale = new Vector3(s, s, 1); } });
        }
        void AddBall(Vector2 p, Vector2 v) { var c = new[] { Ui.Gold, Ui.Red, Ui.Cyan, Ui.Green, Palette.Hex(0xB07CFF) }[_bs.Count % 5]; var s = Ui.Rect(_ball, p, new Vector2(44, 44), 22, Color.Lerp(c, Color.white, 0.4f), c, 53); _bs.Add(s.tr); _bv.Add(v); }
        void TickBall()
        {
            if (_adT > 0 && _ad != null) { _adT -= Clock.Udt; if (_adT <= 0) EndAd(); } if (_ball == null) return; float dt = Clock.Udt; if ((_ballT -= dt) < 0) { var b = _ball; _ball = null; _bs.Clear(); _bv.Clear(); Tween.Go(0.25f, k => { if (b) b.localScale = new Vector3(1 - k, 1 - k, 1); }, () => { if (b) Ui.Destroy(b); }); return; }
            for (int i = 0; i < _bs.Count; i++) { var v = _bv[i]; v.y -= 900 * dt; var p = (Vector2)_bs[i].localPosition - new Vector2(0, -24) + v * dt; if (p.magnitude > RR - 32) { var n = p.normalized; p = n * (RR - 32); float vn = Vector2.Dot(v, n); if (vn > 0) { v -= n * (vn * 2.02f); if (v.magnitude > 760) v = v.normalized * 760; Sfx.Play("pop", 0.16f, 0.8f + 0.07f * i); if (_bs.Count < 9 && _r.Chance(0.35f)) AddBall(p + new Vector2(0, -24), new Vector2(-v.x, v.y)); } } _bv[i] = v; _bs[i].localPosition = p + new Vector2(0, -24); }
        }

        // ================================================================= в мире
        sealed class Actor { public Transform tr; public Vector3 v; public float t, life; public Action<Actor, float> run; }
        readonly List<Actor> _actors = new List<Actor>(); Actor Add(Transform t, Vector3 v, float life, Action<Actor, float> run = null) { var a = new Actor { tr = t, v = v, life = life, run = run }; _actors.Add(a); return a; }
        Transform New(string n, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(_world, false); t.position = at; return t; }
        void TickActors() { float dt = Clock.Dt; for (int i = 0; i < _actors.Count; i++) { var a = _actors[i]; a.t += dt; a.tr.position += a.v * dt; a.run?.Invoke(a, dt); if (a.t > a.life) { UnityEngine.Object.Destroy(a.tr.gameObject); _actors.RemoveAt(i--); } } }
        /// <summary>Сторона, где сейчас нет съезда: большие штуки не закрывают двери.</summary>
        int FreeSide() { int s = _r.Sign; foreach (var e in _g.Track.Exits) if (e.Side == s && _g.Z > e.Z - 60 && _g.Z < e.Z + 70) return -s; return s; }

        static Mesh Dye(string id, bool gold, Mesh other) { var m = gold ? Slots.Paintable(id) : null; return m ? m : other; }
        Transform Bird(Vector3 at, float scale, bool gold = false)
        {
            var t = New("bird", at); var b = Kit.Obj("p", t, Dye("pigeon", gold, Hats.PigeonMesh()), Kit.Clay); b.transform.localScale = Vector3.one * 3.4f; Kit.Obj("wing", t, Dye("pigeon_wing_l", gold, Toys.Wing(-1)), Kit.Clay, new Vector3(-0.2f, 0.52f, -0.05f)); Kit.Obj("wing", t, Dye("pigeon_wing_r", gold, Toys.Wing(1)), Kit.Clay, new Vector3(0.2f, 0.52f, -0.05f)); t.localScale = Vector3.one * scale; return t;
        }
        static void Flap(Transform t, float time, float rate) { float w = Mathf.Sin(time * rate) * 48 + 8; t.GetChild(1).localRotation = Quaternion.Euler(0, 0, -w); t.GetChild(2).localRotation = Quaternion.Euler(0, 0, w); }
        public void Pigeon()
        {
            int s = _r.Sign; var t = Bird(new Vector3(-s * 9, (_g.State == Mode.Roam ? Track.GY : 0) + 2.6f, _g.Z + 19), 1); Kit.Obj("baton", t, Toys.Baton(), Kit.Clay); t.rotation = Quaternion.Euler(0, s * 62, 0); Add(t, new Vector3(s * 5.2f, 0, 7.5f), 4, (a, dt) => { a.tr.position += Vector3.up * (Mathf.Sin(a.t * 14) * 0.03f); Flap(a.tr, a.t, 26); }); Sfx.Play("coo", 0.8f); _g.Hud.Say("pigeon", 1);
        }
        /// <summary>Клин голубей: каждый роняет мамалыгу над дорогой. Где взяли — не говорят.</summary>
        public void Flock()
        {
            int s = _r.Sign; float y = (_g.State == Mode.Roam ? Track.GY : 0) + 4.4f; for (int i = 0; i < 9; i++)
            {
                int row = (i + 1) / 2; float side = i % 2 == 0 ? 1 : -1; bool drop = false; var t = Bird(new Vector3(-s * (11 + row * 1.5f), y + 0.12f * row, _g.Z + 23 + side * row * 1.4f), 0.85f); t.rotation = Quaternion.Euler(0, s * 52, 0); float ph = i * 0.7f;
                Add(t, new Vector3(s * 6.8f, 0, 6.6f), 5.5f, (a, dt) => { Flap(a.tr, a.t + ph, 21); if (!drop && Mathf.Abs(a.tr.position.x) < 2.8f && a.t > 0.4f) { drop = true; if (_g.State == Mode.Run && !_g.Plan.InGap(a.tr.position.z, 1)) { var c = _g.AddCoin(a.tr.position - Vector3.up * 0.4f); c.Falling = true; } } });
            }
            Sfx.Play("coo", 0.7f); Sfx.Play("coo", 0.4f, 1.3f); _g.Hud.Say("flock", 1);
        }
        /// <summary>Голубь размером с пятиэтажку идёт по своим делам.</summary>
        public void BigPigeon()
        {
            int s = FreeSide(); float sc = 13, v0 = _g.State == Mode.Run ? 6.2f : 1.5f; var t = Bird(new Vector3(s * 16.5f, Track.GY - 0.3f, _g.Z + 26), sc / 3.4f); int step = 0; t.rotation = Quaternion.Euler(0, s * -14, 0); t.GetChild(1).localRotation = Quaternion.Euler(0, 0, 62); t.GetChild(2).localRotation = Quaternion.Euler(0, 0, -62); Sfx.Play("coo", 1, 0.45f); _g.Hud.Say("bigpigeon", 3);
            Add(t, new Vector3(0, 0, v0), 7, (a, dt) => { float f = a.t * 2.1f; a.tr.position = new Vector3(a.tr.position.x, Track.GY - 0.3f + 0.7f * Mathf.Abs(Mathf.Sin(f * Mathf.PI)), a.tr.position.z); a.tr.rotation = Quaternion.Euler(9 * Mathf.Sin(f * 2 * Mathf.PI), s * -14, 3 * Mathf.Sin(f * Mathf.PI)); if ((int)f != step) { step = (int)f; Sfx.Play("thud", 0.7f, 0.55f); if (!Calm) _g.App.Cam.Shake(0.28f); } if (a.t > 6) a.tr.position -= new Vector3(0, 14 * (a.t - 6), 0); });
        }
        /// <summary>НЛО снова за коровой.</summary>
        public void Ufo()
        {
            int s = FreeSide(); float gy = Track.GY, x = s * 10.5f; var t = New("ufo", new Vector3(x + s * 26, gy + 17, _g.Z + 40)); Kit.Obj("ufo", t, Toys.Ufo(), Kit.Clay); Kit.Obj("dome", t, Toys.UfoDome(), Kit.Flat, Vector3.zero, false);
            var bm = new MeshB(); var c0 = new Color(0.72f, 1, 0.86f, 0.55f); var c1 = new Color(0.72f, 1, 0.86f, 0.05f); bm.Lathe(new Vector3(0, -10, 0), new[] { new Vector2(2.7f, 0), new Vector2(1.0f, 9.8f) }, c0, 22, new[] { c1, c0 }); var beam = Kit.Obj("beam", t, bm.ToMesh("beam"), Kit.Flat, Vector3.zero, false); beam.SetActive(false); var cow = Models.Put("cow", _world, new Vector3(x, gy, _g.Z + 40), 60).transform; Sfx.Play("ufo", 0.6f); bool moo = false; float dz = 40; bool run = _g.State == Mode.Run;
            Add(t, Vector3.zero, 6.4f, (a, dt) => { if (!cow) return; dz -= dt * (run ? 4.6f : 0); float zz = _g.Z + dz, k = Ease.InOut(a.t / 1.3f), up = Mathf.Clamp01((a.t - 1.6f) / 2.4f), off = Mathf.Max(0, a.t - 4.5f); if (a.t < 0.1f || run && a.t < 1.6f) cow.position = new Vector3(x, gy, zz); if (run) cow.position = new Vector3(x, cow.position.y, zz); a.tr.position = new Vector3(Mathf.Lerp(x + s * 26, x, k) - s * off * off * 26, Mathf.Lerp(gy + 17, gy + 10, k) + off * off * 14, cow.position.z); a.tr.rotation = Quaternion.Euler(6 * Mathf.Sin(a.t * 5), a.t * 160, 6 * Mathf.Cos(a.t * 4)); beam.SetActive(a.t > 1.3f && a.t < 4.4f); if (up > 0) { if (!moo) { moo = true; Sfx.Play("moo", 0.8f, 1.3f); _g.Hud.Say("ufo", 3); _g.App.Give(Feat.Ufo); } cow.position = new Vector3(x, Mathf.Lerp(gy, gy + 9, up * up), cow.position.z); cow.rotation = Quaternion.Euler(up * 220, a.t * 190, up * 90); float q = 1 - 0.55f * up; cow.localScale = new Vector3(q, q, q); } if (up >= 1 && cow.gameObject.activeSelf) cow.gameObject.SetActive(false); if (a.t > 6.3f && cow) UnityEngine.Object.Destroy(cow.gameObject); });
        }
        /// <summary>Сторона, которую видно вдали: дорога загибается в другую.</summary>
        int OpenSide() => _g.Plan.BendX * Mathf.Sin(_g.Z * _g.Plan.BendFreq + 0.6f) > 0 ? -1 : 1;
        /// <summary>Большой Валера. Просто идёт. Он добрый.</summary>
        public void Valera()
        {
            int s = OpenSide(); var b = new Body(_world, RedView.Red, 1); b.Scale = 9; Kit.Obj("face", b.HeadT, Face.Plain(2), Kit.Clay, Vector3.zero, false); Hats.Make(b, Hat.Ushanka); b.tr.position = new Vector3(s * 12.5f, Track.GY - 0.2f, _g.Z + 78); b.tr.rotation = Quaternion.Euler(0, 180 + s * 8, 0); b.Play(Clip.Walk, 0, 0.42f); int step = 0; bool hi = false; _g.App.Give(Feat.Giant); _g.Hud.Say("giant", 3);
            Add(b.tr, new Vector3(0, 0, _g.State == Mode.Run ? -1.5f : -5), 9, (a, dt) => { b.Tick(dt); int q = (int)(a.t * 1.15f); if (q != step) { step = q; Sfx.Play("thud", 0.8f, 0.45f); _g.App.Cam.Shake(0.32f); Fx.Dust(b.tr.position, 6, 6, 2); } if (!hi && a.t > 1.6f) { hi = true; b.Play(Clip.Wave, 0.4f, 0.7f); a.v = Vector3.zero; Fx.Text(new Vector3(s * 0.5f, b.HeadPos.y + 3.4f, b.HeadPos.z), Loc.T("ПРИВЕТ,\nМАЛЕНЬКИЙ", "HELLO,\nTINY"), Color.white, 1.05f, 2.2f); Sfx.Voice(6); } if (a.t > 4.2f && b.Current == Clip.Wave) { b.Play(Clip.Walk, 0.4f, 0.42f); a.v = new Vector3(s * 2.5f, 0, -2); } });
        }
        /// <summary>Дом подпрыгнул. Бывает.</summary>
        public void House()
        {
            int s = FreeSide(); var t = New("house", new Vector3(s * 12.5f, Track.GY, _g.Z + 34)); Kit.Obj("house", t, Toys.House(), Kit.Clay); _g.Hud.Say("house", 2); int hop = -1;
            Add(t, new Vector3(0, 0, _g.State == Mode.Run ? 6.5f : 0), 5.4f, (a, dt) => { float f = a.t * 1.7f; int q = (int)f; float u = f - q, up = 4 * u * (1 - u); a.tr.position = new Vector3(a.tr.position.x, Track.GY + 2.4f * up + (up > 0.05f ? 0.9f * Mathf.Min(1, up * 3) : 0), a.tr.position.z); a.tr.rotation = Quaternion.Euler(0, 12 * Mathf.Sin(a.t * 3), (q % 2 == 0 ? 7 : -7) * up); float sq = 1 - 0.18f * Mathf.Max(0, 1 - up * 4); a.tr.localScale = new Vector3(2 - sq, sq, 2 - sq); if (q != hop) { hop = q; if (q > 0) { Sfx.Play("boing", 0.6f, 0.6f); Fx.Dust(a.tr.position, 8, 5, 1.6f); _g.App.Cam.Shake(0.2f); } } });
        }
        /// <summary>Десант: коровы на парашютах, на своих местах и без эмоций.</summary>
        public void Paracows()
        {
            int s = FreeSide(); _g.Hud.Say("paracow", 2); Sfx.Play("moo", 0.7f, 1.2f); bool run = _g.State == Mode.Run; for (int i = 0; i < 5; i++)
            {
                var t = New("para", new Vector3(s * (6.5f + (i % 3) * 3.1f), 11 + i * 2.2f, _g.Z + 24 + i * 5)); Models.Put("cow", t, Vector3.zero, 180 + i * 37, 0.95f); var m = new MeshB(); var c = Palette.Hex(new[] { 0xE0313C, 0xFFC62E, 0x2FA7C9, 0x35C977, 0xB07CFF }[i]); m.Mat(Tx.Cloth); m.Lathe(new Vector3(0, 3.1f, 0), new[] { new Vector2(1.7f, 0), new Vector2(1.45f, 0.5f), new Vector2(0.85f, 0.95f), new Vector2(0, 1.12f) }, c, 14); m.Mat(Tx.None); for (int k = 0; k < 4; k++) { float a = k * Mathf.PI / 2 + 0.7f; m.Cyl(new Vector3(0, 1.45f, 0), new Vector3(Mathf.Cos(a) * 1.65f, 3.1f, Mathf.Sin(a) * 1.65f), 0.012f, 0.012f, 0.002f, Color.white, 4); } Kit.Obj("dome", t, m.ToMesh("dome"), Kit.Clay); float ph = i * 1.3f; bool down = false;
                Add(t, new Vector3(0, -2.5f, run ? 5.5f : 0), 8.5f, (a, dt) => { if (down) return; a.tr.rotation = Quaternion.Euler(0, 0, 9 * Mathf.Sin(a.t * 1.7f + ph)); if (a.tr.position.y < Track.GY + 0.02f) { down = true; a.v = Vector3.zero; a.tr.position = new Vector3(a.tr.position.x, Track.GY, a.tr.position.z); a.tr.rotation = Quaternion.identity; a.tr.GetChild(1).localScale = new Vector3(1.2f, 0.16f, 1.2f); Fx.Dust(a.tr.position, 6, 3); Sfx.Play("moo", 0.3f, 1 + ph * 0.05f); } });
            }
        }
        /// <summary>Полиция едет рядом и просит бежать помедленнее.</summary>
        public void Police()
        {
            int s = FreeSide(); bool run = _g.State == Mode.Run; var t = New("police", new Vector3(s * 6.4f, Track.GY, _g.Z + 14)); Models.Put("cop", t, Vector3.zero, 0, 1.5f); var lights = new Transform[2]; for (int k = 0; k < 2; k++) { var m = new MeshB(); m.Glow = 1; m.Ball(Vector3.zero, new Vector3(0.24f, 0.17f, 0.17f), Palette.Hex(k == 0 ? 0xFF2B3D : 0x2F7BFF), 10); lights[k] = Kit.Obj("lamp", t, m.ToMesh("lamp"), Kit.Clay, new Vector3(k == 0 ? -0.4f : 0.4f, 1.9f, -0.1f), false).transform; } new Label(t, Loc.T("ГРАЖДАНИН, ПОМЕДЛЕННЕЕ", "SIR, SLOW DOWN"), new Vector3(-s * 0.6f, 3.6f, 0), 0.8f, Color.white, Palette.Hex(0x1548A8), 0.34f, false, 3, 5.4f); Sfx.Play("alarm", 0.35f, 1.4f); _g.Hud.Say("police", 2);
            Add(t, Vector3.zero, 6.5f, (a, dt) => { float goal = _g.Z + (a.t < 4.6f ? 29 : 90), z = Mathf.MoveTowards(a.tr.position.z, goal, (run ? 22 : 9) * dt); a.tr.position = new Vector3(s * 6.4f, Track.GY + 0.04f * Mathf.Abs(Mathf.Sin(a.t * 17)), z); int b = Calm ? 0 : (int)(a.t * 3) % 2; for (int k = 0; k < 2; k++) lights[k].localScale = Vector3.one * (Calm || b == k ? 1.25f : 0.75f); });
        }
        /// <summary>Марафон: толпа с номерами обгоняет с двух сторон и уходит вперёд. Кто-то из них — курьер.</summary>
        public void Marathon()
        {
            _g.Hud.Say("marathon", 2); Sfx.Play("whistle", 0.5f); for (int i = 0; i < 8; i++)
            {
                int n = i; float x = (i % 2 == 0 ? -1 : 1) * (2.1f + (i / 2 % 2) * 0.95f); var b = Round.MakeLad(_world, i, 0.95f + 0.07f * (i % 3)); b.tr.position = new Vector3(x, 0, _g.Z - 9 - i * 1.7f); b.Play(i == 5 ? Clip.Kazachok : Clip.Run, 0, 1.2f); b.Time = i * 0.3f; new Label(b.tr, (17 + i * 31 % 80).ToString(), new Vector3(0, 1.02f, -0.24f), 0.26f, Palette.Hex(0x1B2440), Color.white, 0.4f, false, 2);
                Add(b.tr, new Vector3(0, 0, 15.5f + 0.5f * (n % 3)), 5.5f, (a, dt) => { b.Tick(dt); foreach (var g in _g.Gaps) { float d = a.tr.position.z - g.Z; if (d > -1 && d < g.Len + 1) { float u = Mathf.Clamp01((d + 1) / (g.Len + 2)); a.tr.position = new Vector3(a.tr.position.x, 4 * 1.6f * u * (1 - u), a.tr.position.z); return; } } a.tr.position = new Vector3(a.tr.position.x, 0, a.tr.position.z); });
            }
        }
        /// <summary>Золотой голубь удирает по дороге и сорит мамалыгой. Догнал — твоё.</summary>
        public void GoldPigeon()
        {
            var t = Bird(new Vector3(_g.X > 0 ? -1.8f : 1.8f, 1.1f, _g.Z + 13), 1.25f, true); var gold = new MeshB(); gold.Glow = 0.75f; gold.Torus(new Vector3(0, 0.95f, 0), 0.34f, 0.045f, Ui.Gold, 20, 6); var tint = new MaterialPropertyBlock(); tint.SetColor("_Color", new Color(2.5f, 1.65f, 0.28f)); foreach (var q in t.GetComponentsInChildren<MeshRenderer>()) q.SetPropertyBlock(tint); Kit.Obj("gold", t, gold.ToMesh("gold"), Kit.Clay); _gold = t; float drop = 0.2f; bool got = false; _g.Hud.Say("goldbird", 4); Sfx.Play("coo", 0.9f, 1.5f); Sfx.Play("win", 0.4f, 1.4f);
            Add(t, Vector3.zero, 9, (a, dt) =>
            {
                Flap(a.tr, a.t, 24); var p = a.tr.position; if (got) { a.tr.position = p + new Vector3(3, 9, 6) * dt; return; } if (_g.State != Mode.Run) { a.tr.position = p + new Vector3(0, 6, 9) * dt; return; } float gap = p.z - _g.Z, v = Mathf.Lerp(3.5f, 11.5f, Mathf.Clamp01((9 - gap) / 7)) * (a.t > 6.5f ? 1.9f : 1); if (!_g.Phoning) p.z += v * dt; p.x = 2.3f * Mathf.Sin(a.t * 1.7f); p.y = 1.0f + 0.25f * Mathf.Sin(a.t * 7); if (a.t > 6.5f) p.y += 7 * (a.t - 6.5f); a.tr.position = p; a.tr.rotation = Quaternion.Euler(0, 40 * Mathf.Cos(a.t * 1.7f), 0); if (!Calm) Fx.Spark(p, 1, Ui.Gold, 2, 0.10f);
                if ((drop -= dt) < 0 && a.t < 6.5f && !_g.Plan.InGap(p.z, 1)) { drop = 0.34f; _g.AddCoin(new Vector3(p.x, 0, p.z)); } if (a.t < 6.6f && Mathf.Abs(p.z - _g.Z) < 1.5f && Mathf.Abs(p.x - _g.X) < 1.2f && _g.Y < 2.4f) { got = true; _g.AddCoins(25); Fx.Confetti(p, 40, 7); Fx.Text(p + Vector3.up, "+" + 25 * _g.CoinWorth + " " + Loc.Mama, Ui.Gold, 1.2f, 1.2f); Sfx.Play("win", 0.8f, 1.2f); Haptics.Heavy(); _g.Hud.Say("goldbird_ok", 4); }
            });
        }
        Transform _gold; /// <summary>Где золотой голубь — для автоигрока.</summary>
        public Vector3? Gold => _gold ? _gold.position : (Vector3?)null;
        /// <summary>Сосед запускает ракету со двора. Она почти взлетает.</summary>
        public void Launch()
        {
            int s = OpenSide(); bool run = _g.State == Mode.Run; var t = New("rocket", new Vector3(s * 8.6f, Track.GY, _g.Z + 58)); if (Slots.Has("rocket")) Kit.Obj("r", t, Slots.Solo("rocket"), Kit.Clay).transform.localScale = Vector3.one * 1.3f; else Kit.Obj("r", t, Toys.House(), Kit.Clay); var f = new MeshB(); f.Glow = 1; f.Lathe(Vector3.zero, new[] { new Vector2(0.02f, -4), new Vector2(0.6f, -2), new Vector2(0.8f, -0.8f), new Vector2(0.5f, 0) }, Palette.Hex(0xFFB347), 12); var fire = Kit.Obj("fire", t, f.ToMesh("fire"), Kit.Clay, new Vector3(0, 0.4f, 0), false).transform; _g.Hud.Say("launch", 2); Sfx.Play("cannon", 0.4f, 0.6f); float puff = 0;
            Add(t, new Vector3(0, 0, run ? 6.5f : 0), 7, (a, dt) => { float up = Mathf.Max(0, a.t - 0.9f), p = a.tr.position.x; fire.localScale = new Vector3(1, 0.7f + 0.4f * Mathf.PerlinNoise(a.t * 13, 0), 1); a.tr.position = new Vector3(p + (up > 2.2f ? s * 5 * (up - 2.2f) * dt : 0), Track.GY + 1.5f * up * up, a.tr.position.z); a.tr.rotation = Quaternion.Euler(0, a.t * 40, up > 2.2f ? -s * 16 * (up - 2.2f) : 1.2f * Mathf.Sin(a.t * 30)); if ((puff -= dt) < 0 && a.t < 2.4f) { puff = 0.09f; Fx.Dust(new Vector3(p, Track.GY + 0.2f, a.tr.position.z), 6, 8, 2.4f); } });
        }
        /// <summary>«Осталось 1 %». Телефон врёт. Наверное.</summary>
        public void Battery()
        {
            if (Calm) return; var g = Ui.Group(_ui, new Vector2(0, 260), "battery"); Ui.Pane(g, Vector2.zero, new Vector2(700, 360), 56, 58, true); new Label(g, "🔋", new Vector3(0, 98, 0), 110, Color.white, Color.clear, 0, true, 62); var t = Ui.Text(g, Loc.T("Остался 1 %", "1% battery left"), new Vector2(0, 8), 56, Color.white, 62, 620); bool done = false; Action close = () => { if (done) return; done = true; Tween.Go(0.2f, k => { if (g) g.localScale = new Vector3(1 - k, 1 - k, 1); }, () => { if (g) Ui.Destroy(g); }); };
            new Btn(g, new Vector2(-160, -100), new Vector2(290, 92), Loc.T("ПОТЕРПИТ", "IT'LL HOLD"), Ui.Green, () => { _g.AddCoins(3); Sfx.Coin(); close(); }, 62, 42, null, 30); new Btn(g, new Vector2(160, -100), new Vector2(290, 92), Loc.T("ПОДУТЬ", "BLOW ON IT"), Ui.Dim, () => { _g.AddCoins(5); Sfx.Play("good", 0.6f); t.Set(Loc.T("Стало 2 %. Спасибо", "It's 2% now. Thanks")); Tween.Go(0.01f, k => { }, close, 0.9f); }, 62, 42, null, 30);
            Sfx.Play("notif", 0.6f, 0.7f); Haptics.Light(); Tween.Go(0.22f, k => { if (g && !done) { float q = Ease.Back(k); g.localScale = new Vector3(q, q, 1); } }); Tween.Go(0.01f, k => { }, close, 3.4f);
        }
        public void Chaser()
        {
            int s = FreeSide(); var b = new Body(_world, RedView.Red, 1); b.Scale = 1.5f; Kit.Obj("face", b.HeadT, Face.Plain(0), Kit.Clay, Vector3.zero, false); b.tr.position = new Vector3(s * 6.6f, Track.GY, _g.Z - 7); b.Play(Clip.Run, 0, 1.25f); new Label(b.tr, Loc.T("ГДЕ МОЙ ЗАКАЗ?!", "WHERE'S MY ORDER?!"), new Vector3(0, 2.15f, 0), 0.5f, Color.white, Palette.Hex(0x9E1329), 0.36f, false, 3, 2.6f); Add(b.tr, new Vector3(0, 0, _g.State == Mode.Run ? 15.5f : 9), 3.6f, (a, dt) => b.Tick(dt)); _g.Hud.Say("chase", 1);
        }
        public void Balloon()
        {
            int s = _r.Sign; var t = New("balloon", new Vector3((_g.State == Mode.Roam ? _g.X : 0) + s * 4.6f, _g.State == Mode.Roam ? Track.GY : -3.5f, _g.Z + 27)); Kit.Obj("b", t, Toys.Balloon(_r.Pick(new[] { 0xD63A48, 0xF0B429, 0x2FA7C9, 0x8E5FC9 })), Kit.Clay);
            new Label(t, _r.Pick(Thoughts), new Vector3(0, 1.5f, -1.15f), 0.42f, Color.white, Palette.Hex(0x1B2440), 0.36f, false, 3, 1.9f); Add(t, new Vector3(0, 1.7f, 0), 6, (a, dt) => a.tr.rotation = Quaternion.Euler(0, 0, Mathf.Sin(a.t * 1.6f) * 7));
        }
    }
}
