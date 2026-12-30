using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public enum Tab { Home, Skins, Ups, Donate }

    /// <summary>Главный экран: герой стоит лицом к игроку (можно тыкать), снизу четыре понятные вкладки. Всё полезное — за мамалыгу; донат — отдельная шутка.</summary>
    public sealed class Menu
    {
        readonly App _a; readonly Transform _root, _tabs; Transform _page, _logo; public Tab Tab { get; private set; } Label _wallet, _say; float _t, _sayT, _emote = 4, _pageT; int _fidget; int _shownCoins = -1, _look, _pokes, _donPage; float _shownF; Btn _buy; Round R => _a.Round; SaveData S => _a.Save;
        static readonly string[] Icons = { "🏠", "👕", "⚡", "💎" }; static readonly Color Row = new Color(1, 1, 1, 0.075f);
        public Vector2 Play => new Vector2(0, Ui.Bottom + 330); public Vector2 TabAt(Tab t) => new Vector2(-399 + 266 * (int)t, Ui.Bottom + 75);

        public Menu(App a, Tab tab)
        {
            _a = a; _look = S.skin; _root = Ui.Group(Ui.Root, Vector2.zero, "menu"); float t = Ui.Top, w = Ui.W + 40, top = Ui.H * 0.5f; var n = Ui.Night; Color A(float k) => new Color(n.r, n.g, n.b, k);
            Ui.Rect(_root, new Vector2(0, top - 330), new Vector2(w, 700), 0, A(0.62f), A(0), 14); Ui.Rect(_root, new Vector2(0, -top + 430), new Vector2(w, 900), 0, A(0), A(0.86f), 14); // мягкое затемнение сверху и снизу: сцена остаётся живой, текст читается
            var pill = Ui.Group(_root, new Vector2(-370, t - 60)); Ui.Pane(pill, Vector2.zero, new Vector2(300, 100), 50, 18); new Label(pill, Loc.Mama, new Vector3(-96, 0, 0), 84, Color.white, Color.clear, 0, true, 22); _wallet = Ui.Text(pill, S.coins.ToString(), new Vector2(36, 1), 58, Color.white, 22, -190); _shownF = S.coins;
            new Btn(_root, new Vector2(330, t - 60), new Vector2(158, 100), "🏆 " + S.FeatCount, Ui.Glass, a.Trophies, 18, 52, null, 50); new Btn(_root, new Vector2(192, t - 60), new Vector2(100, 100), "🎵", Ui.Glass, a.Phone.Toggle, 18, 56, null, 50); new Btn(_root, new Vector2(470, t - 60), new Vector2(100, 100), "⚙", Ui.Glass, a.Settings, 18, 58, null, 50);
            _tabs = Ui.Group(_root, Vector2.zero, "tabs"); _say = Ui.Stroke(_root, "", Vector2.zero, 50, Color.white, Label.Ink, 58, 700, 0, 0.40f); _say.Active = false; Open(tab, true);
        }
        public void Close() { var m = _root; foreach (var b in Ui.Buttons) if (b.tr && b.tr.IsChildOf(m)) b.Enabled = false; Tween.Go(0.22f, k => { if (m) m.localScale = new Vector3(1 + 0.35f * k, 1 + 0.35f * k, 1); }, () => { if (m) Ui.Destroy(m); }); }
        public void Destroy() { if (_root) Ui.Destroy(_root); }
        /// <summary>Спрятать целиком: идёт распаковка.</summary>
        public void Hide(bool on) { if (_root) _root.gameObject.SetActive(!on); }
        public void Refresh() { if (Tab == Tab.Home) Again(); }
        /// <summary>Красный кружок с числом: есть что забрать.</summary>
        public static void Badge(Transform g, Vector2 at, int n, int order) { Ui.Rect(g, at, new Vector2(56, 56), 28, Ui.Red, order); Ui.Text(g, n > 9 ? "9+" : n.ToString(), at + new Vector2(0, 1), 38, Color.white, order + 2, -48); }
        public Vector2 PillAt(int i) => new Vector2(-292 + 292 * i, Ui.Bottom + 492);

        void Tabs()
        {
            for (int i = _tabs.childCount - 1; i >= 0; i--) Ui.Destroy(_tabs.GetChild(i)); var names = Loc.A("ИГРА|СКИНЫ|ПРОКАЧКА|ДОНАТ", "PLAY|SKINS|UPGRADES|DONATE"); float h = 190 + Ui.Bottom + Ui.H * 0.5f, y = -Ui.H * 0.5f + h * 0.5f; var bar = Ui.Night; Ui.Rect(_tabs, new Vector2(0, y), new Vector2(Ui.W + 40, h), 0, new Color(bar.r * 1.5f, bar.g * 1.5f, bar.b * 1.5f, 0.94f), new Color(bar.r, bar.g, bar.b, 0.98f), 24); Ui.Rect(_tabs, new Vector2(0, y + h * 0.5f), new Vector2(Ui.W + 40, 3), 0, new Color(1, 1, 1, 0.14f), 25);
            for (int i = 0; i < 4; i++)
            {
                var t = (Tab)i; bool on = t == Tab; if (on) { var g = Ui.Main; Ui.Rect(_tabs, new Vector2(TabAt(t).x, Ui.Bottom + 80), new Vector2(262, 200), 40, new Color(g.r, g.g, g.b, 0.26f), new Color(g.r, g.g, g.b, 0), 25); Ui.Rect(_tabs, new Vector2(TabAt(t).x, y + h * 0.5f), new Vector2(120, 8), 4, g, 27); }
                var b = new Btn(_tabs, TabAt(t), new Vector2(262, 170), Icons[i], new Color(0, 0, 0, 0), () => Open(t), 26, on ? 100 : 82); b.Title.tr.localPosition = new Vector3(0, on ? 32 : 24, 0); Ui.Text(b.tr, names[i], new Vector2(0, -52), 34, on ? Ui.Main : Ui.Soft, 29, -250); if (!on) { b.Title.Alpha = 0.82f; if (Hint(t)) Ui.Rect(b.tr, new Vector2(48, 66), new Vector2(26, 26), 13, Ui.Red, 34); }
            }
        }
        /// <summary>Красная точка: на что-то уже хватает.</summary>
        bool Hint(Tab t) { if (t == Tab.Ups) { for (int i = 0; i < 5; i++) if (Can((Up)i)) return true; } if (t == Tab.Skins) for (int i = 0; i < SkinCatalog.All.Length; i++) if (!S.Owns(i) && S.coins >= SkinCatalog.All[i].Price) return true; return t == Tab.Donate && S.nothing == 0 && S.level > 2; }
        bool Can(Up u) => S.Lvl(u) < Economy.Max[(int)u] && S.coins >= Economy.UpgradeCost(u, S.Lvl(u));
        public void Open(Tab t, bool first = false)
        {
            if (t != Tab) _say.Active = false; if (!first && t == Tab) { if (t == Tab.Home) _a.Begin(); return; } if (Tab == Tab.Skins && t != Tab.Skins && _look != S.skin) { _look = S.skin; R.Dress(S.skin); } Tab = t; _pageT = 0; if (_page) Ui.Destroy(_page); _page = Ui.Group(_root, Vector2.zero, "page"); Tabs(); if (t == Tab.Home) Home(); else if (t == Tab.Skins) Skins(); else if (t == Tab.Ups) Ups(); else Donate();
            if (first) return; var p = _page; Tween.Go(0.18f, k => { if (p) p.localPosition = new Vector3(0, -260 * (1 - Ease.Back(k)), 0); }); Sfx.Play("whoosh", 0.3f, 1.3f);
        }
        void Again() { var t = Tab; if (_page) Ui.Destroy(_page); _page = Ui.Group(_root, Vector2.zero, "page"); Tabs(); if (t == Tab.Skins) Skins(); else if (t == Tab.Ups) Ups(); else if (t == Tab.Donate) Donate(); else Home(); }
        void Panel(float h, float y0 = 200) => Ui.Pane(_page, new Vector2(0, Ui.Bottom + y0 + h * 0.5f), new Vector2(1020, h), 52, 20, true);

        // ================================================================= играть
        void Home()
        {
            float t = Ui.Top; _logo = Logo.Make(_page, new Vector2(0, t - 235), 900, 23).tr; Ui.Air(_page, Loc.T("УРОВЕНЬ ", "LEVEL ") + S.level + "  ·  " + LevelGenerator.Name(R.Plan.District), new Vector2(0, t - 372), 48, Color.white, 23, -900); Ui.Air(_page, LevelGenerator.Name(R.Plan.Law), new Vector2(0, t - 430), 40, Ui.Gold, 23, -900);
            var tips = Loc.A("если страшно, беги быстрее|с дороги можно спрыгнуть. почти везде|палец отпустил — постоял, подумал|свайп вниз — передумал|на людей можно прыгать. вежливо|голуби знают больше, чем говорят|донат не помогает. проверяли|батут всегда рядом|второй тап в воздухе — сальто|мамалыгу режут ниткой|пацаны прикроют один раз", "if it's scary, run faster|you can jump off the road. almost anywhere|let go and he'll stop to think|swipe down to change your mind|you can jump on people. politely|pigeons know more than they say|donating doesn't help. we checked|there's always a trampoline nearby|tap in mid-air for a flip|mamalyga is cut with thread|the lads will cover you once");
            Ui.Air(_page, tips[(S.runs * 3 + S.level) % tips.Length], new Vector2(0, Ui.Bottom + 588), 38, Ui.Soft, 23, -960); var goods = Loc.A("ПОДАРОК|ДЕЛА|МАГНИТЫ", "GIFT|TASKS|MAGNETS"); for (int i = 0; i < 3; i++) { int left = i == 0 ? Gifts.Ready(S, _a.Today) ? 1 : 0 : i == 1 ? Tasks.Waiting(S) : S.parcels; var b = new Btn(_page, PillAt(i), new Vector2(276, 116), "", Ui.Glass, i == 0 ? _a.Gift : i == 1 ? _a.Chores : (Action)_a.Magnets, 23, 40, null, 58); new Label(b.tr, i == 0 ? "🎁" : i == 1 ? "📋" : App.FridgeIcon, new Vector3(-88, 2, 0), 80, Color.white, Color.clear, 0, true, 28); Ui.Text(b.tr, goods[i], new Vector2(-36, 1), 36, Color.white, 28, -152, -1); if (left > 0) { Badge(b.tr, new Vector2(116, 46), left, 29); b.Pulse = true; } } new Btn(_page, Play, new Vector2(860, 176), Loc.T("ПОГНАЛИ!", "LET'S GO!"), Ui.Main, _a.Begin, 27, 104, null, 60).Pulse = true;
        }

        // ================================================================= скины: листай, герой сразу переодевается
        void Skins()
        {
            var d = SkinCatalog.All[_look]; bool own = S.Owns(_look), on = _look == S.skin, can = S.coins >= d.Price; Panel(400); float y = Ui.Bottom + 200; Ui.Text(_page, d.Name, new Vector2(-440, y + 328), 70, Color.white, 25, -660, -1); Ui.Text(_page, d.About, new Vector2(-440, y + 258), 42, Ui.Soft, 25, -860, -1); Ui.Text(_page, (_look + 1) + " / " + SkinCatalog.All.Length, new Vector2(440, y + 330), 44, Ui.Gold, 25, 0, 1); int n = SkinCatalog.All.Length; float st = 880f / n;
            for (int i = 0; i < n; i++) Ui.Rect(_page, new Vector2(-440 + st * (i + 0.5f), y + 200), new Vector2(st - 8, i == _look ? 14 : 8), 7, i == _look ? Ui.Main : S.Owns(i) ? new Color(1, 1, 1, 0.55f) : new Color(1, 1, 1, 0.14f), 25); // полоска: золотой — на экране, белые — уже есть
            _buy = new Btn(_page, new Vector2(0, Ui.Bottom + 283), new Vector2(880, 132), on ? Loc.T("НАДЕТО", "WEARING IT") : own ? Loc.T("НАДЕТЬ", "WEAR IT") : Loc.T("КУПИТЬ ЗА ", "BUY FOR ") + d.Price + " " + Loc.Mama, on || !own && !can ? Ui.Dim : Ui.Main, BuySkin, 27, 66); _buy.Pulse = !on && (own || can);
            for (int s = -1; s <= 1; s += 2) { int k = s; new Btn(_page, new Vector2(s * 450, y + 720), new Vector2(120, 120), s < 0 ? "◀" : "▶", Ui.Glass, () => Flip(k), 27, 64, null, 60) { Pad = 30 }; }
        }
        void Flip(int k) { int n = SkinCatalog.All.Length; _look = (_look + k + n) % n; R.Dress(_look); R.Hero.Punch(5); R.Hero.Play(R.Hero.Current == Clip.Cheer ? Clip.Salute : Clip.Cheer, 0.15f); _emote = 1.6f; Sfx.Play("pop", 0.6f, 0.9f + 0.03f * _look); Again(); }
        void BuySkin()
        {
            var d = SkinCatalog.All[_look]; if (_look == S.skin) { Say(Loc.T("оно уже на мне", "I'm already wearing it")); return; } if (!S.Owns(_look)) { if (!Pay(d.Price)) return; S.skinsOwned |= 1 << _look; _a.Give(Feat.Skin); Fx.Confetti(R.Hero.HeadPos, 80, 7, 1.5f); Sfx.Play("win", 0.7f); Say(Loc.T("мне идёт?", "does it suit me?")); } else Sfx.Play("good", 0.6f); S.skin = _look; R.Dress(_look); R.Hero.Punch(7); R.Hero.Play(Clip.DanceA, 0.15f); _emote = 3; _a.Saves.Save(); Again();
        }

        // ================================================================= прокачка
        void Ups()
        {
            Panel(850); float y = Ui.Bottom + 200 + 850 - 92; var nm = Loc.A("СИЛА|ДОХОД|МАГНИТ|ПРЫЖОК|ПАЦАНЫ", "POWER|INCOME|MAGNET|JUMP|THE LADS"); var ic = new[] { "💪", Loc.Mama, "🧲", "🦘", "🤝" };
            for (int i = 0; i < 5; i++)
            {
                var u = (Up)i; int l = S.Lvl(u), c = Economy.UpgradeCost(u, l); bool max = l >= Economy.Max[i], can = !max && S.coins >= c; float yy = y - i * 166; var g = Ui.Group(_page, new Vector2(0, yy), "up"); if (i < 4) Ui.Rect(g, new Vector2(0, -83), new Vector2(920, 2), 0, Ui.Line, 23); new Label(g, ic[i], new Vector3(-420, 0, 0), 96, Color.white, Color.clear, 0, true, 25);
                Ui.Text(g, nm[i], new Vector2(-345, 26), 48, Color.white, 25, -330, -1); if (l > 0) Ui.Text(g, Loc.T("ур. ", "lv. ") + (l + 1), new Vector2(150, 26), 38, Ui.Gold, 25, 0, 1); Ui.Text(g, About(u, l), new Vector2(-345, -28), 35, Ui.Soft, 25, -500, -1); new Btn(g, new Vector2(330, 0), new Vector2(270, 104), max ? Loc.T("МАКС", "MAX") : c + " " + Loc.Mama, can ? Ui.Main : Ui.Dim, () => Raise(u), 27, 52, null, 52);
            }
        }
        static string About(Up u, int l) { switch (u) { case Up.Power: return Loc.T("старт с силой ", "start with power ") + LevelGenerator.StartPower(l); case Up.Income: return Loc.T("мамалыги больше: ×", "more mamalyga: ×") + Economy.Income(l).ToString("0.##"); case Up.Magnet: return l == 0 ? Loc.T("мамалыга сама приходит", "mamalyga comes to you") : Loc.T("ловит за ", "reaches ") + Economy.MagnetRadius(l).ToString("0.#") + Loc.T(" м", " m"); case Up.Jump: return Loc.T("выше неба, ниже голубей", "above the sky, below the pigeons"); default: return l == 0 ? Loc.T("бегут с тобой со старта", "run with you from the start") : Loc.T("бегут рядом: ", "running along: ") + l; } }
        void Raise(Up u)
        {
            int l = S.Lvl(u); if (l >= Economy.Max[(int)u]) { Say(Loc.T("дальше некуда", "that's as far as it goes")); return; } if (!Pay(Economy.UpgradeCost(u, l))) return; S.Raise(u); var h = R.Hero; if (u == Up.Power) { R.St.Power = LevelGenerator.StartPower(S.powerLvl); h.Play(Clip.Bang, 0.1f); } else if (u == Up.Crew) { R.AddLad(); h.Play(Clip.Wave, 0.1f); } else h.Play(u == Up.Jump ? Clip.Jump : Clip.Cheer, 0.1f, 1, true); _emote = 1.4f; h.Punch(6); Fx.Confetti(h.HeadPos, 26, 5); _a.Saves.Save(); Again();
        }
        bool Pay(int c) { if (S.coins < c) { Sfx.Play("error", 0.6f); Say(Loc.T("не хватает. пойдём заработаем", "not enough. let's go earn some")); R.Hero.Feel(Mood.Sad, 1.5f); return false; } S.coins -= c; Sfx.Play("good", 0.8f); Haptics.Medium(); return true; }

        // ================================================================= донат
        void Donate()
        {
            const float H = 1010; Panel(H); float y = Ui.Bottom + 200; Ui.Text(_page, Loc.T("ДОНАТ", "DONATE"), new Vector2(-440, y + H - 74), 70, Color.white, 25, 0, -1); Ui.Text(_page, Loc.T("деньги не списываются. смысла тоже нет", "no money is charged. no point either"), new Vector2(-440, y + H - 136), 36, Ui.Soft, 25, -880, -1); int pages = (DonateShop.All.Length + 3) / 4;
            for (int i = 0; i < 4; i++)
            {
                int n = _donPage * 4 + i; if (n >= DonateShop.All.Length) break; var d = DonateShop.All[n]; var col = Palette.Hex(d.Color); var g = Ui.Group(_page, new Vector2(i % 2 == 0 ? -246 : 246, y + H - 348 - (i / 2) * 364), "deal"); Ui.Rect(g, Vector2.zero, new Vector2(470, 344), 40, new Color(col.r, col.g, col.b, 0.34f), new Color(col.r, col.g, col.b, 0.07f), 23); Ui.Edge(g, Vector2.zero, new Vector2(470, 344), 40, new Color(1, 1, 1, 0.30f), new Color(1, 1, 1, 0.05f), 24);
                new Label(g, d.Icon, new Vector3(-150, 82, 0), 128, Color.white, Color.clear, 0, true, 25); Ui.Text(g, d.Name, new Vector2(-66, 84), 44, Color.white, 25, d.Name.ToString().Length > 13 ? 280 : -280, -1); Ui.Text(g, d.About, new Vector2(0, -18), 33, Ui.Soft, 25, -430); new Btn(g, new Vector2(0, -102), new Vector2(410, 96), d.Price, Ui.Dim, () => _a.Buy(d), 27, 50, null, 48);
            }
            Ui.Text(_page, Loc.T("у тебя ничего: ", "nothing owned: ") + S.nothing + Loc.T(" шт.", " pcs."), new Vector2(0, y + 62), 38, Ui.Soft, 25, 480); for (int s = -1; s <= 1; s += 2) { int k = s; new Btn(_page, new Vector2(s * 410, y + 62), new Vector2(120, 88), s < 0 ? "◀" : "▶", Ui.Dim, () => { _donPage = (_donPage + k + pages) % pages; Sfx.Play("pop", 0.5f); Again(); }, 27, 48, null, 44); }
        }

        // ================================================================= герой в меню живой
        public void Say(string s, float dur = 0) { _say.Active = true; _say.Set(s); _sayT = dur > 0 ? dur : 1.4f + s.Length * 0.045f; Sfx.Voice(2 + s.Length / 4); }
        void Poke()
        {
            var h = R.Hero; _pokes++; _a.Task(TaskKind.Poke); h.Punch(9); h.Feel(_pokes % 4 == 3 ? Mood.Angry : Mood.Shock, 0.9f); Sfx.Play("boing", 0.6f, 0.9f + 0.05f * (_pokes % 6)); Haptics.Light(); h.Play(_pokes % 3 == 0 ? Clip.Stumble : _pokes % 3 == 1 ? Clip.Push : Clip.HandsFace, 0.08f, 1, true); _emote = 0.9f; Say(R.Hud.Line("poke")); if (_pokes == 10) { _a.Give(Feat.Poke); h.Play(Clip.Kazachok, 0.15f); _emote = 5; Fx.Confetti(h.HeadPos, 60, 7, 1.4f); }
        }
        public void Tick(bool blocked)
        {
            bool ph = _a.Phone.K > 0; if (_page && _page.gameObject.activeSelf == ph) { _page.gameObject.SetActive(!ph); _tabs.gameObject.SetActive(!ph); } // достал телефон — остаются только герой и телефон
            float dt = Clock.Udt; _t += dt; _pageT += dt; _shownF = Mathf.Abs(_shownF - S.coins) < 1 ? S.coins : Mathf.Lerp(_shownF, S.coins, Ease.K(9, dt)); int c = Mathf.RoundToInt(_shownF); if (c != _shownCoins) { _shownCoins = c; _wallet.Set(c.ToString()); } if (Tab == Tab.Home && _logo) { float k = (1 + 0.018f * Sfx.Beat) * Ease.Back(Mathf.Min(1, 0.2f + _pageT * 2.4f)); _logo.localScale = new Vector3(k, k, 1); _logo.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 1.3f) * 0.9f); }
            var h = R.Hero; if (_say.Active) { _sayT -= dt; var p = Ui.FromWorld(_a.Cam.C, h.HeadPos + Vector3.up * 0.62f); _say.tr.localPosition = new Vector3(Mathf.Clamp(p.x, -170, 170), Mathf.Min(p.y, Ui.Top - (Tab == Tab.Home ? 540 : 285)), 0); if (_sayT < 0) _say.Active = false; }
            var calm = h.Has(Clip.MenuIdle) ? Clip.MenuIdle : Clip.Idle; if (h.Current == Clip.Idle && calm != Clip.Idle) h.Play(calm, 0.3f); if ((_emote -= dt) < 0) { bool rest = h.Current != calm; if (rest) { h.Release(); h.Play(calm, 0.3f); _emote = 3.5f + 2 * Mathf.Abs(Mathf.Sin(_t)); } else { var set = new[] { Clip.Wave, Clip.Salute, Clip.Stand, Clip.Floss, Clip.Balance, Clip.Twist, Clip.HandsFace, Clip.Cheer }; bool small = calm != Clip.Idle && _fidget % 2 == 0; h.Play(small ? Clip.MenuFidget_LookAround + _fidget / 2 % 5 : set[(int)(_t * 1.7f) % set.Length], 0.25f); _fidget++; _emote = small ? 3 : 2.4f; if (!_say.Active && (int)_t % 2 == 0 && !blocked) Say(R.Hud.Line("idle")); } } if (blocked) return;
            if (Touch1.Tap) { var p = Ui.FromWorld(_a.Cam.C, h.tr.position + Vector3.up * 0.85f); var d = Ui.FromPx(Touch1.Pos) - p; if (Mathf.Abs(d.x) < 190 && Mathf.Abs(d.y) < 330) Poke(); }
            float dx = Touch1.Pos.x - Touch1.Start.x; if (Tab == Tab.Skins && Touch1.Up && Mathf.Abs(dx) > Screen.width * 0.12f) Flip(dx > 0 ? -1 : 1); if (Tab == Tab.Home && _pageT > 0.3f && Touch1.Held && Mathf.Abs(dx) > Screen.width * 0.06f) _a.Begin();
        }
        /// <summary>Камера меню: герой лицом к нам; на вкладках приподнят над панелью.</summary>
        public void Cam(Cam c, Vector3 p, bool snap)
        {
            float w = 0.16f * Mathf.Sin(Clock.UNow * 0.45f), h = Ui.H / Ui.W; bool tall = h > 2; // титульный кадр — сбоку, чтобы за героем был район, а не голая дорога
            if (Tab == Tab.Home) { float side = S.level % 2 == 0 ? -1 : 1, k = tall ? 1 : 1.16f; c.Set(p + new Vector3(side * (2.9f + w) * k, 1.42f + 0.05f * Mathf.Sin(Clock.UNow * 0.7f), -4.2f * k), p + new Vector3(-0.36f * side, tall ? 0.95f : 1.0f, 0), 42, 5); } else if (Tab == Tab.Skins) c.Set(p + new Vector3(0.7f + w, 1.25f, -5.0f), p + new Vector3(0, tall ? 0.42f : 0.36f, 0), 40, 6); else if (Tab == Tab.Ups) c.Set(p + new Vector3(0.3f + w, 1.35f, tall ? -6.3f : -7.4f), p + new Vector3(0, tall ? -0.30f : -0.45f, 0), 40, 6); else c.Set(p + new Vector3(0.3f + w, 1.3f, tall ? -6.6f : -9.6f), p + new Vector3(0, tall ? -0.55f : -1.13f, 0), 40, 6); if (snap) c.Snap();
        }
    }
}
