using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public sealed class UnityJson : ISaveSerializer { public string ToJson(SaveData d) => JsonUtility.ToJson(d); public SaveData FromJson(string j) => JsonUtility.FromJson<SaveData>(j); }

    /// <summary>Точка входа: сцена не нужна, всё создаётся при запуске. Один MonoBehaviour на всю игру — порядок кадра явный.</summary>
    public sealed class App : MonoBehaviour
    {
        public static App I; public SaveService Saves; public SaveData Save => Saves.Data; public Cam Cam; public Round Round; public AutoPlay Bot; Transform _menu, _result, _pause, _iris, _set; Btn _bPow, _bInc, _bSkin; Label _wallet; float _uiT; bool _begun; public bool Paused => _pause != null; int _payShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (I != null) return; foreach (var c in FindObjectsOfType<Camera>()) Destroy(c.gameObject); new GameObject("App").AddComponent<App>(); }

        void Awake()
        {
            I = this; DontDestroyOnLoad(gameObject); Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; Screen.orientation = ScreenOrientation.Portrait;
            Bot = AutoPlay.FromArgs(); Saves = new SaveService(System.IO.Path.Combine(Application.persistentDataPath, Bot != null ? "auto_save.json" : "mamalyga2.json"), new UnityJson()); if (Bot != null) Saves.Data = Bot.StartSave(); if (Save.seed <= 1) Save.seed = Math.Abs((int)(DateTime.Now.Ticks % 1000000)) + 2; if (Bot != null) Save.seed = 7;
            var sun = new GameObject("sun"); sun.transform.SetParent(transform, false); sun.transform.rotation = Quaternion.Euler(54, 62, 0); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.color = Color.white; l.intensity = 1; l.shadows = LightShadows.Soft; l.shadowStrength = 1; l.shadowBias = 0.03f; l.shadowNormalBias = 0.3f;
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 46; QualitySettings.shadowCascades = 1; QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowProjection = ShadowProjection.CloseFit; QualitySettings.antiAliasing = 4; QualitySettings.vSyncCount = 0;
            Cam = new Cam(transform); Ui.Init(transform); Fx.Init(transform, Cam.C); Sfx.Init(gameObject); ApplySettings(); NewRound(); if (Bot != null) Bot.Init(this);
        }
        void ApplySettings() { Sfx.On = Save.sound; Haptics.On = Save.haptics; Cam.Calm = Save.calm; }

        /// <summary>Один кадр. Порядок: время → ввод → интерфейс → игра → камера.</summary>
        public void Step(float raw)
        {
            Clock.Tick(raw); Bot?.Tick(); Touch1.Tick(); if (Ui.Fit() && Round != null && Round.State == Mode.Ready) { BuildMenu(); }
            if ((Touch1.Down || Touch1.Up) && Ui.Press(Touch1.Pos, Touch1.Down, Touch1.Up)) Touch1.Eat(); Ui.Tick(); Tween.Tick(); Sfx.Tick(); Shader.SetGlobalFloat("_Beat", Sfx.Beat);
            if (Round != null) { if (Round.State == Mode.Ready && !Paused && _set == null && !_begun && Touch1.Held && (Touch1.Pos - Touch1.Start).magnitude > Screen.width * 0.025f && !AnyPressed()) Begin(); Round.Tick(); } MenuTick(); Cam.Tick();
        }
        static bool AnyPressed() { foreach (var b in Ui.Buttons) if (b.Pressed) return true; return false; }
        void Update() => Step(Time.unscaledDeltaTime);

        public void NewRound()
        {
            Round?.Destroy(); if (_result) { Ui.Destroy(_result); _result = null; } Tween.Clear(); _begun = false; Clock.Reset(); Sfx.MusicRate = 1; Round = new Round(this, LevelGenerator.Make(Save.level, Save.seed + Save.level * 17)); BuildMenu();
        }
        void Begin() { _begun = true; if (_menu) { var m = _menu; _menu = null; foreach (var b in Ui.Buttons) if (b.tr && b.tr.IsChildOf(m)) b.Enabled = false; Tween.Go(0.22f, k => { if (m) m.localScale = new Vector3(1 + 0.35f * k, 1 + 0.35f * k, 1); }, () => { if (m) Ui.Destroy(m); }); } Save.runs++; Round.Begin(); }

        // ================================================================= старт: играть, две прокачки, скин
        void BuildMenu()
        {
            if (_menu) Ui.Destroy(_menu); _menu = Ui.Group(Ui.Root, Vector2.zero, "menu"); float t = Ui.Top, b = Ui.Bottom; var pill = Ui.Group(_menu, new Vector2(-370, t - 60)); Ui.Rect(pill, Vector2.zero, new Vector2(300, 96), 48, new Color(0.05f, 0.25f, 0.6f, 0.55f), 20); new Label(pill, "🌽", new Vector3(-98, 2, 0), 74, Ui.Gold, Palette.Hex(0x7A4A00), 0.2f, true, 22); _wallet = Ui.Stroke(pill, Save.coins.ToString(), new Vector2(34, 2), 62, Color.white, Ui.Ink, 22, 190); new Btn(_menu, new Vector2(462, t - 60), new Vector2(104, 96), "⚡", new Color(0.24f, 0.55f, 0.95f), Settings, 20, 58, null, 34);
            Ui.Stroke(_menu, "Как играет чел из рекламы мобильных игр", new Vector2(0, t - 190), 58, Palette.Hex(0xFFE100), Label.Ink, 22, 960, 0, 0.36f); _title = Ui.Stroke(_menu, "МАМАЛЫГА", new Vector2(0, t - 400), 190, Color.white, Palette.Hex(0x1548A8), 23, 960, 0, 0.30f); _tY = t - 400; Ui.Stroke(_menu, "УРОВЕНЬ " + Save.level, new Vector2(0, t - 545), 66, Ui.Gold, Ui.Ink, 22);
            _drag = Ui.Group(_menu, new Vector2(0, b + 640)); Ui.Rect(_drag, new Vector2(0, -70), new Vector2(560, 16), 8, new Color(1, 1, 1, 0.55f), 21); Ui.Stroke(_drag, "ВЕДИ ПАЛЬЦЕМ", new Vector2(0, 62), 84, Color.white, Palette.Hex(0x1548A8), 23); _finger = new Label(_drag, "👆", new Vector3(0, -120, 0), 150, Color.white, Palette.Hex(0x1548A8), 0.26f, true, 24).tr;
            _bPow = new Btn(_menu, new Vector2(-262, b + 270), new Vector2(480, 210), "", Ui.Cyan, BuyPower, 30, 54, "-"); _bInc = new Btn(_menu, new Vector2(262, b + 270), new Vector2(480, 210), "", Ui.Green, BuyIncome, 30, 54, "-"); _bSkin = new Btn(_menu, new Vector2(0, b + 60), new Vector2(1004, 130), "", Palette.Hex(0xA05CFF), BuySkin, 30, 58); Refresh();
        }
        Label _title; float _tY; Transform _drag, _finger;
        void Refresh()
        {
            if (!_menu) return; int cp = Economy.UpgradeCost(Save.powerLvl), ci = Economy.UpgradeCost(Save.incomeLvl), cs = Economy.SkinCost(Save.OwnedCount); bool all = Save.OwnedCount >= SkinCatalog.All.Length; _wallet.Set(Save.coins.ToString()); _bPow.Title.Set("💪 МОЩНОТА"); _bPow.Sub.Set("ур. " + (Save.powerLvl + 1) + " · " + cp + " 🌽"); _bInc.Title.Set("😎 КРУТИЗНА"); _bInc.Sub.Set("ур. " + (Save.incomeLvl + 1) + " · " + ci + " 🌽"); _bSkin.Title.Set(all ? "СМЕНИТЬ СКИН" : Save.coins >= cs || Save.OwnedCount == 1 ? "🎁 СЛУЧАЙНЫЙ СКИН · " + cs + " 🌽" : "🎁 СМЕНИТЬ СКИН · НОВЫЙ ЗА " + cs);
            _bPow.SetDim(Save.coins < cp); _bInc.SetDim(Save.coins < ci); _bPow.Pulse = Save.coins >= cp; _bInc.Pulse = Save.coins >= ci; _bSkin.Pulse = !all && Save.coins >= cs;
        }
        bool Pay(int c) { if (Save.coins < c) { Sfx.Play("error", 0.6f); return false; } Save.coins -= c; Sfx.Play("good", 0.8f); Haptics.Medium(); return true; }
        void BuyPower() { if (!Pay(Economy.UpgradeCost(Save.powerLvl))) return; Save.powerLvl++; Round.St.Power = LevelGenerator.StartPower(Save.powerLvl); Round.Hero.Punch(6); Fx.Text(Round.Hero.HeadPos + Vector3.up, "+2", Color.white, 0.9f); Saves.Save(); Refresh(); }
        void BuyIncome() { if (!Pay(Economy.UpgradeCost(Save.incomeLvl))) return; Save.incomeLvl++; Fx.Confetti(Round.Hero.HeadPos, 24, 5); Saves.Save(); Refresh(); }
        void BuySkin()
        {
            int c = Economy.SkinCost(Save.OwnedCount); if (Save.OwnedCount < SkinCatalog.All.Length && Save.coins >= c) { Pay(c); int s = SkinCatalog.Roll(Save, new Rng(Save.seed + Save.runs * 7 + Save.OwnedCount)); Save.skinsOwned |= 1 << s; Save.skin = s; Fx.Confetti(Round.Hero.HeadPos, 70, 7, 1.5f); Sfx.Play("win", 0.7f); }
            else { if (Save.OwnedCount == 1) { Sfx.Play("error", 0.6f); return; } do Save.skin = (Save.skin + 1) % SkinCatalog.All.Length; while (!Save.Owns(Save.skin)); Sfx.Play("pop"); }
            Round.Dress(Save.skin); Round.Hero.Punch(7); Fx.Text(Round.Hero.HeadPos + Vector3.up, SkinCatalog.All[Save.skin].Name, Color.white, 0.8f, 1.2f); Saves.Save(); Refresh();
        }
        void MenuTick() { _uiT += Clock.Udt; if (_menu && _title != null) { float k = 1 + 0.035f * Sfx.Beat; _title.tr.localScale = new Vector3(k, k, 1); _title.tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_uiT * 2) * 1.6f); _finger.localPosition = new Vector3(Mathf.Sin(_uiT * 2.6f) * 240, -120, 0); } }

        // ================================================================= настройки и пауза
        void Settings() { if (_set) return; Panel(ref _set, "НАСТРОЙКИ", false); }
        public void Pause() { if (_pause || Round.Adhd.AdOpen) return; Clock.Paused = true; Panel(ref _pause, "ПАУЗА", true); }
        void Panel(ref Transform slot, string title, bool pause)
        {
            var g = slot = Ui.Group(Ui.Root, Vector2.zero, "panel"); Ui.Rect(g, Vector2.zero, new Vector2(Ui.W + 120, Ui.H + 200), 0, new Color(0, 0.08f, 0.3f, 0.6f), 300); Ui.Rect(g, new Vector2(0, -14), new Vector2(900, 1130), 70, Palette.Hex(0xA9CDF2), 301); Ui.Rect(g, Vector2.zero, new Vector2(900, 1130), 70, Ui.Panel, 302); Ui.Stroke(g, title, new Vector2(0, 450), 110, Color.white, Palette.Hex(0x1548A8), 303); Toggle(g, 270, "🔊 ЗВУК", () => Save.sound, v => Save.sound = v); Toggle(g, 90, "📳 ВИБРАЦИЯ", () => Save.haptics, v => Save.haptics = v); Toggle(g, -90, "🧠 СДВГ-РЕЖИМ", () => !Save.calm, v => Save.calm = !v);
            Ui.Text(g, "выключи, если рябит в глазах", new Vector2(0, -218), 38, Palette.Hex(0x7A93B8), 303); if (pause) { new Btn(g, new Vector2(-205, -390), new Vector2(380, 160), "ЗАНОВО", Ui.Red, () => { Close(); NewRound(); }, 310, 66); new Btn(g, new Vector2(205, -390), new Vector2(380, 160), "ДАЛЬШЕ", Ui.Green, Close, 310, 66); } else new Btn(g, new Vector2(0, -390), new Vector2(560, 160), "ГОТОВО", Ui.Green, Close, 310, 74); Tween.Go(0.2f, k => { if (g) { float s = 0.8f + 0.2f * Ease.Back(k); g.localScale = new Vector3(s, s, 1); } });
        }
        void Toggle(Transform g, float y, string name, Func<bool> get, Action<bool> set) { Btn b = null; Action upd = () => { b.Title.Set(name + (get() ? ": ВКЛ" : ": ВЫКЛ")); b.SetDim(!get()); }; b = new Btn(g, new Vector2(0, y), new Vector2(780, 140), "", Ui.Cyan, () => { set(!get()); ApplySettings(); Saves.Save(); upd(); }, 310, 62); upd(); }
        void Close() { if (_set) { Ui.Destroy(_set); _set = null; } if (_pause) { Ui.Destroy(_pause); _pause = null; Clock.Paused = false; } }

        // ================================================================= итоги
        public void ShowResult()
        {
            int c = Round.St.Coins, m = Mathf.Max(1, Round.Mult), pay = Economy.Payout(c, m, Save.incomeLvl); Round.Payout = pay; Save.coins += pay; int lvl = Save.level; Save.level++; Save.bestMult = Mathf.Max(Save.bestMult, m); Saves.Save(); Round.Hud.Show(false);
            var g = _result = Ui.Group(Ui.Root, Vector2.zero, "result"); Ui.Stroke(g, "УРОВЕНЬ " + lvl + " ПРОЙДЕН!", new Vector2(0, Ui.Top - 130), 96, Color.white, Palette.Hex(0x1548A8), 80, 1020); var card = Ui.Group(g, new Vector2(0, Ui.Bottom + 470)); Ui.Rect(card, new Vector2(0, -12), new Vector2(900, 250), 60, Palette.Hex(0x0F3B8C), 80); Ui.Rect(card, Vector2.zero, new Vector2(900, 250), 60, Palette.Hex(0x3F8CFF), Palette.Hex(0x2468E0), 81); Ui.Stroke(card, c + " 🌽 × " + m + (Save.incomeLvl > 0 ? " × " + Economy.Income(Save.incomeLvl).ToString("0.##") : ""), new Vector2(0, 62), 62, Palette.Hex(0xCFE6FF), Palette.Hex(0x0F3B8C), 83, 820); var sum = Ui.Stroke(card, "+0", new Vector2(0, -42), 130, Ui.Gold, Palette.Hex(0x0F3B8C), 83, 820);
            Tween.Go(0.35f, k => { if (g) card.localScale = Vector3.one * Ease.Back(k); }); int last = -1; Tween.Go(1.1f, k => { int v = (int)Mathf.Lerp(0, pay, Ease.Out(k)); if (v != last && g) { last = v; sum.Set("+" + v + " 🌽"); } }, () => { Sfx.Play("win", 0.4f, 1.2f); }, 0.35f); for (int i = 0; i < 10; i++) Tween.Go(0.01f, k => { }, () => Sfx.Coin(), 0.4f + i * 0.1f); new Btn(g, new Vector2(0, Ui.Bottom + 190), new Vector2(720, 200), "ДАЛЬШЕ", Ui.Green, Next, 90, 104).Pulse = true;
        }
        public void ShowDead()
        {
            int c = Round.St.Coins; Save.coins += c; Saves.Save(); Round.Hud.Show(false); var g = _result = Ui.Group(Ui.Root, Vector2.zero, "dead"); Ui.Stroke(g, "УПАЛ", new Vector2(0, Ui.Top - 300), 230, Color.white, Palette.Hex(0xB31F3A), 80); Ui.Stroke(g, "но " + c + " 🌽 успел съесть", new Vector2(0, Ui.Top - 480), 64, Ui.Gold, Ui.Ink, 80, 1000); new Btn(g, new Vector2(0, Ui.Bottom + 230), new Vector2(760, 210), "ЕЩЁ РАЗ", Ui.Green, Next, 90, 110).Pulse = true; Tween.Go(0.35f, k => { if (g) g.localScale = Vector3.one * Ease.Back(k); });
        }
        bool _busy; void Next() { if (_busy) return; _busy = true; Iris(false, 0.25f, () => { _busy = false; NewRound(); Iris(true, 0.3f); }); }

        /// <summary>Круглая шторка между сценами.</summary>
        public void Iris(bool open, float dur, Action done = null)
        {
            if (_iris == null) { var m = new MeshB(); m.RingXY(1, 40, Palette.Hex(0x0E3F9E), 56); var s = new Shape(Ui.Root, Vector2.zero, m, 900); _iris = s.tr; } _iris.gameObject.SetActive(true); float R = Mathf.Sqrt(540 * 540 + Ui.H * Ui.H * 0.25f) + 20; Tween.Go(dur, k => { float r = Mathf.Max(0.5f, Mathf.Lerp(open ? 0 : R, open ? R : 0, Ease.InOut(k))); float o = Mathf.Max(r, 60); _iris.localScale = new Vector3(o, o, 1); IrisHole(r / o); }, () => { if (open) _iris.gameObject.SetActive(false); done?.Invoke(); });
        }
        float _hole = 1; void IrisHole(float h) { if (Mathf.Abs(h - _hole) < 0.001f) return; _hole = h; var b = new MeshB(); b.RingXY(h, 40, Palette.Hex(0x0E3F9E), 56); b.Fill(_iris.GetComponent<MeshFilter>().sharedMesh); }

        void OnApplicationPause(bool p) { if (p) { Saves.Save(); if (Round != null && Round.State != Mode.Ready && Round.State != Mode.Result && Round.State != Mode.Dead && Bot == null) Pause(); } }
    }
}
