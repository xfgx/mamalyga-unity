using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Чему учит полупрозрачный палец. Показывается, пока игрок не сделал это пару раз сам, и больше никогда.</summary>
    public enum Gesture { None, Hold, Tap, Left, Right, Up, Circle, Release, Stick }

    /// <summary>Экран забега. Почти пустой: мамалыга, полоска пути и субтитры. Задание и номер заказа — маленькой плашкой, подсказки — жестом без слов.</summary>
    public sealed class Hud
    {
        public readonly Transform root; readonly Label _coins, _cap, _chipL, _mText, _hand, _t1, _t2; readonly Transform _bar, _coinPill, _mission, _dot, _mBar, _chip, _gest, _title; readonly Shape _ring, _trail; readonly Captions _lines; readonly App _app; float _capT, _capDur, _coinPop, _gT, _gA, _titleT = 99, _chipIn; int _capPri, _shown = -1; Gesture _g; bool _chipOn;
        Mission _m; float _mIn, _shownP, _capY; const float BarW = 380; readonly Shape _joyBase, _joyKnob; float _joyA; readonly Btn _pause, _phone, _back; Label _big; float _bigT = 9; readonly Shape _heat; float _heatK; readonly Transform _place; readonly Label _p1, _p2; readonly Shape _pl; float _placeT = 9;

        public Hud(Captions lines, LevelPlan plan, App app)
        {
            _lines = lines; _app = app; root = Ui.Group(Ui.Root, Vector2.zero, "hud"); float y = Ui.Top - 60; var glass = Ui.Glass;
            _coinPill = Ui.Group(root, new Vector2(-400, y)); Ui.Pane(_coinPill, Vector2.zero, new Vector2(236, 88), 44, 18); _heat = Ui.Rect(_coinPill, new Vector2(0, -38), new Vector2(180, 7), 3, Ui.Main, 21); new Label(_coinPill, Loc.Mama, new Vector3(-70, 0, 0), 74, Color.white, Color.clear, 0, true, 22); _coins = Ui.Text(_coinPill, "0", new Vector2(32, 1), 52, Color.white, 22, -140);
            var p = Ui.Group(root, new Vector2(0, y)); Ui.Rect(p, Vector2.zero, new Vector2(BarW + 14, 30), 15, glass, 20); _bar = Ui.Rect(p, Vector2.zero, new Vector2(BarW, 18), 9, Ui.Main, 21).tr; _dot = new Label(p, plan.Finale == Finale.Kick ? "👢" : "🏆", new Vector3(BarW * 0.5f + 6, 2, 0), 60, Color.white, Color.clear, 0, true, 23).tr;
            _pause = new Btn(root, new Vector2(472, y), new Vector2(92, 92), "⏸", Ui.Glass, app.Pause, 18, 48, null, 46); _phone = new Btn(root, new Vector2(472, y - 112), new Vector2(92, 92), "📱", Ui.Glass, app.Phone.Toggle, 18, 58, null, 46); _back = new Btn(root, new Vector2(382, y - 224), new Vector2(272, 84), Loc.T("НА ДОРОГУ", "TO THE ROAD"), Ui.Main, () => _app.Round.ToRoad(), 18, 40, null, 42); _back.Active = false;
            _capY = Ui.Bottom + 300; _cap = Ui.Stroke(root, "", new Vector2(0, _capY), 72, Color.white, Label.Ink, 60, 960, 0, 0.40f); _cap.Active = false;

            _gest = Ui.Group(root, new Vector2(0, Ui.Bottom + 560), "gest"); var tr = new MeshB(); tr.Round(0, 0, 300, 16, 8, Color.white, Color.white); _trail = new Shape(_gest, new Vector2(0, 30), tr, 57); var rg = new MeshB(); rg.RingXY(70, 80, Color.white); _ring = new Shape(_gest, new Vector2(0, 30), rg, 57); _hand = new Label(_gest, "👆", Vector3.zero, 140, Color.white, Palette.Hex(0x1548A8), 0.20f, true, 59); _gest.gameObject.SetActive(false);
            var jb = new MeshB(); jb.RingXY(130, 142, Color.white); _joyBase = new Shape(root, Vector2.zero, jb, 40); var jk = new MeshB(); jk.Round(0, 0, 116, 116, 58, Color.white, Color.white); _joyKnob = new Shape(root, Vector2.zero, jk, 41); _joyBase.Active = _joyKnob.Active = false;

            _mission = Ui.Group(root, new Vector2(0, Ui.Top + 200)); Ui.Rect(_mission, Vector2.zero, new Vector2(620, 84), 42, new Color(0.88f, 0.16f, 0.42f, 0.86f), 30); _mText = Ui.Stroke(_mission, "", new Vector2(0, 9), 48, Color.white, Palette.Hex(0x8E1242), 33, 560); Ui.Rect(_mission, new Vector2(0, -29), new Vector2(520, 8), 4, new Color(0.4f, 0, 0.2f, 0.5f), 32); _mBar = Ui.Rect(_mission, new Vector2(0, -29), new Vector2(520, 8), 4, Palette.Hex(0xFFE14A), 33).tr; _mission.gameObject.SetActive(false);
            _chip = Ui.Group(root, new Vector2(0, Ui.Top + 200)); Ui.Rect(_chip, Vector2.zero, new Vector2(400, 100), 50, new Color(1, 1, 1, 0.94f), 30); _chipL = Ui.Text(_chip, "", new Vector2(0, 2), 68, Ui.Ink, 32, 360); _chip.gameObject.SetActive(false);
            _title = Ui.Group(root, new Vector2(0, Ui.Top - 330)); _t1 = Ui.Stroke(_title, "", new Vector2(0, 44), 88, Color.white, Palette.Hex(0x1548A8), 56, 980); _t2 = Ui.Stroke(_title, "", new Vector2(0, -44), 50, Ui.Gold, Ui.Ink, 56, 900); _title.gameObject.SetActive(false);
            _place = Ui.Group(root, Vector2.zero, "place"); _pl = Ui.Rect(_place, new Vector2(-470, 0), new Vector2(10, 150), 5, Ui.Main, 58); _p1 = Ui.Air(_place, "", new Vector2(-436, 24), 116, Color.white, 58, -880, -1); _p2 = Ui.Air(_place, "", new Vector2(-434, -54), 46, Ui.Gold, 58, -880, -1); _place.gameObject.SetActive(false);
        }
        /// <summary>Титр места, как в кино: выезжает слева, держится две секунды и тает.</summary>
        public void Place(string name, string about) { _p1.Set(name); _p2.Set(about); _placeT = 0; _cap.Active = false; _capPri = 0; _place.gameObject.SetActive(true); PlaceTick(0); }
        /// <summary>Игра началась — титр уходит, чтобы не закрывать её.</summary>
        public void PlaceOff() => _placeT = Mathf.Max(_placeT, 2.35f);
        void PlaceTick(float dt)
        {
            if (!_place.gameObject.activeSelf) return; _placeT += dt; float i = Ease.Out(Mathf.Clamp01(_placeT * 2.6f)), i2 = Ease.Out(Mathf.Clamp01(_placeT * 2.6f - 0.35f)), o = Mathf.Clamp01((2.7f - _placeT) * 2.5f); _place.localPosition = new Vector3(0, Ui.Bottom + 480, 0); _pl.tr.localScale = new Vector3(1, Mathf.Max(0.01f, i), 1); _p1.tr.localPosition = new Vector3(-436 - 70 * (1 - i), 24, 0); _p2.tr.localPosition = new Vector3(-434 - 70 * (1 - i2), -54, 0); _pl.Alpha = o; _p1.Alpha = i * o; _p2.Alpha = i2 * o; if (o <= 0) _place.gameObject.SetActive(false);
        }

        // --- субтитры
        public void Say(string key, int pri = 1, float dur = 0)
        {
            if (_capT < _capDur - 0.25f && pri < _capPri) return; string s = _lines.Pick(key); _cap.Active = true; _cap.Set(s); _capT = 0; _capDur = dur > 0 ? dur : 1.05f + s.Length * 0.042f; _capPri = pri; Sfx.Voice(2 + s.Length / 4);
        }
        public string Line(string key) => _lines.Pick(key); public string Caption => _cap.Active ? _cap.Text : ""; public bool Titled => _title.gameObject.activeSelf || _mission.gameObject.activeSelf || _chip.gameObject.activeSelf || _place.gameObject.activeSelf;

        /// <summary>Показать жест; learn — номер навыка: выученное больше не подсказываем.</summary>
        public void Gest(Gesture g, int learn = -1)
        {
            if (g != Gesture.None && learn >= 0 && _app.Save.Learned(learn) >= 2) g = Gesture.None; if (g == _g) return; _g = g; if (g == Gesture.None) return; _gT = 0; _gA = 0; _gest.gameObject.SetActive(true); _hand.Set(g == Gesture.Release ? "✋" : "👆"); _trail.Active = g == Gesture.Hold; _ring.Active = g != Gesture.Hold && g != Gesture.Up && g != Gesture.Left && g != Gesture.Right; _gest.localPosition = new Vector3(0, g == Gesture.Circle ? 60 : Ui.Bottom + 560, 0);
        }
        public Gesture Shown => _g;
        void GestTick(float dt)
        {
            if (!_gest.gameObject.activeSelf) return; if (_app.Phone.K > 0) _gA = 0; _gT += dt; _gA = Mathf.MoveTowards(_gA, _g == Gesture.None ? 0 : _gT > 0.45f ? 1 : 0, dt * 4); if (_g == Gesture.None && _gA <= 0) { _gest.gameObject.SetActive(false); return; } float t = _gT, a = 0.62f * _gA, k = 1; var p = Vector3.zero; float rs = 1, ra = 0;
            switch (_g)
            {
                case Gesture.Hold: p.x = Mathf.Sin(t * 2.6f) * 135; k = 0.94f; break; case Gesture.Tap: { float f = Mathf.Repeat(t * 2.2f, 1); p.y = -26 * Mathf.Sin(Mathf.Min(1, f * 2) * Mathf.PI); rs = 0.5f + f; ra = 1 - f; break; }
                case Gesture.Left: case Gesture.Right: { float f = Mathf.Repeat(t * 0.9f, 1); p.x = (_g == Gesture.Left ? -1 : 1) * Mathf.Lerp(-60, 330, Ease.Out(f)); a *= Mathf.Min(1, (1 - f) * 3); break; } case Gesture.Up: { float f = Mathf.Repeat(t * 1.1f, 1); p.y = Mathf.Lerp(-60, 230, Ease.Out(f)); a *= Mathf.Min(1, (1 - f) * 3); break; }
                case Gesture.Circle: p = new Vector3(Mathf.Cos(t * 5) * 190, Mathf.Sin(t * 5) * 120, 0); rs = 2.1f; ra = 0.4f; break; case Gesture.Release: p.y = 30 * Mathf.Abs(Mathf.Sin(t * 3)); rs = 1 + Mathf.Repeat(t, 1); ra = 1 - Mathf.Repeat(t, 1); break; case Gesture.Stick: p = new Vector3(Mathf.Cos(t * 3) * 70, Mathf.Sin(t * 3) * 70, 0); rs = 1.7f; ra = 0.7f; break;
            }
            _hand.tr.localPosition = p + new Vector3(0, -40, 0); _hand.tr.localScale = new Vector3(k, k, 1); _hand.Alpha = a; if (_ring.Active) { _ring.tr.localScale = new Vector3(rs, rs, 1); _ring.Alpha = ra * a; } if (_trail.Active) _trail.Alpha = 0.6f * a;
        }
        /// <summary>Джойстик прогулки: проявляется под пальцем, в остальное время его нет.</summary>
        public void Joy(bool on, Vector2 from, Vector2 to) { _joyOn = on; if (!on) return; _joyBase.tr.localPosition = Ui.FromPx(from); _joyKnob.tr.localPosition = Ui.FromPx(to); } bool _joyOn;
        void JoyTick(float dt) { _joyA = Mathf.MoveTowards(_joyA, _joyOn ? 1 : 0, dt * 6); bool v = _joyA > 0.01f; _joyBase.Active = _joyKnob.Active = v; if (v) { _joyBase.Alpha = 0.35f * _joyA; _joyKnob.Alpha = 0.55f * _joyA; } }
        public void Chip(string s) { _chipOn = s != null; if (s != null) { _chipL.Set(s); _chip.gameObject.SetActive(true); } }
        /// <summary>Название места и закон дня — на две секунды в начале.</summary>
        public void Title(string a, string b) { _t1.Set(a); _t2.Set(b); _titleT = 0; _title.gameObject.SetActive(true); }

        /// <summary>Крупное слово посреди экрана: «ГОЛ!», «3», «ПОЕХАЛИ!». Влетает, держится мгновение и тает.</summary>
        public void Big(string s, Color c) { if (_big == null) _big = Ui.Stroke(root, "", new Vector2(0, 330), 170, Color.white, Ui.Ink, 57, 980, 0, 0.32f); _big.Active = true; _big.Size = s.Length < 4 ? 300 : s.Length > 12 ? 118 : 170; _big.Fill = c; _big.Set(""); _big.Set(s); _bigT = 0; BigTick(0); }
        void BigTick(float dt) { if (_big == null || !_big.Active) return; _bigT += dt; float s = _bigT < 0.16f ? Mathf.Lerp(_big.Size > 200 ? 1.9f : 1.12f, 1, Ease.Out(_bigT / 0.16f)) : 1 + 0.04f * (_bigT - 0.16f); _big.tr.localScale = new Vector3(s, s, 1); _big.Alpha = Mathf.Clamp01(_bigT * 12) * Mathf.Clamp01((0.95f - _bigT) * 4); if (_bigT > 1) _big.Active = false; }
        /// <summary>Раж: тонкая полоска под мамалыгой копится, а потом тает.</summary>
        public void Fever(float k, bool on) { _heatK = on ? k : Mathf.Lerp(_heatK, k, 0.2f); bool v = _heatK > 0.03f; _heat.Active = v; if (!v) return; _heat.tr.localScale = new Vector3(_heatK, on ? 1.6f : 1, 1); _heat.tr.localPosition = new Vector3(-90 * (1 - _heatK), -38, 0); _heat.Tint = on ? Color.Lerp(Color.white, Ui.Main, 0.5f + 0.5f * Mathf.Sin(Clock.UNow * 14)) : Color.white; }

        public Mission Mission => _m;
        public void StartMission(Mission m) { _m = m; _mText.Set(m.Text); _mission.gameObject.SetActive(true); Sfx.Play("notif", 0.5f); Haptics.Light(); }
        public void EndMission(bool ok) { _m = null; if (ok) Sfx.Play("good", 0.7f); else Sfx.Play("bad", 0.25f); }

        public void Tick(int coins, float progress)
        {
            float dt = Clock.Udt; if (coins != _shown) { if (_shown >= 0) _coinPop = 1; _shown = coins; _coins.Set(coins.ToString()); } _coinPop = Mathf.MoveTowards(_coinPop, 0, dt * 5); float cp = 1 + 0.18f * _coinPop; _coinPill.localScale = new Vector3(cp, cp, 1);
            _shownP = Mathf.Lerp(_shownP, Mathf.Clamp01(progress), Ease.K(8, dt)); float w = Mathf.Max(0.05f, _shownP); _bar.localScale = new Vector3(w, 1, 1); _bar.localPosition = new Vector3(-BarW * 0.5f * (1 - w), 0, 0); float db = 1 + 0.12f * Sfx.Beat; _dot.localScale = new Vector3(db, db, 1);
            if (_cap.Active) { _capT += dt; float ph = _app.Phone.Rise; _cap.tr.localPosition = new Vector3(0, ph > 0 ? Mathf.Max(_capY, Ui.Bottom + ph + 105) : _capY, 0); /* над телефоном, а не под ним */ float s = Ease.Back(Mathf.Min(1, _capT * 9)); _cap.tr.localScale = new Vector3(s, s, 1); _cap.tr.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_capT * 21) * 2.2f * Mathf.Max(0, 1 - _capT * 3)); if (_capT > _capDur) _cap.Active = false; }
            var st = _app.Round != null ? _app.Round.State : Mode.Run; _phone.Active = st == Mode.Run || st == Mode.Roam; _back.Active = st == Mode.Roam && !_app.Phone.Open; GestTick(dt); JoyTick(dt); PlaceTick(dt); BigTick(dt); if (_title.gameObject.activeSelf) { _titleT += dt; float s = _titleT < 0.3f ? Ease.Back(_titleT / 0.3f) : 1, al = Mathf.Clamp01((2.3f - _titleT) * 3); _title.localScale = new Vector3(s, s, 1); _t1.Alpha = _t2.Alpha = al; if (_titleT > 2.4f) _title.gameObject.SetActive(false); }
            _mIn = Mathf.MoveTowards(_mIn, _m != null ? 1 : 0, dt * 5); if (_mIn <= 0 && _mission.gameObject.activeSelf) _mission.gameObject.SetActive(false); float sh = _m != null && _m.Left < 1.5f ? Mathf.Sin(Clock.UNow * 50) * 4 : 0; _mission.localPosition = new Vector3(sh, Mathf.Lerp(Ui.Top + 200, Ui.Top - 172, Ease.Out(_mIn)), 0); if (_m != null) { float q = Mathf.Max(0.02f, _m.Progress01); _mBar.localScale = new Vector3(q, 1, 1); _mBar.localPosition = new Vector3(-260 * (1 - q), -29, 0); }
            _chipIn = Mathf.MoveTowards(_chipIn, _chipOn ? 1 : 0, dt * 6); if (_chip.gameObject.activeSelf) { _chip.localPosition = new Vector3(0, Mathf.Lerp(Ui.Top + 200, Ui.Top - 190, Ease.Out(_chipIn)), 0); if (_chipIn <= 0) _chip.gameObject.SetActive(false); }
        }
        public void CaptionsOnly(float y) { foreach (Transform c in root) if (c != _cap.tr) c.gameObject.SetActive(false); _capY = y; _cap.tr.localPosition = new Vector3(0, y, 0); Show(true); }
        public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
        public void Destroy() => Ui.Destroy(root);
    }
}
