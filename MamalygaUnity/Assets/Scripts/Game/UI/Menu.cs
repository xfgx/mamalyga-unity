using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public enum Tab { Home, Skins, Ups, Donate }

    /// <summary>Главный экран: герой стоит лицом к игроку (можно тыкать), снизу четыре понятные вкладки. Всё полезное — за мамалыгу; донат — отдельная шутка.</summary>
    public sealed class Menu
    {
        readonly App _a; readonly Transform _root, _tabs; Transform _page; public Tab Tab { get; private set; } Label _wallet, _title, _say; float _t, _sayT, _emote = 4, _pageT; int _shownCoins = -1, _look, _pokes, _donPage; float _shownF; Btn _buy; Round R => _a.Round; SaveData S => _a.Save;
        static readonly string[] Icons = { "🏠", "👕", "⚡", "💎" }; static readonly Color Deep = Palette.Hex(0x1548A8), Line = Palette.Hex(0xDCEBFB), Soft = Palette.Hex(0x7A93B8);
        public Vector2 Play => new Vector2(0, Ui.Bottom + 340); public Vector2 TabAt(Tab t) => new Vector2(-405 + 270 * (int)t, Ui.Bottom + 75);

        public Menu(App a, Tab tab)
        {
            _a = a; _look = S.skin; _root = Ui.Group(Ui.Root, Vector2.zero, "menu"); float t = Ui.Top; var pill = Ui.Group(_root, new Vector2(-365, t - 60)); Ui.Rect(pill, Vector2.zero, new Vector2(310, 96), 48, new Color(0.05f, 0.22f, 0.55f, 0.5f), 20); new Label(pill, Loc.Mama, new Vector3(-102, 2, 0), 86, Ui.Gold, Palette.Hex(0x7A4A00), 0.18f, true, 22); _wallet = Ui.Stroke(pill, S.coins.ToString(), new Vector2(36, 2), 62, Color.white, Ui.Ink, 22, 200); _shownF = S.coins;
            new Btn(_root, new Vector2(330, t - 60), new Vector2(150, 96), "🏆 " + S.FeatCount, new Color(0.24f, 0.55f, 0.95f), a.Trophies, 20, 48, null, 34); new Btn(_root, new Vector2(190, t - 60), new Vector2(104, 96), "🎵", new Color(0.42f, 0.36f, 0.95f), a.Phone.Toggle, 20, 58, null, 34); new Btn(_root, new Vector2(470, t - 60), new Vector2(104, 96), "⚙", new Color(0.24f, 0.55f, 0.95f), a.Settings, 20, 64, null, 34);
            _tabs = Ui.Group(_root, Vector2.zero, "tabs"); _say = Ui.Stroke(_root, "", Vector2.zero, 50, Color.white, Label.Ink, 58, 700, 0, 0.40f); _say.Active = false; Open(tab, true);
        }
        public void Close() { var m = _root; foreach (var b in Ui.Buttons) if (b.tr && b.tr.IsChildOf(m)) b.Enabled = false; Tween.Go(0.22f, k => { if (m) m.localScale = new Vector3(1 + 0.35f * k, 1 + 0.35f * k, 1); }, () => { if (m) Ui.Destroy(m); }); }
        public void Destroy() { if (_root) Ui.Destroy(_root); }

        void Tabs()
        {
            for (int i = _tabs.childCount - 1; i >= 0; i--) Ui.Destroy(_tabs.GetChild(i)); var names = Loc.A("ИГРА|СКИНЫ|ПРОКАЧКА|ДОНАТ", "PLAY|SKINS|UPGRADES|DONATE"); var col = new[] { Ui.Green, Ui.Cyan, Palette.Hex(0xFF9A2E), Palette.Hex(0xA05CFF) }; Ui.Rect(_tabs, new Vector2(0, Ui.Bottom + 40), new Vector2(Ui.W + 40, 240), 0, new Color(0.05f, 0.20f, 0.50f, 0.42f), 24);
            for (int i = 0; i < 4; i++) { var t = (Tab)i; bool on = t == Tab; var b = new Btn(_tabs, TabAt(t) + new Vector2(0, on ? 16 : 0), new Vector2(252, 150), Icons[i], on ? col[i] : Color.Lerp(col[i], Palette.Hex(0x3E6BB8), 0.72f), () => Open(t), 26, 74, names[i], 36); b.Sub.Fill = Color.white; b.Title.tr.localPosition = new Vector3(0, 32, 0); b.Sub.tr.localPosition = new Vector3(0, -42, 0); if (!on && Hint(t)) { var d = Ui.Rect(b.tr, new Vector2(106, 60), new Vector2(40, 40), 20, Ui.Red, 34); } }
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
        void Panel(float h, float y0 = 175) { Ui.Rect(_page, new Vector2(0, Ui.Bottom + y0 + h * 0.5f - 10), new Vector2(1030, h), 56, Palette.Hex(0xA9CDF2), 21); Ui.Rect(_page, new Vector2(0, Ui.Bottom + y0 + h * 0.5f), new Vector2(1030, h), 56, Ui.Panel, 22); }

        // ================================================================= играть
        void Home()
        {
            float t = Ui.Top; _title = Ui.Stroke(_page, Loc.T("МАМАЛЫГА", "MAMALYGA"), new Vector2(0, t - 245), 186, Color.white, Deep, 23, 980, 0, 0.30f); Ui.Stroke(_page, Loc.T("игра про то, как ты отвлёкся", "a game about getting distracted"), new Vector2(0, t - 365), 46, Palette.Hex(0xFFE100), Label.Ink, 22, 960, 0, 0.36f);
            var c = Ui.Group(_page, new Vector2(0, t - 500)); Ui.Rect(c, Vector2.zero, new Vector2(760, 150), 46, new Color(0.05f, 0.22f, 0.55f, 0.5f), 21); Ui.Stroke(c, Loc.T("УРОВЕНЬ ", "LEVEL ") + S.level + " · " + LevelGenerator.Name(R.Plan.District), new Vector2(0, 28), 54, Color.white, Ui.Ink, 23, -710); Ui.Stroke(c, LevelGenerator.Name(R.Plan.Law), new Vector2(0, -34), 42, Ui.Gold, Ui.Ink, 23, -710);
            var tips = Loc.A("совет: если страшно, беги быстрее|совет: с дороги можно спрыгнуть. почти везде|совет: палец отпустил — постоял, подумал|совет: свайп вниз — передумал|совет: на людей можно прыгать. вежливо|совет: голуби знают больше, чем говорят|совет: донат не помогает. проверяли|совет: батут всегда рядом|совет: второй тап в воздухе — сальто|совет: мамалыгу режут ниткой|совет: пацаны прикроют один раз", "tip: if it's scary, run faster|tip: you can jump off the road. almost anywhere|tip: let go and he'll stop to think|tip: swipe down to change your mind|tip: you can jump on people. politely|tip: pigeons know more than they say|tip: donating doesn't help. we checked|tip: there's always a trampoline nearby|tip: tap in mid-air for a flip|tip: mamalyga is cut with thread|tip: the lads will cover you once");
            Ui.Stroke(_page, tips[(S.runs * 3 + S.level) % tips.Length], new Vector2(0, Ui.Bottom + 505), 40, Color.white, Ui.Ink, 23, 960, 0, 0.32f); new Btn(_page, Play, new Vector2(760, 200), Loc.T("ПОГНАЛИ!", "LET'S GO!"), Ui.Green, _a.Begin, 27, 118, null, 60).Pulse = true;
        }

        // ================================================================= скины: листай, герой сразу переодевается
        void Skins()
        {
            var d = SkinCatalog.All[_look]; bool own = S.Owns(_look), on = _look == S.skin, can = S.coins >= d.Price; Panel(440); float y = Ui.Bottom + 175; Ui.Text(_page, d.Name, new Vector2(0, y + 368), 82, Ui.Ink, 25, 760); Ui.Text(_page, d.About, new Vector2(0, y + 288), 44, Soft, 25, 900); Ui.Text(_page, (_look + 1) + "/" + SkinCatalog.All.Length + Loc.T(" · есть ", " · owned ") + S.OwnedCount, new Vector2(0, y + 228), 36, Soft, 25);
            _buy = new Btn(_page, new Vector2(0, y + 108), new Vector2(700, 150), on ? Loc.T("НАДЕТО", "WEARING IT") : own ? Loc.T("НАДЕТЬ", "WEAR IT") : Loc.T("КУПИТЬ ЗА ", "BUY FOR ") + d.Price + " " + Loc.Mama, on ? Palette.Hex(0x8FA3C7) : own ? Ui.Cyan : can ? Ui.Green : Palette.Hex(0x8FA3C7), BuySkin, 27, 72); _buy.Pulse = !on && (own || can);
            for (int s = -1; s <= 1; s += 2) { int k = s; new Btn(_page, new Vector2(s * 440, y + 690), new Vector2(140, 170), s < 0 ? "◀" : "▶", new Color(0.24f, 0.55f, 0.95f), () => Flip(k), 27, 84, null, 50); }
        }
        void Flip(int k) { int n = SkinCatalog.All.Length; _look = (_look + k + n) % n; R.Dress(_look); R.Hero.Punch(5); R.Hero.Play(R.Hero.Current == Clip.Cheer ? Clip.Salute : Clip.Cheer, 0.15f); _emote = 1.6f; Sfx.Play("pop", 0.6f, 0.9f + 0.03f * _look); Again(); }
        void BuySkin()
        {
            var d = SkinCatalog.All[_look]; if (_look == S.skin) { Say(Loc.T("оно уже на мне", "I'm already wearing it")); return; } if (!S.Owns(_look)) { if (!Pay(d.Price)) return; S.skinsOwned |= 1 << _look; _a.Give(Feat.Skin); Fx.Confetti(R.Hero.HeadPos, 80, 7, 1.5f); Sfx.Play("win", 0.7f); Say(Loc.T("мне идёт?", "does it suit me?")); } else Sfx.Play("good", 0.6f); S.skin = _look; R.Dress(_look); R.Hero.Punch(7); R.Hero.Play(Clip.DanceA, 0.15f); _emote = 3; _a.Saves.Save(); Again();
        }

        // ================================================================= прокачка
        void Ups()
        {
            Panel(850); float y = Ui.Bottom + 175 + 850 - 90; var nm = Loc.A("СИЛА|ДОХОД|МАГНИТ|ПРЫЖОК|ПАЦАНЫ", "POWER|INCOME|MAGNET|JUMP|THE LADS"); var ic = new[] { "💪", Loc.Mama, "🧲", "🦘", "🤝" }; var col = new[] { Ui.Cyan, Ui.Green, Palette.Hex(0xE93B4E), Palette.Hex(0xA05CFF), Palette.Hex(0xFF9A2E) };
            for (int i = 0; i < 5; i++)
            {
                var u = (Up)i; int l = S.Lvl(u), c = Economy.UpgradeCost(u, l); bool max = l >= Economy.Max[i]; float yy = y - i * 164; var g = Ui.Group(_page, new Vector2(0, yy), "up"); if (i < 4) Ui.Rect(g, new Vector2(0, -82), new Vector2(940, 4), 2, Line, 23); Ui.Rect(g, new Vector2(-435, 0), new Vector2(112, 112), 34, Color.Lerp(col[i], Color.white, 0.25f), col[i], 24); new Label(g, ic[i], new Vector3(-435, 2, 0), 76, Color.white, Color.Lerp(col[i], Ui.Ink, 0.4f), 0.12f, true, 25);
                Ui.Text(g, nm[i] + (l > 0 ? "  " + Loc.T("ур. ", "lv. ") + (l + 1) : ""), new Vector2(-355, 28), 50, Ui.Ink, 25, -510, -1); Ui.Text(g, About(u, l), new Vector2(-355, -28), 36, Soft, 25, -510, -1); var b = new Btn(g, new Vector2(330, 4), new Vector2(300, 108), max ? Loc.T("МАКС", "MAX") : c + " " + Loc.Mama, max || S.coins < c ? Palette.Hex(0x8FA3C7) : Ui.Green, () => Raise(u), 27, 56); b.Pulse = !max && S.coins >= c;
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
            const float H = 1010; Panel(H); float y = Ui.Bottom + 175; Ui.Text(_page, Loc.T("ДОНАТ", "DONATE"), new Vector2(0, y + H - 66), 76, Palette.Hex(0x7A3BD9), 25); Ui.Text(_page, Loc.T("деньги не списываются. смысла тоже нет", "no money is charged. no point either"), new Vector2(0, y + H - 128), 38, Soft, 25, 940); int pages = (DonateShop.All.Length + 3) / 4;
            for (int i = 0; i < 4; i++) { int n = _donPage * 4 + i; if (n >= DonateShop.All.Length) break; var d = DonateShop.All[n]; var col = Palette.Hex(d.Color); var g = Ui.Group(_page, new Vector2(i % 2 == 0 ? -250 : 250, y + H - 340 - (i / 2) * 370), "deal"); Ui.Rect(g, Vector2.zero, new Vector2(480, 350), 40, Color.Lerp(col, Color.white, 0.80f), 23); new Label(g, d.Icon, new Vector3(-165, 90, 0), 120, col, Color.white, 0.10f, true, 25); Ui.Text(g, d.Name, new Vector2(48, 92), 46, Ui.Ink, 25, d.Name.ToString().Length > 13 ? 300 : -300); Ui.Text(g, d.About, new Vector2(0, -2), 34, Soft, 25, -440); new Btn(g, new Vector2(0, -98), new Vector2(400, 104), d.Price, col, () => _a.Buy(d), 27, 54); }
            Ui.Text(_page, Loc.T("у тебя ничего: ", "nothing owned: ") + S.nothing + Loc.T(" шт.", " pcs."), new Vector2(0, y + 52), 38, Soft, 25, 480); for (int s = -1; s <= 1; s += 2) { int k = s; new Btn(_page, new Vector2(s * 400, y + 58), new Vector2(150, 84), s < 0 ? "◀" : "▶", Palette.Hex(0xA05CFF), () => { _donPage = (_donPage + k + pages) % pages; Sfx.Play("pop", 0.5f); Again(); }, 27, 54, null, 30); }
        }
        public void Refresh() => Again();

        // ================================================================= герой в меню живой
        public void Say(string s, float dur = 0) { _say.Active = true; _say.Set(s); _sayT = dur > 0 ? dur : 1.4f + s.Length * 0.045f; Sfx.Voice(2 + s.Length / 4); }
        void Poke()
        {
            var h = R.Hero; _pokes++; h.Punch(9); h.Feel(_pokes % 4 == 3 ? Mood.Angry : Mood.Shock, 0.9f); Sfx.Play("boing", 0.6f, 0.9f + 0.05f * (_pokes % 6)); Haptics.Light(); h.Play(_pokes % 3 == 0 ? Clip.Stumble : _pokes % 3 == 1 ? Clip.Push : Clip.HandsFace, 0.08f, 1, true); _emote = 0.9f; Say(R.Hud.Line("poke")); if (_pokes == 10) { _a.Give(Feat.Poke); h.Play(Clip.Kazachok, 0.15f); _emote = 5; Fx.Confetti(h.HeadPos, 60, 7, 1.4f); }
        }
        public void Tick(bool blocked)
        {
            float dt = Clock.Udt; _t += dt; _pageT += dt; _shownF = Mathf.Abs(_shownF - S.coins) < 1 ? S.coins : Mathf.Lerp(_shownF, S.coins, Ease.K(9, dt)); int c = Mathf.RoundToInt(_shownF); if (c != _shownCoins) { _shownCoins = c; _wallet.Set(c.ToString()); } if (Tab == Tab.Home && _title != null && _title.go) { float k = 1 + 0.03f * Sfx.Beat; _title.tr.localScale = new Vector3(k, k, 1); _title.tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 2) * 1.6f); }
            var h = R.Hero; if (_say.Active) { _sayT -= dt; var p = Ui.FromWorld(_a.Cam.C, h.HeadPos + Vector3.up * 0.62f); _say.tr.localPosition = new Vector3(Mathf.Clamp(p.x, -170, 170), Mathf.Min(p.y, Ui.Top - (Tab == Tab.Home ? 650 : 285)), 0); if (_sayT < 0) _say.Active = false; }
            if ((_emote -= dt) < 0) { bool rest = h.Current != Clip.Idle; if (rest) { h.Release(); h.Play(Clip.Idle, 0.3f); _emote = 3.5f + 2 * Mathf.Abs(Mathf.Sin(_t)); } else { var set = new[] { Clip.Wave, Clip.Salute, Clip.Stand, Clip.Floss, Clip.Balance, Clip.Twist, Clip.HandsFace, Clip.Cheer }; h.Play(set[(int)(_t * 1.7f) % set.Length], 0.25f); _emote = 2.4f; if (!_say.Active && (int)_t % 2 == 0 && !blocked) Say(R.Hud.Line("idle")); } } if (blocked) return;
            if (Touch1.Tap) { var p = Ui.FromWorld(_a.Cam.C, h.tr.position + Vector3.up * 0.85f); var d = Ui.FromPx(Touch1.Pos) - p; if (Mathf.Abs(d.x) < 190 && Mathf.Abs(d.y) < 330) Poke(); }
            float dx = Touch1.Pos.x - Touch1.Start.x; if (Tab == Tab.Skins && Touch1.Up && Mathf.Abs(dx) > Screen.width * 0.12f) Flip(dx > 0 ? -1 : 1); if (Tab == Tab.Home && _pageT > 0.3f && Touch1.Held && Mathf.Abs(dx) > Screen.width * 0.06f) _a.Begin();
        }
        /// <summary>Камера меню: герой лицом к нам; на вкладках приподнят над панелью.</summary>
        public void Cam(Cam c, Vector3 p, bool snap)
        {
            float w = 0.12f * Mathf.Sin(Clock.UNow * 0.6f), h = Ui.H / Ui.W; if (Tab == Tab.Home) c.Set(p + new Vector3(0.35f + w, 1.35f, h > 2 ? -5.6f : -7.1f), p + new Vector3(0, h > 2 ? 0.80f : 1.06f, 0), 40, 6); else if (Tab == Tab.Skins) c.Set(p + new Vector3(0.7f + w, 1.45f, -5.2f), p + new Vector3(0, 0.47f, 0), 40, 6); else if (Tab == Tab.Ups) c.Set(p + new Vector3(0.3f + w, 1.5f, -6.3f), p + new Vector3(0, h > 2 ? -0.30f : -0.55f, 0), 40, 6); else c.Set(p + new Vector3(0.3f + w, 1.4f, -6.6f), p + new Vector3(0, h > 2 ? -0.55f : -0.95f, 0), 40, 6); if (snap) c.Snap();
        }
    }
}
