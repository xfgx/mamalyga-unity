using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Касса, которая ничего не продаёт: ни полей ввода, ни платежей, ни сети. Только ритуал покупки.</summary>
    public sealed class DonateBox
    {
        readonly App _a; readonly DonateItem _d; readonly Transform _root, _body; readonly Label _text, _spin; float _t, _left; int _step = -1; bool _done; readonly string[] _steps; Btn _ok; const float Each = 0.85f; public bool Open => _root; public Vector2 OkAt => new Vector2(0, -300);
        public DonateBox(App a, DonateItem d)
        {
            _a = a; _d = d; _root = Ui.Group(Ui.Root, Vector2.zero, "donate"); var n = Ui.Night; Ui.Rect(_root, Vector2.zero, new Vector2(Ui.W + 400, Ui.H + 700), 0, new Color(n.r, n.g, n.b, 0.62f), new Color(n.r, n.g, n.b, 0.80f), 300); _body = Ui.Group(_root, Vector2.zero); Ui.Pane(_body, Vector2.zero, new Vector2(900, 900), 60, 301, true); var col = Palette.Hex(d.Color); Ui.Shade(_body, new Vector2(0, 160), new Vector2(230, 230), 115, new Color(col.r, col.g, col.b, 0.55f), 304, 110);
            Ui.Text(_body, d.Name, new Vector2(0, 360), 70, Color.white, 305, 800); _spin = new Label(_body, d.Icon, new Vector3(0, 160, 0), 230, Color.white, Color.clear, 0, true, 305); _text = Ui.Text(_body, "", new Vector2(0, -80), 50, Color.white, 305, 780); Ui.Text(_body, Loc.T("платежей в игре нет. это просто кнопка", "there are no payments in this game. it's just a button"), new Vector2(0, -408), 32, Ui.Soft, 305, -800);
            _steps = d.Id == "fast" ? Loc.A("ускоряем ожидание…", "speeding up the wait...") : Loc.A("ищем кошелёк…|спрашиваем у банка…|банк спрашивает у мамы…|мама не против…", "looking for your wallet...|asking the bank...|the bank is asking your mom...|mom says it's fine..."); _left = d.Id == "fast" ? 10 : 0; Tween.Go(0.2f, k => { if (_root) { float s = 0.8f + 0.2f * Ease.Back(k); _body.localScale = new Vector3(s, s, 1); } }); Sfx.Play("notif", 0.5f);
        }
        public void Tick()
        {
            if (!_root) return; float dt = Clock.Udt; _t += dt; _spin.tr.localRotation = Quaternion.Euler(0, 0, _done ? 6 * Mathf.Sin(_t * 5) : 14 * Mathf.Sin(_t * 9)); if (_done) return; if (_left > 0) { _left -= dt; int s = Mathf.CeilToInt(_left); if (s != _step) { _step = s; _text.Set(_steps[0] + "\n" + s); Sfx.Play("tap", 0.4f); } if (_left <= 0) Finish(); return; }
            int i = (int)(_t / Each); if (i == _step) return; _step = i; if (i >= _steps.Length) { Finish(); return; } _text.Set(_steps[i]); Sfx.Play("tap", 0.5f, 0.9f + 0.1f * i);
        }
        void Finish()
        {
            _done = true; _text.Set(_d.Done); Sfx.Play("win", 0.7f); Haptics.Medium(); _a.Save.nothing++; _a.Give(Feat.Donate); if (_d.Id == "nothing" || _d.Id == "premium") _a.Give(Feat.Nothing); _a.Saves.Save(); if (_d.Id == "vip") _a.Vip(5); Fx.Confetti(_a.Round.Hero.HeadPos, 70, 8, 1.6f); _ok = new Btn(_body, OkAt, new Vector2(560, 140), _d.Id == "ads" ? Loc.T("СМОТРЕТЬ РЕКЛАМУ", "WATCH THE AD") : Loc.T("СПАСИБО?", "THANKS?"), Ui.Main, Close, 306, 58) { Pulse = true };
        }
        public void Close() { if (!_root) return; Ui.Destroy(_root); if (_done && _d.Id == "ads") _a.Round.Adhd.Ad(); }
    }
}
