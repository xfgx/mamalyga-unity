using System;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public sealed class UnityJson : ISaveSerializer { public string ToJson(SaveData d) => JsonUtility.ToJson(d); public SaveData FromJson(string j) => JsonUtility.FromJson<SaveData>(j); }

    /// <summary>Точка входа: сцена не нужна, всё создаётся при запуске. Один MonoBehaviour на всю игру — порядок кадра явный.</summary>
    public sealed class App : MonoBehaviour
    {
        public static App I; public SaveService Saves; public SaveData Save => Saves.Data; public Cam Cam; public Round Round; public AutoPlay Bot; public Menu Menu { get; private set; } Transform _result, _pause, _iris, _set; DonateBox _box; public Phone Phone { get; private set; } bool _begun; public bool Paused => _pause != null; public bool Busy => _pause || _set || _box != null && _box.Open || Phone.Open && Round.State == Mode.Ready; public DonateBox Box => _box; Tab _tab;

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
        public void Step(float raw)
        {
            Clock.Tick(raw); Bot?.Tick(); Touch1.Tick(); if (Ui.Fit() && Round != null && Round.State == Mode.Ready && !_begun) BuildMenu(_tab);
            if (Phone.Over(Touch1.Start) && (Touch1.Held || Touch1.Up)) { Phone.Press(Touch1.Down, Touch1.Up); Touch1.Mute(); } else if ((Touch1.Down || Touch1.Up) && Ui.Press(Touch1.Pos, Touch1.Down, Touch1.Up, _pause ? _pause : _set)) Touch1.Eat(); Phone.Tick(); Player.Tick(); Ui.Tick(); Tween.Tick(); Sfx.Tick(); Cam.Lift = Round != null && Round.State == Mode.Ready ? 0 : 20 * (Phone.Rise + (Phone.Rise > 0 ? 60 : 0)) / Ui.H; Shader.SetGlobalFloat("_Beat", Sfx.Beat); Kit.SkyTick();
            if (Round != null) { if (Menu != null) { _tab = Menu.Tab; Menu.Tick(Busy || AnyPressed() || Round.Adhd.AdOpen); } Round.Tick(); Bars(Round.State == Mode.Gig && !Round.Adhd.Showing); Cam.Sway = Round.State == Mode.Gig || Round.State == Mode.Hang ? 1 : Round.State == Mode.Roam ? 0.45f : 0.25f; } _box?.Tick(); Toasts(); if (_vip > 0 && (_vip -= Clock.Udt) <= 0 && Round != null) Round.DropHat(); Cam.Tick();
        }
        static bool AnyPressed() { foreach (var b in Ui.Buttons) if (b.Pressed) return true; return false; }
        void Update() => Step(Time.unscaledDeltaTime);

        // ================================================================= забег
        /// <summary>Построить уровень; go — сразу бежать, без меню.</summary>
        public void NewRound(bool go = false)
        {
            if (Menu != null) { Menu.Destroy(); Menu = null; } Round?.Destroy(); if (_result) { Ui.Destroy(_result); _result = null; } Tween.Clear(); _begun = false; Fade = 0; Clock.Reset(); Sfx.MusicRate = 1; Round = new Round(this, LevelGenerator.Make(Save.level, Save.seed + Save.level * 17)); if (go) { _tab = Tab.Home; Start_(); } else { Sfx.Track("music"); BuildMenu(_tab); }
        }
        public void Begin() { if (_begun || Round.State != Mode.Ready || Busy) return; if (Menu != null) { Menu.Close(); Menu = null; } Round.Dress(Save.skin); Start_(); }
        void Start_() { _begun = true; Save.runs++; Round.Begin(); }
        void BuildMenu(Tab t) { Menu?.Destroy(); Menu = new Menu(this, t); Menu.Cam(Cam, new Vector3(Round.X, 0, Round.Z), true); }
        public void MenuCam(Cam c, Vector3 p, bool snap) { if (Menu != null) Menu.Cam(c, p, snap); else { c.Set(p + new Vector3(0.35f, 1.35f, -5.6f), p + new Vector3(0, 0.8f, 0), 40, 6); if (snap) c.Snap(); } }

        // ================================================================= чему игрок научился и что с ним случилось
        readonly float[] _learn = new float[16];
        /// <summary>Засчитать навык; дробное amount копится, чтобы за одну сцену не «выучить» лишнего.</summary>
        public void Learn(int id, float amount = 1) { _learn[id] += amount; if (_learn[id] < 1) return; _learn[id] = 0; Save.Learn(id); }
        readonly Queue<Feat> _toasts = new Queue<Feat>(); Transform _toast; float _toastT; /// <summary>Сверху уже висит достижение.</summary>
        public bool Toasting => _toast;
        public void Give(Feat f) { if (Save.Has(f)) return; Save.feats |= 1L << (int)f; Save.coins += 10; _toasts.Enqueue(f); }
        /// <summary>Достижения — узкая плашка сверху, по одной.</summary>
        bool Phoning() => Phone.Open && Round.State != Mode.Ready;
        void Toasts()
        {
            float dt = Clock.Udt; bool home = Menu != null && Menu.Tab == Tab.Home && !Phone.Open; _toastT -= dt; if (_toast) { if (home) _toastT = Mathf.Min(_toastT, 0.2f); // на главной сверху название игры: достижение подождёт
                if (_toastT < 0) { Ui.Destroy(_toast); _toast = null; _toastT = 1.4f; return; } float k = Mathf.Min(1, Mathf.Min((1.8f - _toastT) * 5, _toastT * 5)); _toast.localPosition = new Vector3(0, Mathf.Lerp(Ui.Top + 160, Ui.Top - 172, Ease.Out(k)), 0); return; }
            if (_toastT > 0 || _toasts.Count == 0 || Round == null || Round.State == Mode.Gig || Round.State == Mode.Leap || Round.Adhd.Showing || Round.Hud.Titled || Phoning() || home || Busy) return; var f = Feats.All[(int)_toasts.Dequeue()]; _toastT = 1.8f; _toast = Ui.Group(Ui.Root, new Vector2(0, Ui.Top + 160), "toast"); Ui.Rect(_toast, Vector2.zero, new Vector2(720, 100), 50, Palette.Hex(0x16305F, 0.88f), 400); new Label(_toast, "🏆", new Vector3(-305, 2, 0), 64, Ui.Gold, Palette.Hex(0x7A4A00), 0.14f, true, 402); Ui.Text(_toast, f.name, new Vector2(-250, 19), 42, Ui.Gold, 402, -460, -1); Ui.Text(_toast, f.about, new Vector2(-250, -23), 32, Color.white, 402, -480, -1); Ui.Text(_toast, "+10 " + Loc.Mama, new Vector2(285, 2), 40, Color.white, 402, -130); Sfx.Play("feat", 0.5f);
        }
        float _vip; public void Vip(float sec) { _vip = sec; Round.Mutate(Mut.Crown); }

        // ================================================================= окна
        public void Buy(DonateItem d) { if (Busy) return; _box = new DonateBox(this, d); }
        public void Settings() { if (Busy) return; Panel(ref _set, Loc.T("НАСТРОЙКИ", "SETTINGS"), false); }
        public void Pause() { if (Busy || Round.Adhd.AdOpen) return; Clock.Paused = true; Panel(ref _pause, Loc.T("ПАУЗА", "PAUSED"), true); }
        Transform Window(string title, float h) { var g = Ui.Group(Ui.Root, Vector2.zero, "panel"); Ui.Rect(g, Vector2.zero, new Vector2(Ui.W + 120, Ui.H + 200), 0, new Color(0, 0.08f, 0.3f, 0.6f), 300); Ui.Rect(g, new Vector2(0, -14), new Vector2(920, h), 70, Palette.Hex(0xA9CDF2), 301); Ui.Rect(g, Vector2.zero, new Vector2(920, h), 70, Ui.Panel, 302); Ui.Stroke(g, title, new Vector2(0, h * 0.5f - 105), 100, Color.white, Palette.Hex(0x1548A8), 303, 840); Tween.Go(0.2f, k => { if (g) { float s = 0.8f + 0.2f * Ease.Back(k); g.localScale = new Vector3(s, s, 1); } }); return g; }
        void Panel(ref Transform slot, string title, bool pause)
        {
            var g = slot = Window(title, 1230); Toggle(g, 340, "🔊 " + Loc.T("ЗВУК", "SOUND"), () => Save.sound, v => Save.sound = v); Toggle(g, 180, "📳 " + Loc.T("ВИБРАЦИЯ", "VIBRATION"), () => Save.haptics, v => Save.haptics = v); Toggle(g, 20, "🧠 " + Loc.T("СДВГ-РЕЖИМ", "ADHD MODE"), () => !Save.calm, v => Save.calm = !v); Ui.Text(g, Loc.T("выключи, если рябит в глазах", "turn off if it's too much"), new Vector2(0, -82), 38, Palette.Hex(0x7A93B8), 303, 780);
            if (pause) { new Btn(g, new Vector2(0, -210), new Vector2(780, 140), "🏠 " + Loc.T("В МЕНЮ", "TO MENU"), Palette.Hex(0x8FA3C7), () => { Close(); _tab = Tab.Home; NewRound(); }, 310, 62); new Btn(g, new Vector2(-205, -430), new Vector2(380, 170), Loc.T("ЗАНОВО", "RESTART"), Ui.Red, () => { Close(); NewRound(true); }, 310, 66); new Btn(g, new Vector2(205, -430), new Vector2(380, 170), Loc.T("ДАЛЬШЕ", "RESUME"), Ui.Green, Close, 310, 66); }
            else { new Btn(g, new Vector2(0, -210), new Vector2(780, 140), Loc.T("ЯЗЫК: РУССКИЙ", "LANGUAGE: ENGLISH"), Palette.Hex(0xA05CFF), SwitchLang, 310, 62); new Btn(g, new Vector2(0, -430), new Vector2(560, 170), Loc.T("ГОТОВО", "DONE"), Ui.Green, Close, 310, 74); }
        }
        public void SwitchLang() { Save.lang = Loc.En ? "ru" : "en"; Language(); Player.Fill(); Phone.Destroy(); Phone = new Phone(this); Give(Feat.Lang); Saves.Save(); Close(); NewRound(); Settings(); }
        void Toggle(Transform g, float y, string name, Func<bool> get, Action<bool> set) { Btn b = null; Action upd = () => { b.Title.Set(name + ": " + (get() ? Loc.T("ВКЛ", "ON") : Loc.T("ВЫКЛ", "OFF"))); b.SetDim(!get()); }; b = new Btn(g, new Vector2(0, y), new Vector2(780, 140), "", Ui.Cyan, () => { set(!get()); ApplySettings(); Saves.Save(); upd(); }, 310, 62); upd(); }
        void Close() { if (_set) { Ui.Destroy(_set); _set = null; } if (_pause) { Ui.Destroy(_pause); _pause = null; Clock.Paused = false; } }
        int _tp; public void Trophies() { if (Busy) return; Trophy(); }
        void Trophy()
        {
            if (_set) Ui.Destroy(_set); const int N = 7; int pages = (Feats.All.Length + N - 1) / N; var g = _set = Window("🏆 " + Save.FeatCount + "/" + Feats.All.Length, 1500); var ord = new List<int>(); for (int k = 0; k < 2; k++) for (int i = 0; i < Feats.All.Length; i++) if (Save.Has((Feat)i) == (k == 0)) ord.Add(i); for (int i = 0; i < N; i++) { int n = _tp * N + i; if (n >= ord.Count) break; n = ord[n]; bool has = Save.Has((Feat)n); var r = Ui.Group(g, new Vector2(0, 500 - i * 142)); Ui.Rect(r, Vector2.zero, new Vector2(820, 126), 34, has ? Palette.Hex(0xFFF1C2) : Palette.Hex(0xE3ECF7), 303); new Label(r, has ? "🏆" : "🔒", new Vector3(-345, 2, 0), 70, has ? Ui.Gold : Palette.Hex(0xA9BAD3), has ? Palette.Hex(0x7A4A00) : Color.white, 0.10f, true, 305); Ui.Text(r, Feats.All[n].name, new Vector2(-280, 24), 46, has ? Ui.Ink : Palette.Hex(0x8FA3C7), 305, -660, -1); Ui.Text(r, has ? Feats.All[n].about.ToString() : "…", new Vector2(-280, -26), 34, Palette.Hex(0x7A93B8), 305, -660, -1); }
            for (int s = -1; s <= 1; s += 2) { int k = s; new Btn(g, new Vector2(s * 340, -640), new Vector2(150, 130), s < 0 ? "◀" : "▶", Palette.Hex(0x2F7BF2), () => { _tp = (_tp + k + pages) % pages; Trophy(); }, 310, 66); } new Btn(g, new Vector2(0, -640), new Vector2(460, 140), Loc.T("ЯСНО", "GOT IT"), Ui.Green, Close, 310, 70);
        }

        // ================================================================= итоги
        /// <summary>Чем занимался вместо бега — одной строкой.</summary>
        string Summary()
        {
            var s = Round.St; var l = new List<string>(); void A(int n, string t) { if (n > 0) l.Add(t + " " + n); } A(s.Served, Loc.T("выдано", "served")); A(s.Knocked, Loc.T("сбито", "knocked")); A(s.Beers, Loc.T("посидели", "hangouts")); A(s.Fish, Loc.T("рыба?", "fish?")); A(s.Slices, Loc.T("кусков", "slices")); A(s.Dances, Loc.T("танцев", "dances")); A(s.Roams, Loc.T("прогулок", "walks")); A(s.Jumps, Loc.T("прыжков", "jumps")); while (l.Count > 3) l.RemoveAt(l.Count - 1); return l.Count == 0 ? Loc.T("дел сделано: 0. красиво", "things done: 0. beautiful") : string.Join(" · ", l);
        }
        void Buttons(Transform g, string next) { new Btn(g, new Vector2(-418, Ui.Bottom + 190), new Vector2(190, 200), "🏠", Palette.Hex(0x2F7BF2), () => Next(false), 90, 96); new Btn(g, new Vector2(105, Ui.Bottom + 190), new Vector2(780, 200), next, Ui.Green, () => Next(true), 90, 100).Pulse = true; }
        public void ShowResult()
        {
            int c = Round.St.Coins, m = Mathf.Max(1, Round.Mult), pay = Economy.Payout(c, m, Save.incomeLvl); Round.Payout = pay; Save.coins += pay; int lvl = Save.level; Save.level++; Save.bestMult = Mathf.Max(Save.bestMult, m); Saves.Save(); Round.Hud.Show(false);
            var g = _result = Ui.Group(Ui.Root, Vector2.zero, "result"); Ui.Stroke(g, Loc.T("УРОВЕНЬ " , "LEVEL ") + lvl + Loc.T(" ПРОЙДЕН!", " DONE!"), new Vector2(0, Ui.Top - 130), 96, Color.white, Palette.Hex(0x1548A8), 80, 1020); var card = Ui.Group(g, new Vector2(0, Ui.Bottom + 490)); Ui.Rect(card, new Vector2(0, -12), new Vector2(940, 300), 60, Palette.Hex(0x0F3B8C), 80); Ui.Rect(card, Vector2.zero, new Vector2(940, 300), 60, Palette.Hex(0x3F8CFF), Palette.Hex(0x2468E0), 81); Ui.Stroke(card, c + " " + Loc.Mama + " × " + m + (Save.incomeLvl > 0 ? " × " + Economy.Income(Save.incomeLvl).ToString("0.##") : ""), new Vector2(0, 94), 60, Palette.Hex(0xCFE6FF), Palette.Hex(0x0F3B8C), 83, 840); var sum = Ui.Stroke(card, "+0", new Vector2(0, 0), 124, Ui.Gold, Palette.Hex(0x0F3B8C), 83, 820); Ui.Text(card, Summary(), new Vector2(0, -104), 38, Palette.Hex(0xCFE6FF), 83, 880);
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
            if (_iris == null) { var m = new MeshB(); m.RingXY(1, 40, Palette.Hex(0x0E3F9E), 56); var s = new Shape(Ui.Root, Vector2.zero, m, 900); _iris = s.tr; } _iris.gameObject.SetActive(true); float R = Mathf.Sqrt(540 * 540 + Ui.H * Ui.H * 0.25f) + 20; Tween.Go(dur, k => { float r = Mathf.Max(0.5f, Mathf.Lerp(open ? 0 : R, open ? R : 0, Ease.InOut(k))); float o = Mathf.Max(r, 60); _iris.localScale = new Vector3(o, o, 1); IrisHole(r / o); }, () => { if (open) _iris.gameObject.SetActive(false); done?.Invoke(); });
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
        float _hole = 1; void IrisHole(float h) { if (Mathf.Abs(h - _hole) < 0.001f) return; _hole = h; var b = new MeshB(); b.RingXY(h, 40, Palette.Hex(0x0E3F9E), 56); b.Fill(_iris.GetComponent<MeshFilter>().sharedMesh); }

        void OnApplicationPause(bool p) { OwnMusic.Hold(p); if (p) { Saves.Save(); if (Round != null && Round.State != Mode.Ready && Round.State != Mode.Result && Round.State != Mode.Dead && Bot == null) Pause(); } }
    }
}
