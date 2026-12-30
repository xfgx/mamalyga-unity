using System;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public sealed class UnityJson : ISaveSerializer { public string ToJson(SaveData d) => JsonUtility.ToJson(d); public SaveData FromJson(string j) => JsonUtility.FromJson<SaveData>(j); }

    /// <summary>Точка входа: сцена не нужна, всё создаётся при запуске. Один MonoBehaviour на всю игру — порядок кадра явный.</summary>
    public sealed partial class App : MonoBehaviour
    {
        public static App I; public SaveService Saves; public SaveData Save => Saves.Data; public Cam Cam; public Round Round; public AutoPlay Bot; public Menu Menu { get; private set; } Transform _result, _pause, _iris, _set; DonateBox _box; public Phone Phone { get; private set; } bool _begun; public bool Paused => _pause != null; public bool Busy => _pause || _set || _box != null && _box.Open || Opening != null || Phone.Open && Round.State == Mode.Ready; public DonateBox Box => _box; Tab _tab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (I != null) return; foreach (var c in FindObjectsOfType<Camera>()) Destroy(c.gameObject); new GameObject("App").AddComponent<App>(); }

        void Awake()
        {
            I = this; DontDestroyOnLoad(gameObject); Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; Screen.orientation = ScreenOrientation.Portrait;
            Bot = AutoPlay.FromArgs(); Saves = new SaveService(System.IO.Path.Combine(Application.persistentDataPath, Bot != null ? "auto_save.json" : "mamalyga2.json"), new UnityJson()); if (Bot != null) Saves.Data = Bot.StartSave(); if (Save.seed <= 1) Save.seed = Math.Abs((int)(DateTime.Now.Ticks % 1000000)) + 2; if (Bot != null) Save.seed = 7; Language();
            var sun = new GameObject("sun"); sun.transform.SetParent(transform, false); sun.transform.rotation = Quaternion.Euler(54, 62, 0); var l = sun.AddComponent<Light>(); Kit.Sun = sun.transform; l.type = LightType.Directional; l.color = Color.white; l.intensity = 1; l.shadows = LightShadows.Soft; l.shadowStrength = 1; l.shadowBias = 0.03f; l.shadowNormalBias = 0.3f;
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 46; QualitySettings.shadowCascades = 1; QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowProjection = ShadowProjection.CloseFit; QualitySettings.antiAliasing = 4; QualitySettings.vSyncCount = 0;
            Tex.Load(); Cam = new Cam(transform); Ui.Init(transform); Fx.Init(transform, Cam.C); Sfx.Init(gameObject); ApplySettings(); Player.Init(this); Phone = new Phone(this); NewRound(); if (Bot != null) Bot.Init(this);
        }
        void ApplySettings() { Sfx.On = Save.sound; Haptics.On = Save.haptics; Cam.Calm = Save.calm; }
        /// <summary>Язык: что выбрал игрок, иначе — по телефону.</summary>
        void Language() { var l = Application.systemLanguage; Loc.En = Save.lang == "en" || Save.lang == "" && l != SystemLanguage.Russian && l != SystemLanguage.Ukrainian && l != SystemLanguage.Belarusian; }

        /// <summary>Один кадр. Порядок: время → ввод → интерфейс → игра → камера.</summary>
        int _trash;
        public void Step(float raw)
        {
            if (_trash > 0 && --_trash == 0) Resources.UnloadUnusedAssets(); // сетки прошлого уровня
            Clock.Tick(raw); Bot?.Tick(); Touch1.Tick(); if (Ui.Fit() && Round != null && Round.State == Mode.Ready && !_begun) BuildMenu(_tab);
            if (Phone.Over(Touch1.Start) && (Touch1.Held || Touch1.Up)) { Phone.Press(Touch1.Down, Touch1.Up); Touch1.Mute(); } else if ((Touch1.Down || Touch1.Up) && Ui.Press(Touch1.Pos, Touch1.Down, Touch1.Up, _pause ? _pause : _set)) Touch1.Eat(); Phone.Tick(); Player.Tick(); Ui.Tick(); Tween.Tick(); Sfx.Tick(); Cam.Lift = Round != null && Round.State == Mode.Ready ? 0 : 20 * (Phone.Rise + (Phone.Rise > 0 ? 60 : 0)) / Ui.H; Shader.SetGlobalFloat("_Beat", Sfx.Beat); Kit.SkyTick();
            if (Round != null) { if (Menu != null) { _tab = Menu.Tab; Menu.Tick(Busy || AnyPressed() || Round.Adhd.AdOpen); } Round.Tick(); Bars(Round.Cine && !Round.Adhd.Showing); Cam.Sway = Round.State == Mode.Gig || Round.State == Mode.Hang ? 1 : Round.State == Mode.Roam ? 0.45f : 0.25f; } _box?.Tick(); Opening?.Tick(); Toasts(); if (_vip > 0 && (_vip -= Clock.Udt) <= 0 && Round != null) Round.DropHat(); Cam.Tick();
        }
        static bool AnyPressed() { foreach (var b in Ui.Buttons) if (b.Pressed) return true; return false; }
        void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Back(); Step(Time.unscaledDeltaTime); }
        /// <summary>Системная «назад»: закрывает то, что сверху; на бегу — пауза, из главного меню — выход.</summary>
        public void Back()
        {
            if (Round == null || _busy) return; if (Phone.Open) Phone.Show(false); else if (_box != null && _box.Open) _box.Close(); else if (Opening != null) { if (Opening.Opened) EndUnpack(false, 0); } else if (_set || _pause) Close(); else if (Round.State == Mode.Result || Round.State == Mode.Dead) { if (_result) Next(false); } else if (Menu == null) Pause(); else if (Menu.Tab != Tab.Home) Menu.Open(Tab.Home); else { Saves.Save(); Application.Quit(); }
        }

        // ================================================================= забег
        /// <summary>Построить уровень; go — сразу бежать, без меню.</summary>
        public void NewRound(bool go = false)
        {
            Opening?.Destroy(); Opening = null; if (Menu != null) { Menu.Destroy(); Menu = null; } Round?.Destroy(); if (_result) { Ui.Destroy(_result); _result = null; } Tween.Clear(); _begun = false; Fade = 0; Clock.Reset(); Sfx.MusicRate = 1; _trash = 2; Round = new Round(this, LevelGenerator.Make(Save.level, Save.seed + Save.level * 17)); if (go) { _tab = Tab.Home; Start_(); } else { Sfx.Track("music"); BuildMenu(_tab); }
        }
        public void Begin() { if (_begun || Round.State != Mode.Ready || Busy) return; if (Menu != null) { Menu.Close(); Menu = null; } Round.Dress(Save.skin); Start_(); }
        void Start_() { _begun = true; Save.runs++; Round.Begin(); }
        void BuildMenu(Tab t) { Menu?.Destroy(); Menu = new Menu(this, t); Menu.Cam(Cam, new Vector3(Round.X, 0, Round.Z), true); Morning(); }
        public void MenuCam(Cam c, Vector3 p, bool snap) { if (Opening != null) Opening.Cam(c); else if (Menu != null) Menu.Cam(c, p, snap); else { c.Set(p + new Vector3(0.35f, 1.35f, -5.6f), p + new Vector3(0, 0.8f, 0), 40, 6); if (snap) c.Snap(); } }

        // ================================================================= чему игрок научился и что с ним случилось
        readonly float[] _learn = new float[32];
        /// <summary>Засчитать навык; дробное amount копится, чтобы за одну сцену не «выучить» лишнего.</summary>
        public void Learn(int id, float amount = 1) { _learn[id] += amount; if (_learn[id] < 1) return; _learn[id] = 0; Save.Learn(id); }
        readonly Queue<Feat> _toasts = new Queue<Feat>(); Transform _toast; float _toastT; /// <summary>Сверху уже висит достижение.</summary>
        public bool Toasting => _toast;
        public void Give(Feat f) { if (Save.Has(f)) return; Save.feats |= 1L << (int)f; Save.coins += 10; _toasts.Enqueue(f); }
        /// <summary>Результат места: запомнить, если лучший.</summary>
        public bool Record(GigKind g, int score, out bool first) { bool b = Records.Put(Save, g, score, out first); if (b && !first) Task(TaskKind.Records, 1); return b; }
        /// <summary>Засчитать в дела на сегодня.</summary>
        public void Task(TaskKind k, int n = 1) { int i = Tasks.Add(Save, k, n); if (i >= 0) _news.Enqueue(Tasks.Icon(k) + " " + Loc.T("дело сделано!", "task done!")); }
        readonly Queue<string> _news = new Queue<string>();
        /// <summary>Достижения — узкая плашка сверху, по одной.</summary>
        bool Phoning() => Phone.Open && Round.State != Mode.Ready;
        void Toasts()
        {
            float dt = Clock.Udt; bool home = Menu != null && Menu.Tab == Tab.Home && !Phone.Open; _toastT -= dt; if (_toast) { if (home) _toastT = Mathf.Min(_toastT, 0.2f); // на главной сверху название игры: достижение подождёт
                if (_toastT < 0) { Ui.Destroy(_toast); _toast = null; _toastT = 1.4f; return; } float k = Mathf.Min(1, Mathf.Min((1.8f - _toastT) * 5, _toastT * 5)); _toast.localPosition = new Vector3(0, Mathf.Lerp(Ui.Top + 160, Ui.Top - 172, Ease.Out(k)), 0); return; }
            if (_toastT <= 0 && _toasts.Count == 0 && _news.Count > 0 && Round != null && Round.State == Mode.Run && !Round.Adhd.Showing && !Round.Hud.Titled && !Phoning() && !home && !Busy) { _toastT = 1.8f; _toast = Ui.Group(Ui.Root, new Vector2(0, Ui.Top + 160), "toast"); Ui.Pane(_toast, Vector2.zero, new Vector2(560, 96), 48, 398, true); Ui.Text(_toast, _news.Dequeue(), Vector2.zero, 48, Ui.Gold, 402, -500); Sfx.Play("feat", 0.5f, 1.2f); return; }
            if (_toastT > 0 || _toasts.Count == 0 || Round == null || Round.State == Mode.Gig || Round.State == Mode.Leap || Round.Adhd.Showing || Round.Hud.Titled || Phoning() || home || Busy) return; var f = Feats.All[(int)_toasts.Dequeue()]; _toastT = 1.8f; _toast = Ui.Group(Ui.Root, new Vector2(0, Ui.Top + 160), "toast"); Ui.Pane(_toast, Vector2.zero, new Vector2(720, 104), 52, 398, true); new Label(_toast, "🏆", new Vector3(-303, 0, 0), 76, Color.white, Color.clear, 0, true, 402); Ui.Text(_toast, f.name, new Vector2(-250, 19), 42, Ui.Gold, 402, -460, -1); Ui.Text(_toast, f.about, new Vector2(-250, -23), 32, Color.white, 402, -480, -1); Ui.Text(_toast, "+10 " + Loc.Mama, new Vector2(285, 2), 40, Color.white, 402, -130); Sfx.Play("feat", 0.5f);
        }
        float _vip; public void Vip(float sec) { _vip = sec; Round.Mutate(Mut.Crown); }

        // ================================================================= окна
        public void Buy(DonateItem d) { if (Busy) return; _box = new DonateBox(this, d); }
        public void Settings() { if (Busy) return; Panel(ref _set, Loc.T("НАСТРОЙКИ", "SETTINGS"), false); }
        public void Pause() { if (Busy || Round.Adhd.AdOpen) return; Clock.Paused = true; Panel(ref _pause, Loc.T("ПАУЗА", "PAUSED"), true); }
        Transform Window(string title, float h) { var g = Ui.Group(Ui.Root, Vector2.zero, "panel"); var n = Ui.Night; Ui.Rect(g, Vector2.zero, new Vector2(Ui.W + 400, Ui.H + 700), 0, new Color(n.r, n.g, n.b, 0.62f), new Color(n.r, n.g, n.b, 0.80f), 300); Ui.Pane(g, Vector2.zero, new Vector2(920, h), 60, 301, true); Ui.Text(g, title, new Vector2(-385, h * 0.5f - 100), 74, Color.white, 304, -770, -1); Tween.Go(0.22f, k => { if (g) { float s = 0.92f + 0.08f * Ease.Back(k); g.localScale = new Vector3(s, s, 1); } }); return g; }
        void Panel(ref Transform slot, string title, bool pause)
        {
            var g = slot = Window(title, 1130); Toggle(g, 310, "🔊", Loc.T("Звук", "Sound"), null, () => Save.sound, v => Save.sound = v); Toggle(g, 150, "📳", Loc.T("Вибрация", "Vibration"), null, () => Save.haptics, v => Save.haptics = v); Toggle(g, -10, "🧠", Loc.T("СДВГ-режим", "ADHD mode"), Loc.T("выключи, если рябит в глазах", "turn off if it's too much"), () => !Save.calm, v => Save.calm = !v);
            if (pause) { new Btn(g, new Vector2(0, -190), new Vector2(780, 128), "🏠  " + Loc.T("В МЕНЮ", "TO MENU"), Ui.Dim, () => { Close(); _tab = Tab.Home; NewRound(); }, 310, 54); new Btn(g, new Vector2(-205, -410), new Vector2(370, 160), Loc.T("ЗАНОВО", "RESTART"), Ui.Dim, () => { Close(); NewRound(true); }, 310, 60); new Btn(g, new Vector2(205, -410), new Vector2(370, 160), Loc.T("ДАЛЬШЕ", "RESUME"), Ui.Main, Close, 310, 62); }
            else { new Btn(g, new Vector2(0, -190), new Vector2(780, 128), Loc.T("ЯЗЫК: РУССКИЙ", "LANGUAGE: ENGLISH"), Ui.Dim, SwitchLang, 310, 54); new Btn(g, new Vector2(0, -410), new Vector2(780, 160), Loc.T("ГОТОВО", "DONE"), Ui.Main, Close, 310, 70); }
        }
        public void SwitchLang() { Save.lang = Loc.En ? "ru" : "en"; Language(); Player.Fill(); Phone.Destroy(); Phone = new Phone(this); Give(Feat.Lang); Saves.Save(); Close(); NewRound(); Settings(); }
        /// <summary>Строка настройки: иконка, название и переключатель; нажимается вся строка.</summary>
        void Toggle(Transform g, float y, string icon, string name, string about, Func<bool> get, Action<bool> set)
        {
            var r = Ui.Group(g, new Vector2(0, y), "toggle"); Shape on = null; Transform knob = null; float k = get() ? 1 : 0; void Put(float v) { knob.localPosition = new Vector3(285 + 38 * (v * 2 - 1), 0, 0); on.Alpha = v; }
            new Btn(r, Vector2.zero, new Vector2(780, 138), "", Ui.Dim, () => { set(!get()); ApplySettings(); Saves.Save(); float f = k; k = get() ? 1 : 0; Tween.Go(0.16f, q => { if (r) Put(Mathf.Lerp(f, k, Ease.Out(q))); }); }, 310, 50); new Label(r, icon, new Vector3(-318, 0, 0), 76, Color.white, Color.clear, 0, true, 315); Ui.Text(r, name, new Vector2(-250, about == null ? 0 : 20), 50, Color.white, 315, -430, -1); if (about != null) Ui.Text(r, about, new Vector2(-250, -28), 32, Ui.Soft, 315, -450, -1);
            Ui.Rect(r, new Vector2(285, 0), new Vector2(148, 72), 36, new Color(0, 0, 0, 0.42f), 315); on = Ui.Rect(r, new Vector2(285, 0), new Vector2(148, 72), 36, Color.Lerp(Ui.Main, Color.white, 0.2f), Ui.Main, 316); knob = Ui.Rect(r, Vector2.zero, new Vector2(58, 58), 29, Color.white, 317).tr; Put(k);
        }
        void Close() { if (_set) { Ui.Destroy(_set); _set = null; } if (_pause) { Ui.Destroy(_pause); _pause = null; Clock.Paused = false; } }
        int _tp = 1; public void Trophies() { if (Busy) return; Trophy(); }
        void Trophy()
        {
            if (_set) Ui.Destroy(_set); const int N = 7; int pages = (Feats.All.Length + N - 1) / N + 1; bool board = _tp == 0; var g = _set = Window(board ? Loc.T("РЕКОРДЫ", "RECORDS") : Loc.T("НАГРАДЫ", "TROPHIES"), 1500); if (board) RecordsPage(g); else Ui.Text(g, "🏆 " + Save.FeatCount + " / " + Feats.All.Length, new Vector2(385, 650), 56, Ui.Gold, 304, 0, 1); var ord = new List<int>(); for (int k = 0; k < 2; k++) for (int i = 0; i < Feats.All.Length; i++) if (Save.Has((Feat)i) == (k == 0)) ord.Add(i);
            for (int i = 0; i < N && !board; i++) { int n = (_tp - 1) * N + i; if (n >= ord.Count) break; n = ord[n]; bool has = Save.Has((Feat)n); var r = Ui.Group(g, new Vector2(0, 505 - i * 142)); Ui.Rect(r, Vector2.zero, new Vector2(820, 126), 34, has ? new Color(1, 0.78f, 0.25f, 0.20f) : new Color(1, 1, 1, 0.045f), has ? new Color(1, 0.70f, 0.18f, 0.08f) : new Color(1, 1, 1, 0.045f), 304); var ic = new Label(r, has ? "🏆" : "🔒", new Vector3(-342, 0, 0), has ? 82 : 62, Color.white, Color.clear, 0, true, 305); if (!has) ic.Alpha = 0.45f; Ui.Text(r, Feats.All[n].name, new Vector2(-272, 22), 44, has ? Color.white : Ui.Soft, 305, -650, -1); Ui.Text(r, has ? Feats.All[n].about.ToString() : "…", new Vector2(-272, -26), 34, Ui.Soft, 305, -650, -1); }
            for (int s = -1; s <= 1; s += 2) { int k = s; new Btn(g, new Vector2(s * 340, -640), new Vector2(130, 130), s < 0 ? "◀" : "▶", Ui.Dim, () => { _tp = (_tp + k + pages) % pages; Trophy(); }, 310, 60, null, 65); } new Btn(g, new Vector2(0, -640), new Vector2(490, 140), Loc.T("ЯСНО", "GOT IT"), Ui.Main, Close, 310, 66);
        }

        // ================================================================= итоги
        /// <summary>Чем занимался вместо бега — одной строкой.</summary>
        string Summary()
        {
            var s = Round.St; var l = new List<string>(); void A(int n, string t) { if (n > 0) l.Add(t + " " + n); } A(s.Served, Loc.T("выдано", "served")); A(s.Knocked, Loc.T("сбито", "knocked")); A(s.Beers, Loc.T("посидели", "hangouts")); A(s.Fish, Loc.T("рыба?", "fish?")); A(s.Slices, Loc.T("кусков", "slices")); A(s.Dances, Loc.T("танцев", "dances")); A(s.Roams, Loc.T("прогулок", "walks")); A(s.Jumps, Loc.T("прыжков", "jumps")); while (l.Count > 3) l.RemoveAt(l.Count - 1); return l.Count == 0 ? Loc.T("дел сделано: 0. красиво", "things done: 0. beautiful") : string.Join(" · ", l);
        }
        void Buttons(Transform g, string next) { new Btn(g, new Vector2(-418, Ui.Bottom + 190), new Vector2(190, 200), "🏠", Ui.Glass, () => Next(false), 90, 100); int wait = Goodies.Waiting(Save, Today); if (wait > 0) Menu.Badge(g, new Vector2(-338, Ui.Bottom + 274), wait, 95); new Btn(g, new Vector2(105, Ui.Bottom + 190), new Vector2(780, 200), next, Ui.Main, () => Next(true), 90, 96).Pulse = true; }
        public void ShowResult()
        {
            int c = Round.St.Coins, m = Mathf.Max(1, Round.Mult), pay = Economy.Payout(c, m, Save.incomeLvl, Fridge.Bonus(Save)); Round.Payout = pay; Save.coins += pay; int lvl = Save.level; Save.level++; Task(TaskKind.Levels); int xp = 8 + m / 2 + 2 * Round.St.Missions + 2 * Round.Visited; Save.bestMult = Mathf.Max(Save.bestMult, m); Round.Hud.Show(false);
            var g = _result = Ui.Group(Ui.Root, Vector2.zero, "result"); Ui.Stroke(g, Loc.T("УРОВЕНЬ " , "LEVEL ") + lvl + Loc.T(" ПРОЙДЕН!", " DONE!"), new Vector2(0, Ui.Top - 130), 92, Color.white, Ui.Night, 80, 1020); var card = Ui.Group(g, new Vector2(0, Ui.Bottom + 555)); Progress(g, xp); Saves.Save(); Ui.Air(g, Next(), new Vector2(0, Ui.Bottom + 348), 42, Color.white, 83, -980); Ui.Pane(card, Vector2.zero, new Vector2(970, 300), 56, 80, true); Ui.Stroke(card, c + " " + Loc.Mama + " × " + m + (Save.incomeLvl > 0 ? " × " + Economy.Income(Save.incomeLvl).ToString("0.##") : "") + (Fridge.Bonus(Save) > 1 ? " × " + Fridge.Bonus(Save).ToString("0.#") + " " + FridgeIcon : ""), new Vector2(0, 94), 54, Ui.Soft, new Color(0, 0, 0, 0), 83, 840, 0, 0.02f); var sum = Ui.Stroke(card, "+0", new Vector2(0, 0), 124, Ui.Gold, new Color(0, 0, 0, 0), 83, 820, 0, 0.02f); Ui.Text(card, Summary(), new Vector2(0, -104), 38, Ui.Soft, 83, -880);
            Tween.Go(0.35f, k => { if (g) card.localScale = Vector3.one * Ease.Back(k); }); int last = -1; Tween.Go(1.1f, k => { int v = (int)Mathf.Lerp(0, pay, Ease.Out(k)); if (v != last && g) { last = v; sum.Set("+" + v + " " + Loc.Mama); } }, () => { Sfx.Play("win", 0.4f, 1.2f); }, 0.35f); for (int i = 0; i < 10; i++) Tween.Go(0.01f, k => { }, () => Sfx.Coin(), 0.4f + i * 0.1f); Buttons(g, Loc.T("ДАЛЬШЕ", "NEXT"));
        }
        public void ShowDead()
        {
            int c = Round.St.Coins; Save.coins += c; Saves.Save(); Round.Hud.Show(false); var g = _result = Ui.Group(Ui.Root, Vector2.zero, "dead"); Ui.Stroke(g, Loc.T("УПАЛ", "OOPS"), new Vector2(0, Ui.Top - 300), 230, Color.white, Palette.Hex(0xB31F3A), 80); Ui.Stroke(g, Loc.T("но ", "but ") + c + " " + Loc.Mama + Loc.T(" успел съесть", " eaten on the way"), new Vector2(0, Ui.Top - 480), 64, Ui.Gold, Ui.Ink, 80, 1000); Buttons(g, Loc.T("ЕЩЁ РАЗ", "AGAIN")); Tween.Go(0.35f, k => { if (g) g.localScale = Vector3.one * Ease.Back(k); });
        }
        bool _busy; void Next(bool go) { if (_busy) return; _busy = true; Iris(false, 0.25f, () => { _busy = false; _tab = Tab.Home; NewRound(go); Iris(true, 0.3f); }); }

        /// <summary>Круглая шторка между сценами.</summary>
        public void Iris(bool open, float dur, Action done = null)
        {
            if (_iris == null) { var m = new MeshB(); m.RingXY(1, 40, Ui.Night, 56); var s = new Shape(Ui.Root, Vector2.zero, m, 900); _iris = s.tr; } _iris.gameObject.SetActive(true); float R = Mathf.Sqrt(540 * 540 + Ui.H * Ui.H * 0.25f) + 20; Tween.Go(dur, k => { float r = Mathf.Max(0.5f, Mathf.Lerp(open ? 0 : R, open ? R : 0, Ease.InOut(k))); float o = Mathf.Max(r, 60); _iris.localScale = new Vector3(o, o, 1); IrisHole(r / o); }, () => { if (open) _iris.gameObject.SetActive(false); done?.Invoke(); });
        }
        Shape _black; float _fade; Shape[] _bars; float _bar; /// <summary>Затемнение всего экрана, 0..1.</summary>
        public float Fade { get => _fade; set { _fade = Mathf.Clamp01(value); if (_black == null) _black = Ui.Rect(Ui.Root, Vector2.zero, new Vector2(Ui.W + 1400, Ui.H + 1400), 0, Color.black, 880); _black.Active = _fade > 0.002f; _black.Alpha = _fade; } }
        /// <summary>Плавно в чёрное или из чёрного.</summary>
        public System.Collections.IEnumerator FadeTo(float a, float dur) { float f = _fade, t = 0; while (t < 1) { t = Mathf.Min(1, t + (Clock.Paused ? 0 : Clock.Udt) / dur); Fade = Mathf.Lerp(f, a, Ease.InOut(t)); yield return null; } }
        /// <summary>Чёрные полосы сверху и снизу, пока идёт сцена.</summary>
        void Bars(bool on)
        {
            float g = Mathf.MoveTowards(_bar, on ? 1 : 0, Clock.Udt * 2.2f); if (g == _bar && _bars != null) return; _bar = g; if (_bars == null) { _bars = new Shape[2]; for (int i = 0; i < 2; i++) _bars[i] = Ui.Rect(Ui.Root, Vector2.zero, new Vector2(Ui.W + 1400, 1000), 0, Color.black, 12); } float h = 1000 - 150 * Ease.InOut(_bar); for (int i = 0; i < 2; i++) { _bars[i].Active = _bar > 0; float edge = i == 0 ? Ui.Top - 10 : Ui.Bottom + 10; _bars[i].tr.localPosition = new Vector3(0, (i == 0 ? 1 : -1) * (h - 1000 + 500) + edge, 0); }
        }
        /// <summary>Убрать шторку сразу: экран и так чёрный.</summary>
        public void HideIris() { if (_iris) _iris.gameObject.SetActive(false); }
        float _hole = 1; void IrisHole(float h) { if (Mathf.Abs(h - _hole) < 0.001f) return; _hole = h; var b = new MeshB(); b.RingXY(h, 40, Ui.Night, 56); b.Fill(_iris.GetComponent<MeshFilter>().sharedMesh); }

        void OnApplicationPause(bool p) { OwnMusic.Hold(p); if (p) { Saves.Save(); if (Round != null && Round.State != Mode.Ready && Round.State != Mode.Result && Round.State != Mode.Dead && Bot == null) Pause(); } }
    }
}
