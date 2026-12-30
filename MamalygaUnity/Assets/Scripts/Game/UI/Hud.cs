using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Экран забега: кошелёк, полоса уровня, субтитры комментатора, подсказка, микрозадание.</summary>
    public sealed class Hud
    {
        public readonly Transform root; readonly Label _coins, _lvl, _cap, _hint, _mText, _hand; readonly Transform _bar, _coinPill, _mission, _dot, _mBar; readonly Captions _lines; float _capT, _capDur, _coinPop, _hintT; int _capPri, _shown = -1; public float Progress; readonly Btn _pause;
        Mission _m; float _mIn; public Action<Mission> OnMission; float _shownP; const float BarW = 400;

        public Hud(Captions lines, int level, Action pause)
        {
            _lines = lines; root = Ui.Group(Ui.Root, Vector2.zero, "hud"); float y = Ui.Top - 60;
            _coinPill = Ui.Group(root, new Vector2(-390, y)); Ui.Rect(_coinPill, Vector2.zero, new Vector2(256, 96), 48, new Color(0.05f, 0.25f, 0.6f, 0.55f), 20); new Label(_coinPill, "🌽", new Vector3(-78, 2, 0), 74, Ui.Gold, Palette.Hex(0x7A4A00), 0.2f, true, 22); _coins = Ui.Stroke(_coinPill, "0", new Vector2(28, 2), 62, Color.white, Ui.Ink, 22, 170);
            var p = Ui.Group(root, new Vector2(0, y)); Ui.Rect(p, Vector2.zero, new Vector2(BarW + 16, 40), 20, new Color(0.05f, 0.25f, 0.6f, 0.55f), 20); var fill = Ui.Rect(p, new Vector2(0, 0), new Vector2(BarW, 24), 12, Color.white, 21); _bar = fill.tr; _dot = new Label(p, "🏆", new Vector3(BarW * 0.5f + 6, 2, 0), 58, Ui.Gold, Palette.Hex(0x7A4A00), 0.2f, true, 23).tr; _lvl = Ui.Stroke(p, "УРОВЕНЬ " + level, new Vector2(0, -50), 40, Color.white, Ui.Ink, 22);
            _pause = new Btn(root, new Vector2(462, y), new Vector2(104, 96), "⏸", new Color(0.24f, 0.55f, 0.95f), pause, 20, 60, null, 34);
            _cap = Ui.Stroke(root, "", new Vector2(0, Ui.Bottom + 300), 74, Color.white, Label.Ink, 60, 980, 0, 0.40f); _cap.Active = false;
            _hint = Ui.Stroke(root, "", new Vector2(0, Ui.Bottom + 560), 96, Color.white, Palette.Hex(0x1548A8), 58, 920, 0, 0.36f); _hint.Active = false; _hand = new Label(root, "👆", new Vector3(0, Ui.Bottom + 440, 0), 130, Color.white, Palette.Hex(0x1548A8), 0.26f, true, 59); _hand.Active = false;
            _mission = Ui.Group(root, new Vector2(0, Ui.Top + 300)); Ui.Rect(_mission, new Vector2(0, -8), new Vector2(900, 150), 50, Palette.Hex(0xB31F55), 30); Ui.Rect(_mission, Vector2.zero, new Vector2(900, 150), 50, Palette.Hex(0xFF6FA4), Palette.Hex(0xF03D7E), 31); Ui.Stroke(_mission, "СРОЧНО!", new Vector2(-300, 26), 50, Palette.Hex(0xFFE14A), Palette.Hex(0x8E1242), 33, 240); _mText = Ui.Stroke(_mission, "", new Vector2(110, 24), 56, Color.white, Palette.Hex(0x8E1242), 33, 580); Ui.Rect(_mission, new Vector2(0, -44), new Vector2(820, 22), 11, new Color(0.4f, 0, 0.2f, 0.5f), 32); _mBar = Ui.Rect(_mission, new Vector2(0, -44), new Vector2(820, 22), 11, Palette.Hex(0xFFE14A), 33).tr; _mission.gameObject.SetActive(false);
        }

        // --- субтитры
        public void Say(string key, int pri = 1, float dur = 0)
        {
            if (_capT < _capDur - 0.25f && pri < _capPri) return; string s = _lines.Pick(key); _cap.Active = true; _cap.Set(s); _capT = 0; _capDur = dur > 0 ? dur : 1.05f + s.Length * 0.042f; _capPri = pri; Sfx.Voice(2 + s.Length / 4);
        }
        public string Caption => _cap.Active ? _cap.Text : "";
        public void Hush() { _capDur = 0; _cap.Active = false; }

        public void Hint(string t, bool hand = false, float y = 0) { if (t == null) { _hint.Active = _hand.Active = false; return; } if (!_hint.Active) _hintT = 0; _hint.Active = true; _hint.Set(t); _hand.Active = hand; float by = y != 0 ? y : Ui.Bottom + 560; _hint.tr.localPosition = new Vector3(0, by, 0); _handY = by - 135; }
        float _handY;

        public Mission Mission => _m;
        public void StartMission(Mission m) { _m = m; _mText.Set(m.Text); _mission.gameObject.SetActive(true); Sfx.Play("notif", 0.8f); Haptics.Medium(); }
        public void EndMission(bool ok) { _m = null; if (ok) Sfx.Play("good", 0.7f); else Sfx.Play("bad", 0.35f); }

        public void Tick(int coins, float progress)
        {
            float dt = Clock.Udt; if (coins != _shown) { if (_shown >= 0) _coinPop = 1; _shown = coins; _coins.Set(coins.ToString()); } _coinPop = Mathf.MoveTowards(_coinPop, 0, dt * 5); float cp = 1 + 0.18f * _coinPop; _coinPill.localScale = new Vector3(cp, cp, 1);
            _shownP = Mathf.Lerp(_shownP, Mathf.Clamp01(progress), Ease.K(8, dt)); float w = Mathf.Max(0.06f, _shownP); _bar.localScale = new Vector3(w, 1, 1); _bar.localPosition = new Vector3(-BarW * 0.5f * (1 - w), 0, 0); float db = 1 + 0.12f * Sfx.Beat; _dot.localScale = new Vector3(db, db, 1);
            if (_cap.Active) { _capT += dt; float s = Ease.Back(Mathf.Min(1, _capT * 9)); _cap.tr.localScale = new Vector3(s, s, 1); _cap.tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_capT * 21) * 2.2f * Mathf.Max(0, 1 - _capT * 3)); if (_capT > _capDur) _cap.Active = false; }
            if (_hint.Active) { _hintT += dt; float s = Ease.Back(Mathf.Min(1, _hintT * 5)) * (1 + 0.07f * Sfx.Beat); _hint.tr.localScale = new Vector3(s, s, 1); _hand.tr.localPosition = new Vector3(0, _handY - 26 * Mathf.Abs(Mathf.Sin(_hintT * 9)), 0); }
            _mIn = Mathf.MoveTowards(_mIn, _m != null ? 1 : 0, dt * 5); if (_mIn <= 0 && _mission.gameObject.activeSelf) _mission.gameObject.SetActive(false); _mission.localPosition = new Vector3(0, Mathf.Lerp(Ui.Top + 300, Ui.Top - 240, Ease.Out(_mIn)), 0); if (_m != null) { float q = Mathf.Max(0.03f, _m.Progress01); _mBar.localScale = new Vector3(q, 1, 1); _mBar.localPosition = new Vector3(-410 * (1 - q), -44, 0); float sh = _m.Left < 1.5f ? Mathf.Sin(Clock.UNow * 50) * 4 : 0; _mission.localPosition += new Vector3(sh, 0, 0); }
        }
        public void CaptionsOnly(float y) { foreach (Transform c in root) if (c != _cap.tr) c.gameObject.SetActive(false); _cap.tr.localPosition = new Vector3(0, y, 0); Show(true); }
        public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
        public void Destroy() => Ui.Destroy(root);
    }
}
