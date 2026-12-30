using System;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Плюшки: подарок дня, дела на сегодня, холодильник с магнитами и распаковка посылок. Всё только за игру — денег тут не просят и за пропущенный день не ругают.</summary>
    public sealed partial class App
    {
        public static readonly string FridgeIcon = ((char)0xE030).ToString(); static readonly Color Paid = new Color(0.36f, 0.95f, 0.60f);
        public int Today => Bot != null ? 2500 : Gifts.Day(DateTime.Now); public Unbox Opening { get; private set; } int _giftSeen = -1, _pick = -1;
        void Reopen(string title, float h) { if (_set) Ui.Destroy(_set); _set = Window(title, h); }

        /// <summary>Каждый день, один раз и не самому новенькому: подарок открывается сам.</summary>
        void Morning() { if (Tasks.Roll(Save, Today)) Saves.Save(); if (Bot != null || Save.level < 2 || _giftSeen == Today || !Gifts.Ready(Save, Today)) return; _giftSeen = Today; Tween.Go(0.01f, k => { }, () => { if (Menu != null && Menu.Tab == Tab.Home && !Busy) Gift(); }, 0.7f); }

        // ================================================================= подарок дня
        public void Gift()
        {
            if (Busy) return; Reopen(Loc.T("ПОДАРОК ДНЯ", "DAILY GIFT"), 1130); var g = _set; bool ready = Gifts.Ready(Save, Today); int n = Gifts.All.Length, cur = Save.giftStep % n, took = ready ? cur : cur == 0 ? n : cur;
            Ui.Text(g, ready ? Loc.T("пропустил день — не страшно, он подождёт", "missed a day? it's fine, it waits") : Loc.T("на сегодня всё. завтра будет ещё", "that's it for today. more tomorrow"), new Vector2(-385, 388), 38, Ui.Soft, 304, -770, -1);
            for (int i = 0; i < n; i++)
            {
                bool big = i == n - 1, now = ready && i == cur, had = i < took; float x = big ? 208.5f : -312.5f + 208.33f * (i % 4), y = i < 4 ? 205 : -72, w = big ? 403 : 195; var q = Gifts.All[i]; var c = Ui.Group(g, new Vector2(x, y), "day");
                Ui.Rect(c, Vector2.zero, new Vector2(w, 262), 36, now ? new Color(1, 0.80f, 0.28f, 0.95f) : new Color(1, 1, 1, had ? 0.04f : 0.10f), now ? new Color(1, 0.58f, 0.12f, 0.95f) : new Color(1, 1, 1, had ? 0.03f : 0.06f), 304); if (now) Ui.Edge(c, Vector2.zero, new Vector2(w, 262), 36, Color.white, new Color(1, 1, 1, 0.3f), 305, 5);
                var ink = now ? Palette.Hex(0x3B1F00) : had ? Ui.Soft : Color.white; var l1 = Ui.Text(c, Loc.T("день ", "day ") + (i + 1), new Vector2(0, 99), 34, ink, 306, w - 20); var ic = new Label(c, q.Parcels > 0 ? "📦" : Loc.Mama, new Vector3(big ? -80 : 0, 14, 0), big ? 118 : 104, Color.white, Color.clear, 0, true, 306); if (big) new Label(c, Loc.Mama, new Vector3(84, 12, 0), 110, Color.white, Color.clear, 0, true, 306);
                string s = had ? Loc.T("взял", "taken") : (q.Coins > 0 ? "+" + Gifts.Coins(Save, i) : "") + (q.Coins > 0 && q.Parcels > 0 ? "  " : "") + (q.Parcels > 0 ? (big || q.Coins == 0 ? "×" + q.Parcels : "+ 📦") : ""); if (q.Coins > 0 && q.Parcels > 0 && !had) s = big ? "📦×" + q.Parcels + "  +" + Gifts.Coins(Save, i) : "📦 +" + Gifts.Coins(Save, i); var l2 = Ui.Text(c, s, new Vector2(0, -92), 40, had ? Ui.Soft : ink, 306, w - 16); if (had) { ic.Alpha = 0.35f; l1.Alpha = l2.Alpha = 0.7f; }
            }
            if (ready) new Btn(g, new Vector2(-75, -400), new Vector2(620, 170), Loc.T("ЗАБРАТЬ", "GRAB IT"), Ui.Main, TakeGift, 310, 84).Pulse = true; else new Btn(g, new Vector2(-75, -400), new Vector2(620, 170), Loc.T("ДО ЗАВТРА", "SEE YOU TOMORROW"), Ui.Dim, Close, 310, 66); new Btn(g, new Vector2(330, -400), new Vector2(170, 170), "❌", Ui.Dim, Close, 310, 60);
        }
        void TakeGift()
        {
            int was = Save.coins, i = Gifts.Take(Save, Today); if (i < 0) { Close(); return; } _giftSeen = Today; if (Save.giftStep >= 3) Give(Feat.Regular); Saves.Save(); Close(); Sfx.Play("win", 0.8f); Haptics.Medium(); var h = Round.Hero; h.Play(Clip.Cheer, 0.1f); h.Punch(7); Fx.Confetti(h.HeadPos, 70, 7, 1.5f); if (Save.coins > was) for (int k = 0; k < 6; k++) Tween.Go(0.01f, q => { }, () => Sfx.Coin(), 0.1f + k * 0.08f);
            if (Gifts.All[i].Parcels > 0) Tween.Go(0.01f, k => { }, Unpack, 0.7f); else Menu?.Say("+" + (Save.coins - was) + Loc.T(" мамалыги. просто так", " mamalyga. for nothing")); Menu?.Refresh();
        }

        // ================================================================= дела на сегодня
        public void Chores()
        {
            if (Busy) return; ChoresPage();
        }
        void Bar(Transform g, Vector2 at, float w, float k, Color c, int order) { Ui.Rect(g, at, new Vector2(w, 16), 8, new Color(1, 1, 1, 0.13f), order); if (k > 0.01f) { float q = Mathf.Max(16, w * Mathf.Clamp01(k)); Ui.Rect(g, at + new Vector2((q - w) * 0.5f, 0), new Vector2(q, 16), 8, c, order + 1); } }
        void ChoresPage()
        {
            Tasks.Roll(Save, Today); Reopen(Loc.T("ДЕЛА НА СЕГОДНЯ", "TODAY'S TASKS"), 1400); var g = _set; int rank = Ranks.Of(Save.xp); var top = Ui.Group(g, new Vector2(0, 455), "rank"); Ui.Rect(top, Vector2.zero, new Vector2(820, 164), 36, new Color(0.35f, 0.55f, 1, 0.30f), new Color(0.35f, 0.55f, 1, 0.10f), 304); new Label(top, "🏅", new Vector3(-330, 0, 0), 116, Color.white, Color.clear, 0, true, 306); Ui.Text(top, Ranks.Name(rank), new Vector2(-250, 34), 52, Color.white, 306, -620, -1); Bar(top, new Vector2(65, -10), 630, Ranks.Progress(Save.xp), Ui.Main, 306); Ui.Text(top, Loc.T("дальше: ", "next: ") + Ranks.Name(rank + 1) + "  + 📦", new Vector2(-250, -50), 34, Ui.Soft, 306, -620, -1);
            for (int i = 0; i < Tasks.Count; i++)
            {
                int n = i; var k = (TaskKind)Save.taskKind[i]; bool done = Tasks.Done(Save, i), paid = Save.taskPaid[i] != 0; var r = Ui.Group(g, new Vector2(0, 264 - i * 178), "task"); Ui.Rect(r, Vector2.zero, new Vector2(820, 162), 36, done && !paid ? new Color(1, 0.78f, 0.25f, 0.24f) : new Color(1, 1, 1, 0.08f), done && !paid ? new Color(1, 0.7f, 0.18f, 0.10f) : new Color(1, 1, 1, 0.05f), 304); var ic = new Label(r, Tasks.Icon(k), new Vector3(-342, 0, 0), 92, Color.white, Color.clear, 0, true, 306); var t = Ui.Text(r, Tasks.Text(k, Save.taskGoal[i]), new Vector2(-272, 24), 42, Color.white, 306, -440, -1);
                Bar(r, new Vector2(-117, -34), 310, Save.taskProg[i] / (float)Mathf.Max(1, Save.taskGoal[i]), done ? Paid : Ui.Main, 306); Ui.Text(r, Save.taskProg[i] + "/" + Save.taskGoal[i], new Vector2(54, -33), 34, Ui.Soft, 306, -120, -1);
                if (paid) { ic.Alpha = 0.5f; t.Alpha = 0.6f; Ui.Text(r, Loc.T("ГОТОВО", "DONE"), new Vector2(290, 0), 42, Paid, 306, -200); } else new Btn(r, new Vector2(286, 0), new Vector2(214, 108), "+" + Tasks.Pay(Save, i) + " " + Loc.Mama, done ? Ui.Main : Ui.Dim, () => { if (!Tasks.Claim(Save, n)) { Sfx.Play("error", 0.5f); return; } bool all = Tasks.Bonus(Save); Sfx.Play("win", 0.7f, all ? 1.15f : 1); Haptics.Medium(); Saves.Save(); Menu?.Refresh(); ChoresPage(); }, 310, 48, null, 48) { Pulse = done };
            }
            var b = Ui.Group(g, new Vector2(0, -262), "bonus"); Ui.Rect(b, Vector2.zero, new Vector2(820, 128), 36, new Color(0.62f, 0.40f, 1, 0.30f), new Color(0.62f, 0.40f, 1, 0.12f), 304); new Label(b, "📦", new Vector3(-342, 0, 0), 92, Color.white, Color.clear, 0, true, 306); Ui.Text(b, Save.taskBonus ? Loc.T("посылка за всё — твоя", "the big parcel is yours") : Loc.T("за все три — посылка", "all three — a parcel"), new Vector2(-272, 0), 44, Color.white, 306, -450, -1); for (int i = 0; i < 3; i++) Ui.Rect(b, new Vector2(235 + i * 56, 0), new Vector2(38, 38), 19, Save.taskPaid[i] != 0 ? Paid : new Color(1, 1, 1, 0.18f), 306);
            Ui.Text(g, Loc.T("завтра будут новые. эти никто не вспомнит", "new ones tomorrow. nobody will remember these"), new Vector2(0, -372), 34, Ui.Soft, 304, 800); new Btn(g, new Vector2(0, -545), new Vector2(820, 170), Loc.T("ЯСНО", "GOT IT"), Save.parcels > 0 ? Ui.Dim : Ui.Main, Close, 310, 72);
        }

        // ================================================================= холодильник
        public void Magnets() { if (Busy) return; _pick = -1; FridgePage(); }
        void FridgePage()
        {
            Reopen(Loc.T("ХОЛОДИЛЬНИК", "THE FRIDGE"), 1560); var g = _set; Ui.Text(g, "" + Fridge.Have(Save) + "/" + Fridge.All.Length, new Vector2(385, 680), 58, Ui.Gold, 304, 0, 1); var door = Ui.Group(g, new Vector2(0, 98), "door"); Ui.Rect(door, Vector2.zero, new Vector2(840, 1010), 46, Palette.Hex(0xF6FAFD), Palette.Hex(0xC9D6E2), 304); Ui.Edge(door, Vector2.zero, new Vector2(840, 1010), 46, Color.white, new Color(0.45f, 0.55f, 0.66f, 0.8f), 305, 5); Ui.Rect(door, new Vector2(0, 104), new Vector2(840, 8), 0, new Color(0.32f, 0.40f, 0.50f, 0.55f), 305); var ink = Palette.Hex(0x24324A);
            for (int s = 0; s < Fridge.Sets.Length; s++)
            {
                float y = 412 - s * 199; bool full = Fridge.Full(Save, s); Ui.Text(door, Fridge.Sets[s], new Vector2(-392, y + 62), 36, ink, 306, -400, -1); Ui.Text(door, full ? Loc.T("+10 % к выплате", "+10% payout") : Loc.T("полка: +10 %", "shelf: +10%"), new Vector2(392, y + 62), 32, full ? Palette.Hex(0x128A4A) : new Color(ink.r, ink.g, ink.b, 0.5f), 306, -400, 1);
                for (int i = 0; i < Fridge.PerSet; i++)
                {
                    int id = s * Fridge.PerSet + i; bool has = Save.magnets[id] > 0; var at = new Vector2(-340 + i * 136, y - 26); if (id == _pick) Ui.Rect(door, at, new Vector2(132, 136), 30, new Color(1, 0.75f, 0.2f, 0.55f), 306); if (!has) { Ui.Rect(door, at, new Vector2(104, 104), 28, new Color(ink.r, ink.g, ink.b, 0.10f), 306); }
                    var b = new Btn(door, at, new Vector2(128, 132), has ? Fridge.All[id].Icon : "?", new Color(0, 0, 0, 0), () => { _pick = id; FridgePage(); }, 307, has ? 100 : 60) { Pad = 2 }; if (!has) { b.Title.Fill = ink; b.Title.Alpha = 0.32f; } else b.tr.localRotation = Quaternion.Euler(0, 0, (id * 37 % 13) - 6);
                }
            }
            string info = _pick < 0 ? Fridge.Have(Save) == Fridge.All.Length ? Loc.T("всё собрано. дверь еле держится", "complete. the door barely holds") : Loc.T("магниты лежат в посылках: каждый третий уровень, дела и подарки", "magnets hide in parcels: every third level, tasks and gifts") : Save.magnets[_pick] == 0 ? Fridge.All[_pick].Rare ? Loc.T("редкий. едет дольше остальных", "a rare one. it takes the long road") : Loc.T("ещё в пути", "still on its way") : Fridge.All[_pick].Name + " — " + Fridge.All[_pick].About;
            Ui.Text(g, info, new Vector2(0, -480), 40, _pick >= 0 && Save.magnets[_pick] > 0 ? Color.white : Ui.Soft, 304, 830); bool can = Save.parcels > 0; new Btn(g, new Vector2(-95, -645), new Vector2(640, 170), can ? Loc.T("ОТКРЫТЬ  📦 ×", "OPEN  📦 ×") + Save.parcels : Loc.T("ЯСНО", "GOT IT"), can ? Ui.Main : Ui.Dim, () => { Close(); if (can) Unpack(); }, 310, 64) { Pulse = can }; new Btn(g, new Vector2(330, -645), new Vector2(180, 170), "🏅", Ui.Dim, () => { _tp = 0; Trophy(); }, 310, 84);
        }

        /// <summary>Лучшие результаты мест: своя доска почёта.</summary>
        void RecordsPage(Transform g)
        {
            for (int i = 0; i < Records.Shown.Length; i++) { var k = Records.Shown[i]; int v = Save.best[(int)k]; var r = Ui.Group(g, new Vector2(0, 505 - i * 124), "record"); Ui.Rect(r, Vector2.zero, new Vector2(820, 110), 32, v > 0 ? new Color(0.35f, 0.55f, 1, 0.28f) : new Color(1, 1, 1, 0.045f), v > 0 ? new Color(0.35f, 0.55f, 1, 0.10f) : new Color(1, 1, 1, 0.045f), 304); var ic = new Label(r, v > 0 ? "🏅" : "🔒", new Vector3(-342, 0, 0), v > 0 ? 80 : 56, Color.white, Color.clear, 0, true, 305); if (v <= 0) ic.Alpha = 0.45f; Ui.Text(r, PlaceNames.Of(k), new Vector2(-272, 0), 46, v > 0 ? Color.white : Ui.Soft, 305, -420, -1); Ui.Text(r, Records.Format(k, v), new Vector2(385, 0), 52, Ui.Gold, 305, -230, 1); }
        }

        // ================================================================= распаковка
        public void Unpack() { if (Opening != null || Round == null || Round.State != Mode.Ready || Save.parcels <= 0 || Menu == null) return; if (_set) Close(); if (Menu.Tab != Tab.Home) Menu.Open(Tab.Home); Opening = new Unbox(this); }
        public void EndUnpack(bool fridge, int magnet) { Opening?.Destroy(); Opening = null; Menu?.Refresh(); if (fridge) { _pick = magnet; FridgePage(); } }

        // ================================================================= экран итогов: ради чего бежать дальше
        /// <summary>Посылка едет, должность растёт, впереди — новые места.</summary>
        void Progress(Transform g, int xp)
        {
            int r0 = Ranks.Of(Save.xp); float k0 = Ranks.Progress(Save.xp); int up = Ranks.Add(Save, xp); bool got = Parcels.Level(Save); int r1 = Ranks.Of(Save.xp); float k1 = Ranks.Progress(Save.xp); int left = Parcels.Every - Save.parcelStep; var c = Ui.Group(g, new Vector2(0, Ui.Bottom + 792), "progress"); Ui.Pane(c, Vector2.zero, new Vector2(970, 146), 46, 80, true);
            var box = new Label(c, "📦", new Vector3(-402, 0, 0), 96, Color.white, Color.clear, 0, true, 84); Ui.Text(c, got ? Loc.T("посылка приехала!", "a parcel arrived!") : left == 1 ? Loc.T("посылка на след. уровне", "parcel next level") : Loc.T("посылка через ", "parcel in ") + left + Loc.T(" ур.", " lvls"), new Vector2(-332, 24), 36, got ? Ui.Gold : Color.white, 84, -310, -1); int fill = got ? Parcels.Every : Save.parcelStep; for (int i = 0; i < Parcels.Every; i++) Ui.Rect(c, new Vector2(-287 + i * 98, -28), new Vector2(88, 16), 8, i < fill ? Ui.Main : new Color(1, 1, 1, 0.14f), 84); Ui.Rect(c, Vector2.zero, new Vector2(2, 100), 0, Ui.Line, 84);
            new Label(c, "🏅", new Vector3(70, 0, 0), 92, Color.white, Color.clear, 0, true, 84); var nm = Ui.Text(c, Ranks.Name(r0), new Vector2(136, 24), 38, Color.white, 84, -320, -1); Ui.Rect(c, new Vector2(294, -28), new Vector2(316, 16), 8, new Color(1, 1, 1, 0.14f), 84); var bar = Ui.Rect(c, new Vector2(294, -28), new Vector2(316, 16), 8, Ui.Main, 85); void Put(float k) { k = Mathf.Clamp(k, 0.02f, 1); bar.tr.localScale = new Vector3(k, 1, 1); bar.tr.localPosition = new Vector3(294 - 158 * (1 - k), -28, 0); }
            Put(k0); Tween.Go(0.9f, k => { if (g) Put(Mathf.Lerp(k0, up > 0 ? 1 : k1, Ease.Out(k))); }, () => { if (!g || up <= 0) return; Put(k1); nm.Set(Ranks.Name(r1) + "! + 📦"); nm.Fill = Ui.Gold; Sfx.Play("feat", 0.8f); Haptics.Medium(); }, 0.9f); if (got) Tween.Go(0.5f, k => { if (g) { float q = 1 + 0.5f * Mathf.Sin(k * Mathf.PI); box.tr.localScale = new Vector3(q, q, 1); box.tr.localRotation = Quaternion.Euler(0, 0, 14 * Mathf.Sin(k * 20) * (1 - k)); } }, null, 0.8f); Tween.Go(0.3f, k => { if (g) c.localScale = Vector3.one * Ease.Back(k); }, null, 0.12f); c.localScale = Vector3.zero;
        }
        /// <summary>Что ждёт на следующем уровне: места и начальник.</summary>
        string Next()
        {
            var p = LevelGenerator.Make(Save.level, Save.seed + Save.level * 17); var l = new List<string>(); foreach (var i in p.Items) if (i.Kind == ItemKind.Exit && l.Count < 3) l.Add(PlaceNames.Of(i.Gig)); return Loc.T("дальше: ", "next: ") + string.Join(", ", l) + (LevelGenerator.HasChief(Save.level) ? "  👑" : "");
        }
    }

    /// <summary>Посылка падает с неба перед героем, три тапа — и из неё вылетает магнит в полный рост. Герой держит его над головой, как положено.</summary>
    public sealed class Unbox
    {
        readonly App _a; readonly Transform _root, _box, _ui; Transform _prize, _rays; Label _hint; int _st, _taps; float _t, _wob; Parcels.Prize _p; Vector3 _at, _home; Body H => _a.Round.Hero; Vector3 P => H.tr.position; public bool Opened => _st >= 3; static Mesh _raysMesh;
        public Unbox(App a)
        {
            _a = a; _root = new GameObject("unbox").transform; _home = P; _at = P + new Vector3(0, 0, -1.15f); string id = Slots.Has("parcel_a") ? "parcel_a" : ""; _box = Kit.Obj("parcel", _root, id != "" ? Slots.Solo(id) : Wall.One, Kit.Clay, _at + Vector3.up * 9).transform; _box.localScale = Vector3.one * 0.95f; _box.localRotation = Quaternion.Euler(0, 160, 0); _ui = Ui.Group(Ui.Root, Vector2.zero, "unbox-ui"); a.Menu.Hide(true); H.Release(); H.Play(Clip.HandsFace, 0.15f); H.Feel(Mood.Shock, 1); Sfx.Play("whoosh", 0.7f, 0.6f);
        }
        public void Destroy() { if (_root) UnityEngine.Object.Destroy(_root.gameObject); if (_ui) Ui.Destroy(_ui); _a.Menu?.Hide(false); H.Release(); }
        static Mesh RayMesh() { if (_raysMesh) return _raysMesh; var m = new MeshB(); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI * 2 / 14, b = a + 0.20f; var c = i % 2 == 0 ? new Color(1, 0.86f, 0.35f, 0.75f) : new Color(1, 1, 1, 0.5f); var o = new Color(c.r, c.g, c.b, 0); m.Quad(new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.1f, 0), new Vector3(Mathf.Cos(b) * 0.1f, Mathf.Sin(b) * 0.1f, 0), new Vector3(Mathf.Cos(b) * 2.9f, Mathf.Sin(b) * 2.9f, 0), new Vector3(Mathf.Cos(a) * 2.9f, Mathf.Sin(a) * 2.9f, 0), c, o); } return _raysMesh = m.ToMesh("rays"); }
        /// <summary>Общий план: герой целиком и место над головой под находку.</summary>
        public void Cam(Cam c) { float up = H.HeadPos.y - P.y, s = 0.18f * Mathf.Sin(Clock.UNow * 0.6f); if (_st < 3) c.Set(_home + new Vector3(0.7f + s, 1.5f, -4.9f), _home + new Vector3(0, 0.85f, -0.5f), 44, 6); else c.Set(_home + new Vector3(-0.5f + s, 0.95f, -5.3f - up), _home + new Vector3(0, up * 0.5f + 0.72f, 0), 45, 5); }
        public void Tick()
        {
            float dt = Clock.Udt; _t += dt; _wob = Mathf.MoveTowards(_wob, 0, dt * 2.6f);
            if (_st == 0) { float k = Mathf.Min(1, _t / 0.5f); _box.localPosition = _at + Vector3.up * (9 * (1 - k * k)); if (k < 1) return; _st = 1; _t = 0; _wob = 1; Sfx.Play("thud", 1, 0.8f); _a.Cam.Shake(0.6f); Haptics.Heavy(); Fx.Dust(_at, 16, 4.5f); H.Punch(-7); H.Play(Clip.Stand, 0.12f); _hint = Ui.Stroke(_ui, Loc.T("ТАПАЙ!", "TAP IT!"), new Vector2(0, Ui.Bottom + 470), 128, Ui.Gold, Ui.Ink, 60, 900); }
            if (_st == 1)
            {
                float idle = 0.04f * Mathf.Max(0, Mathf.Sin(_t * 9)) * (Mathf.Repeat(_t, 1.3f) < 0.4f ? 1 : 0), sq = 0.22f * _wob * Mathf.Sin(_wob * 17), b = 0.95f + 0.09f * _taps; _box.localScale = new Vector3(b * (1 + sq), b * (1 - sq), b * (1 + sq)); _box.localRotation = Quaternion.Euler(0, 160, 16 * _wob * Mathf.Sin(_wob * 23) + 90 * idle); float q = 1 + 0.06f * Mathf.Sin(_t * 8); _hint.tr.localScale = new Vector3(q, q, 1);
                if (Touch1.Down && _t > 0.12f) { _t = 0; _taps++; _wob = 1; Sfx.Play("punch", 0.9f, 0.9f + 0.14f * _taps); Sfx.Play("crack", 0.6f, 0.9f + 0.1f * _taps); _a.Cam.Shake(0.25f + 0.12f * _taps); Haptics.Medium(); Fx.Shards(_at + Vector3.up * 0.6f, 0.9f, 0.6f, Palette.Hex(0xD9A86A), 7); H.Punch(4); H.Play(Clip.Bang, 0.06f, 1.3f, true); if (_taps >= 3) { _st = 2; _t = 0; _hint.Active = false; } }
            }
            else if (_st == 2) { float k = Mathf.Min(1, _t / 0.42f), b = 1.2f + 0.35f * k; _box.localScale = new Vector3(b, b * (1 + 0.1f * Mathf.Sin(k * 40)), b); if (k >= 1) Burst(); }
            else
            {
                float k = Ease.Back(Mathf.Clamp01(_t / 0.55f)); var top = H.HeadPos + Vector3.up * (1.25f + 0.05f * Mathf.Sin(_t * 2.4f)); _prize.position = Vector3.LerpUnclamped(_at + Vector3.up * 0.4f, top, k); _prize.localScale = Vector3.one * Mathf.Max(0.01f, k); _prize.rotation = Quaternion.Euler(8, 155 + 70 * _t, 0); var c = _a.Cam.C.transform; _rays.position = _prize.position + (_prize.position - c.position).normalized * 1.1f; _rays.rotation = c.rotation * Quaternion.Euler(0, 0, _t * 22); float r = Mathf.Clamp01(_t * 3) * (1 + 0.05f * Sfx.Beat); _rays.localScale = new Vector3(r, r, 1);
                if (H.Current != Clip.Cheer && _t > 0.1f) H.Play(Clip.Cheer, 0.15f);
            }
        }
        void Burst()
        {
            _st = 3; _t = 0; UnityEngine.Object.Destroy(_box.gameObject); var s = _a.Save; _p = Parcels.Open(s, new Rng(s.seed * 13 + s.opened * 7919 + s.xp)); if (_p.Shelf) _a.Give(Feat.Shelf); _a.Saves.Save(); var d = Fridge.All[_p.Magnet]; _prize = new GameObject("prize").transform; _prize.SetParent(_root, false);
            if (Slots.Has(d.Model)) { var z = Slots.Size(d.Model); var lo = Slots.Get(d.Model).Lo; float k = 1.45f / Mathf.Max(0.05f, Mathf.Max(z.x, Mathf.Max(z.y, z.z))); var o = Kit.Obj("m", _prize, Slots.Solo(d.Model), Kit.Clay).transform; o.localScale = new Vector3(k, k, k); o.localPosition = -(lo + z * 0.5f) * k; } else Kit.Obj("m", _prize, Dish.Coin, Kit.Clay); _rays = Kit.Obj("rays", _root, RayMesh(), Kit.Flat, _at, false).transform; _rays.localScale = Vector3.zero;
            Fx.Shards(_at + Vector3.up * 0.7f, 1.3f, 1, Palette.Hex(0xD9A86A), 22); Fx.Confetti(_at + Vector3.up, _p.Fresh ? 90 : 45, 9, 1.2f); Fx.Dust(_at, 14, 5); Sfx.Play("cannon", 0.5f, 1.4f); Sfx.Play(_p.Fresh ? "win" : "good", 0.9f, d.Rare ? 1.15f : 1); _a.Cam.Shake(0.8f); Haptics.Heavy(); H.Punch(-9); H.Feel(Mood.Happy, 6); H.Play(Clip.Cheer, 0.1f, 1, true);
            var c = Ui.Group(_ui, new Vector2(0, Ui.Bottom + 480), "card"); Ui.Pane(c, Vector2.zero, new Vector2(970, 330), 56, 58, true); Ui.Text(c, _p.Shelf ? Loc.T("ПОЛКА СОБРАНА! +10 % К ВЫПЛАТЕ", "SHELF COMPLETE! +10% PAYOUT") : _p.Fresh ? d.Rare ? Loc.T("РЕДКИЙ МАГНИТ!", "A RARE MAGNET!") : Loc.T("НОВЫЙ МАГНИТ", "NEW MAGNET") : Loc.T("такой уже есть", "you have this one"), new Vector2(0, 112), 44, _p.Fresh ? Ui.Gold : Ui.Soft, 62, -880); Ui.Text(c, d.Name, new Vector2(0, 38), 92, Color.white, 62, -880); Ui.Text(c, d.About, new Vector2(0, -38), 42, Ui.Soft, 62, -880); Ui.Text(c, "+" + _p.Coins + " " + Loc.Mama, new Vector2(0, -110), 56, Ui.Gold, 62, -400);
            c.localScale = Vector3.zero; Tween.Go(0.35f, k => { if (c) c.localScale = Vector3.one * Ease.Back(k); }, null, 0.35f); bool more = s.parcels > 0; int m = _p.Magnet; new Btn(_ui, new Vector2(more ? -405 : 0, Ui.Bottom + 190), new Vector2(more ? 190 : 880, 190), more ? App.FridgeIcon : Loc.T("НА ХОЛОДИЛЬНИК", "TO THE FRIDGE"), more ? Ui.Glass : Ui.Main, () => _a.EndUnpack(true, m), 62, more ? 104 : 74); if (more) new Btn(_ui, new Vector2(105, Ui.Bottom + 190), new Vector2(760, 190), Loc.T("ЕЩЁ  📦 ×", "MORE  📦 ×") + s.parcels, Ui.Main, () => { _a.EndUnpack(false, m); _a.Unpack(); }, 62, 80).Pulse = true;
        }
    }
}
