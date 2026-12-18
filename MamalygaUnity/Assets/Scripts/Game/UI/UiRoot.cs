using System.Linq;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Интерфейс на IMGUI (без пакетов UI): меню, HUD, итоги, скины, «Деньги на ветер», настройки, профиль.
    /// Макет 1080×1920, масштабируется под экран. Подсказки — по краям, центр экрана свободен.</summary>
    public sealed class UiRoot : MonoBehaviour
    {
        public GameRoot game;
        float _s; Rect _sa; float W => _sa.width / _s; float H => _sa.height / _s;
        GUIStyle _title, _big, _txt, _small, _btn, _btnSmall, _panel, _center, _hint;
        Texture2D _white; Vector2 _scroll; string _toast; float _toastUntil; string _skinSel; string _confirmLot; string _modal;
        static readonly Color Ink = new Color(0.08f, 0.16f, 0.3f), Blue = new Color(0.22f, 0.7f, 0.91f), BlueDark = new Color(0.09f, 0.48f, 0.72f);

        void EnsureStyles()
        {
            if (_title != null) return;
            _white = new Texture2D(1, 1); _white.SetPixel(0, 0, Color.white); _white.Apply();
            var f = TextKit.Font;
            _title = new GUIStyle(GUI.skin.label) { font = f, fontSize = 84, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true }; _title.normal.textColor = Color.white;
            _big = new GUIStyle(_title) { fontSize = 60 };
            _txt = new GUIStyle(GUI.skin.label) { font = f, fontSize = 40, wordWrap = true, alignment = TextAnchor.UpperLeft }; _txt.normal.textColor = Ink;
            _small = new GUIStyle(_txt) { fontSize = 32 };
            _center = new GUIStyle(_txt) { alignment = TextAnchor.MiddleCenter };
            _hint = new GUIStyle(_center) { fontSize = 34 }; _hint.normal.textColor = Color.white;
            _btn = new GUIStyle(GUI.skin.button) { font = f, fontSize = 46, fontStyle = FontStyle.Bold, wordWrap = true };
            _btn.normal.background = Tex(Blue); _btn.hover.background = Tex(Blue); _btn.active.background = Tex(BlueDark);
            _btn.normal.textColor = _btn.hover.textColor = _btn.active.textColor = Color.white;
            _btnSmall = new GUIStyle(_btn) { fontSize = 34 };
            _panel = new GUIStyle(GUI.skin.box); _panel.normal.background = Tex(new Color(1, 1, 1, 0.93f));
        }
        Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        void Toast(string s, float sec = 2f) { _toast = s; _toastUntil = Time.unscaledTime + sec; }

        void OnGUI()
        {
            // раскладка по ширине и безопасной области экрана (вырезы, скругления)
            _sa = Screen.safeArea; if (_sa.width < 10) _sa = new Rect(0, 0, Screen.width, Screen.height);
            _s = Mathf.Min(_sa.width / 1080f, _sa.height / 1920f); EnsureStyles();
            GUI.matrix = Matrix4x4.TRS(new Vector3(_sa.x, Screen.height - _sa.yMax, 0), Quaternion.identity, new Vector3(_s, _s, 1));
            game.menu.ShowModel(game.screen == Screen2.Menu || game.screen == Screen2.Skins);
            GestureInput.BlockedRects.Clear();
            if (_modal != null) { Modal(); return; }
            switch (game.screen)
            {
                case Screen2.Menu: Menu(); break;
                case Screen2.Skins: Skins(); break;
                case Screen2.Shop: Shop(); break;
                case Screen2.Settings: Settings(); break;
                case Screen2.Profile: Profile(); break;
                case Screen2.Run: Hud(); break;
                case Screen2.Pause: Hud(); PauseMenu(); break;
                case Screen2.Results: Results(); break;
            }
            if (_toast != null && Time.unscaledTime < _toastUntil)
            {
                var r = new Rect(W / 2 - 420, H - 330, 840, 120); Box(r, new Color(0.1f, 0.2f, 0.35f, 0.9f));
                GUI.Label(r, _toast, _hint);
            }
        }

        void Box(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, _white); GUI.color = old; }
        bool Btn(Rect r, string t, GUIStyle st = null) => GUI.Button(r, t, st ?? _btn);
        Rect Row(ref float y, float h, float pad = 24) { var r = new Rect(60, y, W - 120, h); y += h + pad; return r; }
        void Wallet(float y, float scale = 1f)
        {
            var st = new GUIStyle(_big) { fontSize = (int)(54 * scale) }; st.normal.textColor = Ink;
            GUI.Label(new Rect(0, y, W, 90 * scale), "В кошельке: " + game.saves.Data.wallet + " мамалыги", st);
        }

        // ——— экраны
        void Menu()
        {
            var d = game.saves.Data;
            GUI.Label(new Rect(0, 90, W, 120), "МАМАЛЫГА", _title);
            var sub = new GUIStyle(_center) { fontSize = 38 }; sub.normal.textColor = Ink;
            GUI.Label(new Rect(0, 210, W, 70), "Абсолют абсурда и СДВГ", sub);
            Wallet(290);
            float y = H - 900; // кнопки снизу, модель — между заголовком и «Бежать»
            if (Btn(Row(ref y, 150), "БЕЖАТЬ")) game.StartRun();
            var half = (W - 144) / 2;
            if (Btn(new Rect(60, y, half, 120), "Скины", _btnSmall)) { game.screen = Screen2.Skins; _skinSel = d.equippedSkin; }
            if (Btn(new Rect(84 + half, y, half, 120), "Деньги на ветер", _btnSmall)) { game.screen = Screen2.Shop; _scroll = Vector2.zero; }
            y += 144;
            if (Btn(new Rect(60, y, half, 120), "Профиль", _btnSmall)) game.screen = Screen2.Profile;
            if (Btn(new Rect(84 + half, y, half, 120), "Настройки", _btnSmall)) game.screen = Screen2.Settings;
            y += 144;
            if (WasteShop.EffectOn(d, "free_button") && Btn(Row(ref y, 110), "Бесплатно", _btnSmall)) Toast("Сэкономлено 0");
            var foot = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter }; foot.normal.textColor = Ink;
            GUI.Label(new Rect(0, H - 120, W, 60), "Цель: пушка → сальто → вершина (×5)", foot);
        }

        void Header(string t, ref float y)
        {
            Box(new Rect(0, 0, W, 200), Blue);
            GUI.Label(new Rect(0, 50, W, 120), t, _big);
            if (Btn(new Rect(30, 50, 150, 100), "←", _btnSmall)) { game.screen = Screen2.Menu; game.menu.Preview(game.saves.Data.equippedSkin); }
            y = 230;
        }

        void Skins()
        {
            var d = game.saves.Data; float y = 0; Header("Скины", ref y);
            Wallet(y); y += 100;
            var sel = SkinCatalog.Get(_skinSel ?? d.equippedSkin);
            var p = new Rect(40, y, W - 80, 170); Box(p, new Color(1, 1, 1, 0.9f));
            GUI.Label(new Rect(70, y + 10, W - 140, 60), sel.Name, new GUIStyle(_txt) { fontSize = 46, fontStyle = FontStyle.Bold });
            GUI.Label(new Rect(70, y + 75, W - 140, 90), sel.Blurb + "  Возможности, габариты и анимации — как у всех.", _small);
            y += 190;
            bool owned = d.ownedSkins.Contains(sel.Id);
            string act = d.equippedSkin == sel.Id ? "Надето" : owned ? "Надеть" : "Купить за " + sel.Price + " мамалыги";
            if (Btn(Row(ref y, 120), act) && d.equippedSkin != sel.Id) { Economy.TryBuySkin(game.saves, sel.Id, out var msg); Toast(msg); }
            // список (модель в движении показывается на подиуме за интерфейсом)
            float listTop = 1080, listH = H - listTop - 40;
            _scroll = GUI.BeginScrollView(new Rect(40, listTop, W - 80, listH), _scroll, new Rect(0, 0, W - 120, SkinCatalog.All.Count * 112));
            int i = 0;
            foreach (var s in SkinCatalog.All)
            {
                string tag = d.equippedSkin == s.Id ? "  ✓ надето" : d.ownedSkins.Contains(s.Id) ? "  куплено" : "  " + s.Price;
                if (GUI.Button(new Rect(0, i * 112, W - 120, 100), s.Name + tag, _btnSmall)) { _skinSel = s.Id; game.menu.Preview(s.Id); }
                i++;
            }
            GUI.EndScrollView();
        }

        void Shop()
        {
            var d = game.saves.Data; float y = 0; Header("Деньги на ветер", ref y);
            if (game.store.IsTest) { var r = Row(ref y, 70, 10); Box(r, new Color(1f, 0.85f, 0.3f)); GUI.Label(r, "ТЕСТОВАЯ ВИТРИНА — без списаний", _center); }
            var bal = new GUIStyle(_big) { fontSize = (int)(48 * (WasteShop.EffectOn(d, "more_money") ? 1.03f : 1f)) }; bal.normal.textColor = Ink;
            GUI.Label(Row(ref y, 80, 6), "Баланс: " + d.wallet, bal);
            GUI.Label(Row(ref y, 110, 6), "Только бесполезные, но честно исполненные услуги. Никаких преимуществ, мамалыги, скинов и множителей.", _small);
            float top = y, h = H - top - 170;
            float itemH = 330;
            _scroll = GUI.BeginScrollView(new Rect(40, top, W - 80, h), _scroll, new Rect(0, 0, W - 120, WasteShop.Lots.Length * (itemH + 20)));
            float iy = 0;
            foreach (var lot in WasteShop.Lots)
            {
                var r = new Rect(0, iy, W - 120, itemH); Box(r, new Color(1, 1, 1, 0.92f));
                GUI.Label(new Rect(20, iy + 10, r.width - 40, 56), lot.Title, new GUIStyle(_txt) { fontStyle = FontStyle.Bold, fontSize = 42 });
                GUI.Label(new Rect(20, iy + 66, r.width - 40, 120), lot.Promise, _small);
                GUI.Label(new Rect(20, iy + 186, r.width - 40, 44), "Длительность: " + lot.Duration + ". Преимуществ: нет.", _small);
                var offer = WasteShop.OfferFor(d, game.store, lot.Id, out var price);
                var br = new Rect(20, iy + 236, r.width - 40, 80);
                switch (offer)
                {
                    case WasteShop.Offer.Buy: if (GUI.Button(br, "Купить · " + price, _btnSmall)) _confirmLot = lot.Id; break;
                    case WasteShop.Offer.FreeJoke: if (GUI.Button(br, "Взять бесплатно · " + price, _btnSmall)) { WasteShop.Grant(game.saves, lot.Id); PlayLot(lot.Id); } break;
                    case WasteShop.Offer.Disabled: GUI.Label(br, "Оплата отключена", _center); break;
                    default:
                        float hw = (br.width - 20) / 2;
                        if (GUI.Button(new Rect(br.x, br.y, hw, br.height), "Показать ещё раз", _btnSmall)) PlayLot(lot.Id);
                        if (lot.Id == "more_money" || lot.Id == "second_boom" || lot.Id == "pixel_estate" || lot.Id == "free_button" || lot.Id == "gold_pea")
                        { if (GUI.Button(new Rect(br.x + hw + 20, br.y, hw, br.height), WasteShop.EffectOn(d, lot.Id) ? "Выключить" : "Включить", _btnSmall)) WasteShop.Toggle(game.saves, lot.Id); }
                        break;
                }
                iy += itemH + 20;
            }
            GUI.EndScrollView();
            if (Btn(new Rect(60, H - 150, W - 120, 110), "Восстановить покупки", _btnSmall))
                game.store.Restore(ids => { foreach (var id in ids) if (WasteShop.Get(id) != null) WasteShop.Grant(game.saves, id); Toast("Покупки восстановлены"); });
            if (_confirmLot != null) ConfirmPurchase();
        }

        void ConfirmPurchase()
        {
            var lot = WasteShop.Get(_confirmLot); WasteShop.OfferFor(game.saves.Data, game.store, lot.Id, out var price);
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
            var r = new Rect(60, 560, W - 120, 700); Box(r, Color.white);
            GUI.Label(new Rect(100, 600, W - 200, 120), "Купить «" + lot.Title + "»?", new GUIStyle(_txt) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter });
            GUI.Label(new Rect(100, 730, W - 200, 260), lot.Promise + "\n\nЦена: " + price + "\nЭто шутка. Преимуществ в игре нет. Покупка однократная.", _small);
            if (Btn(new Rect(100, 1080, (W - 240) / 2, 130), "Купить")) { var id = _confirmLot; _confirmLot = null; game.store.Purchase(id, (ok, msg) => { if (ok) { WasteShop.Grant(game.saves, id); PlayLot(id); } Toast(msg); }); }
            if (Btn(new Rect(140 + (W - 240) / 2, 1080, (W - 240) / 2, 130), "Не надо", _btnSmall)) _confirmLot = null;
        }

        void PlayLot(string id)
        {
            switch (id)
            {
                case "free_button": Toast("В меню появилась кнопка «Бесплатно»"); break;
                case "pixel_estate": _modal = "pixel"; break;
                case "pigeon_rent": game.menu.RentPigeon(); Toast("Голубь арендован на 0,7 с", 1.2f); break;
                case "vip_air": game.menu.VipAir(); Toast("Ветер унёс VIP-воздух. В инвентаре: «Был воздух»", 2.6f); break;
                case "more_money": Toast("Цифры баланса на 3% крупнее. Сумма прежняя"); break;
                case "second_boom": Toast("После выстрела будет тихое «пум»"); Sfx.Pum(); break;
                case "gold_pea": Toast("Золотая горошина — в профиле"); break;
                case "nothing_receipt": _modal = "receipt"; break;
            }
        }

        void Modal()
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            var r = new Rect(60, 420, W - 120, 1000); Box(r, new Color(0.99f, 0.98f, 0.94f));
            string text = _modal == "pixel"
                ? "СВИДЕТЕЛЬСТВО\nо праве собственности\n\nОбъект: точка, 1 пиксель\nПланировка: однокомнатная точка\nПлощадь: 1 × 1\nВид из окна: на экран итогов"
                : "ЧЕК\n\nНичего — 1 шт.\nКомплектация полная.\nНДС: ничего.\n\nПодпись: ▌▌▌▌▌▌▌▌▌\n(Человек из кассовой ленты, налоговая)";
            GUI.Label(new Rect(110, 470, W - 220, 760), text, new GUIStyle(_txt) { fontSize = 44, alignment = TextAnchor.UpperCenter });
            if (_modal == "pixel") Box(new Rect(W / 2 - 60, 1000, 120, 120), Ink);
            if (Btn(new Rect(160, 1260, W - 320, 120), "Закрыть")) _modal = null;
        }

        void Settings()
        {
            var d = game.saves.Data; float y = 0; Header("Настройки", ref y); y += 30;
            if (Btn(Row(ref y, 130), "Автобег: " + (d.autorun ? "включён" : "выключен (держи палец — бег)"), _btnSmall)) { d.autorun = !d.autorun; game.saves.Save(); game.ApplySettings(); }
            if (Btn(Row(ref y, 130), "«Потише, я ем»: " + (d.quietMode ? "включено" : "выключено"), _btnSmall)) { d.quietMode = !d.quietMode; game.saves.Save(); game.ApplySettings(); }
            GUI.Label(Row(ref y, 120, 6), "Тихий режим: реже фоновые события, спокойнее камера, тише реплики. Награды не меняются.", _small);
            GUI.Label(Row(ref y, 60, 6), "Громкость: " + (int)(d.volume * 100) + "%", _txt);
            var nv = GUI.HorizontalSlider(Row(ref y, 60), d.volume, 0f, 1f);
            if (Mathf.Abs(nv - d.volume) > 0.01f) { d.volume = nv; game.ApplySettings(); }
            if (GUI.changed) game.saves.Save();
            if (d.purchasedLots.Contains("second_boom") && Btn(Row(ref y, 120), "Второй «пум»: " + (WasteShop.EffectOn(d, "second_boom") ? "вкл" : "выкл"), _btnSmall)) WasteShop.Toggle(game.saves, "second_boom");
            y += 30;
            GUI.Label(Row(ref y, 520, 6),
                "Управление:\n• бег — сам; ведение пальцем — направление\n• свайп вниз — тормоз; ещё раз — разворот\n• свайп вверх — прыжок; тап — бежать дальше\n• тап по предмету — действие\n• удержание на герое — танец\n• в висе: тап — подтянуться, вверх — вылезти, вниз — отпустить", _small);
            GUI.Label(Row(ref y, 300, 6),
                "Авторы ассетов:\n3D models: Asset Studio by Hornbill Games (hornbillgames.com/asset-studio)\nCustomizable Stickman — @thcyrax (CC BY 4.0)\n100 Avatars R2 — Polygonal Mind (CC BY 4.0)\nStylized Convenience Store — Skozy · Warehouse Essentials — Akash Jikadra (CC0) · PanelkaPack — Kureca (CC0)", _small);
        }

        void Profile()
        {
            var d = game.saves.Data; float y = 0; Header("Профиль", ref y); Wallet(y); y += 110;
            GUI.Label(Row(ref y, 60, 6), "Раундов: " + d.roundCounter + "   Скинов: " + d.ownedSkins.Count + "/" + SkinCatalog.All.Count, _txt);
            if (d.lastResultRound != null) GUI.Label(Row(ref y, 60, 6), "Последний итог: " + d.lastCollected + " × " + d.lastMultiplier + " = " + d.lastPayout, _txt);
            if (WasteShop.EffectOn(d, "gold_pea"))
            {
                var r = Row(ref y, 150, 10); Box(new Rect(r.x, r.y + 20, 110, 110), new Color(0.95f, 0.78f, 0.2f));
                GUI.Label(new Rect(r.x + 140, r.y, r.width - 140, r.height), "Золотая горошина\n«Это вообще не мамалыга»", _txt);
            }
            if (d.inventoryNotes.Count > 0) GUI.Label(Row(ref y, 60 * d.inventoryNotes.Count, 6), "Инвентарь: " + string.Join(", ", d.inventoryNotes), _txt);
            if (d.purchasedLots.Count > 0) GUI.Label(Row(ref y, 200, 6), "Шутки: " + string.Join(", ", d.purchasedLots.Select(id => WasteShop.Get(id)?.Title ?? id)), _small);
            if (d.purchasedLots.Contains("nothing_receipt") && Btn(Row(ref y, 110), "Показать чек", _btnSmall)) _modal = "receipt";
        }

        void Hud()
        {
            var run = game.run; if (run == null || run.run == null) return;
            var pill = new GUIStyle(_txt) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; pill.normal.textColor = Color.white;
            var r1 = new Rect(28, 36, 380, 96); Box(r1, new Color(0.07f, 0.33f, 0.58f, 0.82f)); GUI.Label(r1, "За забег: " + run.run.Collected, pill);
            var pr = new Rect(W - 28 - 120, 36, 120, 96);
            GestureInput.BlockedRects.Add(new Rect(_sa.x + pr.x * _s, (Screen.height - _sa.yMax) + pr.y * _s, pr.width * _s, pr.height * _s));
            if (game.screen == Screen2.Run && Btn(pr, "II", _btnSmall)) game.Pause(true);
            float y = 150;
            // текущий шаг задания (ПВЗ): номер заказа виден до вручения
            if (!string.IsNullOrEmpty(PvzScene.TaskText))
            {
                var tr = new Rect(28, y, W - 56, 92); Box(tr, new Color(1f, 1f, 1f, 0.93f));
                var ts = new GUIStyle(_txt) { fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; ts.normal.textColor = new Color(0.05f, 0.3f, 0.6f);
                GUI.Label(tr, PvzScene.TaskText, ts); y += 108;
            }
            // одна читаемая реплика: имя говорящего и текст, у верхнего края — не поверх героя и ворот
            var line = Speech.Current;
            if (line != null && Time.time < line.until)
            {
                float a = Mathf.Clamp01((line.until - Time.time) / 0.3f) * Mathf.Clamp01((Time.time - line.shownAt) / 0.12f);
                var ss = new GUIStyle(_txt) { fontSize = 38, alignment = TextAnchor.MiddleLeft, wordWrap = true }; ss.normal.textColor = new Color(0.08f, 0.12f, 0.22f, a);
                string text = string.IsNullOrEmpty(line.who) ? line.text : "<b>" + line.who + ":</b> " + line.text; ss.richText = true;
                float h = Mathf.Max(96, ss.CalcHeight(new GUIContent(text), W - 56 - 48) + 36);
                var sr = new Rect(28, y, W - 56, h); Box(sr, new Color(1f, 1f, 1f, 0.9f * a)); GUI.Label(new Rect(sr.x + 24, sr.y, sr.width - 48, sr.height), text, ss);
            }
            string hint = null; var hh = run.hero;
            if (run.cannon != null && run.cannon.phase >= CannonStage.Phase.Aim) { hint = run.cannon.hint; if (run.cannon.aiming) hint = run.cannon.cancelHint ? "Отпусти здесь — отмена" : "Угол " + (int)run.cannon.aimAngle + "° · сила " + (int)(run.cannon.aimPower * 100) + "%"; }
            else if (hh.state == HeroState.Hang) hint = "Тап — подтянуться · вверх — вылезти · вниз — отпустить";
            else if (hh.state == HeroState.Lie) hint = "Тап — встать";
            else if (hh.state == HeroState.Dance) hint = "Веди пальцем — позы · тап — хватит";
            else if (!hh.OnTrack && hh.state == HeroState.Move) hint = "Веди пальцем — идти · тап по предмету — действие";
            else if (hh.state == HeroState.Move && !hh.running && hh.autorun) hint = "Тап — бежать · вниз — развернуться";
            else if (run.playTime < 6f) hint = "Веди пальцем вбок — выбрать сторону · вверх — прыжок · вниз — тормоз";
            if (!string.IsNullOrEmpty(hint)) { var hr = new Rect(40, H - 170, W - 80, 104); Box(hr, new Color(0.05f, 0.15f, 0.3f, 0.55f)); GUI.Label(hr, hint, _hint); }
        }

        void PauseMenu()
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.5f));
            float y = 700;
            if (Btn(Row(ref y, 140), "Продолжить")) game.Pause(false);
            var d = game.saves.Data;
            if (Btn(Row(ref y, 120), "«Потише, я ем»: " + (d.quietMode ? "вкл" : "выкл"), _btnSmall)) { d.quietMode = !d.quietMode; game.saves.Save(); game.ApplySettings(); }
            if (Btn(Row(ref y, 120), "Автобег: " + (d.autorun ? "вкл" : "выкл"), _btnSmall)) { d.autorun = !d.autorun; game.saves.Save(); game.ApplySettings(); }
            GUI.Label(Row(ref y, 100, 6), "Выход в меню прерывает забег: собранное в этом раунде не зачисляется.", new GUIStyle(_small) { normal = { textColor = Color.white } });
            if (Btn(Row(ref y, 120), "Выйти в меню", _btnSmall)) { Time.timeScale = 1f; game.ShowMenu(); }
        }

        void Results()
        {
            var r = game.lastResult; if (r == null) return; var d = game.saves.Data;
            var p = new Rect(50, 260, W - 100, 1220); Box(p, new Color(1, 1, 1, 0.94f));
            var t = new GUIStyle(_big) { fontSize = 64 }; t.normal.textColor = Ink;
            GUI.Label(new Rect(50, 290, W - 100, 100), r.multiplier >= 5 ? "ВЕРШИНА!" : r.multiplier > 1 ? "Посадка!" : "Почти", t);
            GUI.Label(new Rect(110, 400, W - 220, 160), game.lastExplain, new GUIStyle(_txt) { fontSize = 42, alignment = TextAnchor.MiddleCenter });
            float y = 600;
            GUI.Label(new Rect(110, y, W - 220, 70), "За забег: " + r.collected, _txt); y += 80;
            GUI.Label(new Rect(110, y, W - 220, 70), "Множитель: ×" + r.multiplier, _txt); y += 80;
            GUI.Label(new Rect(110, y, W - 220, 90), "Итог: " + r.collected + " × " + r.multiplier + " = " + r.payout, new GUIStyle(_txt) { fontSize = 52, fontStyle = FontStyle.Bold }); y += 110;
            GUI.Label(new Rect(110, y, W - 220, 70), "В кошельке: " + r.walletBefore + " → " + r.walletAfter, _txt); y += 100;
            if (game.run != null && game.run.run != null)
            {
                var run = game.run.run;
                GUI.Label(new Rect(110, y, W - 220, 120), "Компания: " + (run.Trail.Count == 0 ? "никого (пушка вставила беруши)" : string.Join(", ", run.Trail.Select(id => CharacterCatalog.Get(id).Name))), _small); y += 130;
            }
            if (WasteShop.EffectOn(d, "pixel_estate"))
            {
                var dot = new Rect(W - 140, 300, 14, 14); Box(dot, Ink);
                if (GUI.Button(new Rect(W - 170, 270, 74, 74), "", GUIStyle.none)) _modal = "pixel";
            }
            float by = 1520;
            if (Btn(new Rect(60, by, W - 120, 150), "Ещё раунд")) game.StartRun();
            var half = (W - 144) / 2;
            if (Btn(new Rect(60, by + 175, half, 120), "Скины", _btnSmall)) { game.ShowMenu(); game.screen = Screen2.Skins; _skinSel = d.equippedSkin; }
            if (Btn(new Rect(84 + half, by + 175, half, 120), "Меню", _btnSmall)) game.ShowMenu();
        }
    }
}
