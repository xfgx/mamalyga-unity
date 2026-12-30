using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>СДВГ-слой: уведомления, фальшивая реклама и победа, «шарик», голубь с батоном, клиент в погоне, воздушные шары с мыслями.
    /// Ничего из этого не отнимает управление надолго и не наказывает. В спокойном режиме почти всё выключено.</summary>
    public sealed class Adhd
    {
        readonly Round _g; readonly Rng _r; readonly Transform _ui, _world; float _nextEvent = 5, _nextMission = 9, _nextIdle = 8; int _last = -1, _lastM = -1; bool Calm => _g.App.Save.calm;
        static readonly string[] Notes = { "Мама: ты поел?", "Мама: надень шапку", "Банк: мы заметили, что вы живёте", "Доставка: курьер — это вы", "Шарик: я лопнул", "Будильник: уже поздно", "Ты забыл, зачем зашёл", "Сосед: хватит бегать", "Погода: синяя", "Напоминание: напомнить", "Домовой чат: КТО?", "Зарядка: 1%" };
        static readonly string[] Thoughts = { "НЕ ОТВЛЕКАЙСЯ", "ТЫ ПОЕЛ?", "УТЮГ?", "ПОЗВОНИ МАМЕ", "ДЫШИ", "А ЕСЛИ НАЛЕВО?", "ЗАЧЕМ МЫ ТУТ", "СЪЕЛ БЫ МАМАЛЫГИ" };

        public Adhd(Round g, Transform world, Rng r) { _g = g; _r = r; _world = world; _ui = Ui.Group(Ui.Root, Vector2.zero, "adhd"); if (g.Plan.Number == 1) { _nextEvent = 9; _nextMission = 1000; } }
        public void Destroy() { Ui.Destroy(_ui); }

        public void Tick()
        {
            TickBall(); TickActors(); if (_g.State != Mode.Run) return; float dt = Clock.Dt;
            if ((_nextIdle -= dt) < 0) { _nextIdle = _r.Range(6, 11); _g.Hud.Say("idle", 0); }
            if ((_nextEvent -= dt) < 0) { _nextEvent = Calm ? _r.Range(16, 24) : _r.Range(5.5f, 9); int e; do e = _r.Int(0, 4); while (e == _last); _last = e; if (e == 0) Pigeon(); else if (e == 1) Chaser(); else if (e == 2) Balloon(); else if (!Calm) Note(); }
            if (!Calm && _g.Hud.Mission == null && (_nextMission -= dt) < 0 && _g.Clear(16)) { _nextMission = _r.Range(9, 14); int k; do k = _r.Int(0, 5); while (k == _lastM); _lastM = k; _g.Hud.StartMission(Mission.Make((MissionKind)k)); }
        }

        // --- уведомление: тап даёт +3, само уезжает
        public void Note()
        {
            var g = Ui.Group(_ui, new Vector2(0, Ui.Top + 200), "note"); var b = new Btn(g, Vector2.zero, new Vector2(940, 150), "", Palette.Hex(0xEAF3FF), null, 40, 40, null, 48); new Label(g, "🔔", new Vector3(-395, 4, 0), 78, Palette.Hex(0xFF9F1C), Color.white, 0.02f, true, 46); Ui.Text(g, _r.Pick(Notes), new Vector2(36, 4), 52, Ui.Ink, 46, 740); bool taken = false;
            b.OnClick = () => { if (taken) return; taken = true; _g.AddCoins(3); Sfx.Play("coin", 0.8f); Tween.Go(0.25f, k => { if (g) g.localScale = new Vector3(1 + k * 0.1f, 1 - k, 1); }, () => Ui.Destroy(g)); }; Sfx.Play("notif", 0.6f); Haptics.Light();
            float y = Ui.Top - 250; Tween.Go(0.35f, k => { if (g) g.localPosition = new Vector3(0, Mathf.Lerp(Ui.Top + 200, y, Ease.Back(k)), 0); }); Tween.Go(0.25f, k => { if (g && !taken) g.localPosition = new Vector3(0, Mathf.Lerp(y, Ui.Top + 200, k), 0); }, () => { if (g && !taken) Ui.Destroy(g); }, 2.6f);
        }

        // --- «Автоматическая победа»
        public void FakeWin()
        {
            Clock.Slow(0.12f, 1.5f); Sfx.Play("win", 0.8f); var p = _g.Hero.HeadPos; Fx.Confetti(p + Vector3.up, 60, 8, 2); var g = Ui.Group(_ui, new Vector2(0, 330), "fakewin"); Ui.Stroke(g, "ПОБЕДА!", Vector2.zero, 210, Ui.Gold, Palette.Hex(0x9A4A00), 70, 1000, 0, 0.36f); Ui.Stroke(g, "×1000", new Vector2(0, -170), 130, Color.white, Palette.Hex(0x9A4A00), 70);
            Tween.Go(0.35f, k => { if (g) { float s = Ease.Back(k); g.localScale = new Vector3(s, s, 1); } }); Tween.Go(0.7f, k => { if (g) { g.localRotation = Quaternion.Euler(0, 0, -38 * k * k); g.localPosition = new Vector3(120 * k, 330 - 1900 * k * k, 0); } }, () => { if (g) Ui.Destroy(g); }, 1.35f); Tween.Go(0.01f, k => { }, () => { Sfx.Play("crack", 0.8f); _g.Hud.Say("fakewin", 3); }, 1.35f);
        }

        // --- фальшивая реклама: крестик убегает дважды
        Transform _ad; Btn _x; float _adT; int _dodge; public bool AdOpen => _ad != null; public Vector2 AdClose => _x != null ? _x.Center : Vector2.zero;
        public void Ad()
        {
            if (_ad != null) return; Clock.Paused = true; Sfx.Play("horn", 0.6f); _adT = 6; _dodge = 0; _ad = Ui.Group(_ui, Vector2.zero, "ad"); Ui.Rect(_ad, Vector2.zero, new Vector2(Ui.W + 120, Ui.H + 100), 0, new Color(0, 0.05f, 0.2f, 0.72f), 200); Ui.Rect(_ad, Vector2.zero, new Vector2(960, 1360), 60, Palette.Hex(0x9B5CFF), Palette.Hex(0x4B1FC4), 201);
            Ui.Stroke(_ad, _r.Pick(new[] { "ТОЛЬКО 1% ЛЮДЕЙ ПРОЙДЁТ!", "ВРАЧИ В ШОКЕ ОТ ЭТОЙ ИГРЫ", "МОЙ IQ БЫЛ 12. СТАЛ 11" }), new Vector2(0, 470), 100, Ui.Gold, Palette.Hex(0x2A0C7A), 203, 860); new Label(_ad, _r.Pick(new[] { "🗿", "🤡", "🧠" }), new Vector3(0, 90, 0), 420, Color.white, Palette.Hex(0x2A0C7A), 0.12f, true, 203); Ui.Stroke(_ad, "МАМАЛЫГА 2: ЕЩЁ МАМАЛЫЖНЕЕ", new Vector2(0, -230), 66, Color.white, Palette.Hex(0x2A0C7A), 203, 860);
            Btn inst = null; inst = new Btn(_ad, new Vector2(0, -450), new Vector2(720, 170), "УСТАНОВИТЬ", Ui.Green, () => { inst.Title.Set("УСТАНОВЛЕНО. ШУТКА"); Sfx.Play("good"); _adT = Mathf.Min(_adT, 1f); }, 210, 84); _x = new Btn(_ad, new Vector2(410, 610), new Vector2(84, 84), "×", Palette.Hex(0x6C7A99), CloseX, 220, 70, null, 42) { Pad = 26 };
            Tween.Go(0.3f, k => { if (_ad) { float s = Ease.Back(k); _ad.localScale = new Vector3(s, s, 1); } });
        }
        void CloseX() { if (_dodge++ < 2 && _adT > 1.2f) { var to = _dodge == 1 ? new Vector2(-410, 610) : new Vector2(-410, -600); var from = (Vector2)_x.tr.localPosition; var t = _x.tr; Sfx.Play("boing", 0.7f); Tween.Go(0.22f, k => { if (t) t.localPosition = Vector2.Lerp(from, to, Ease.Out(k)); }); return; } _g.AddCoins(5); Sfx.Play("coin"); EndAd(); }
        void EndAd() { if (_ad == null) return; Ui.Destroy(_ad); _ad = null; _x = null; Clock.Paused = false; _g.Hud.Say("miss", 2); }

        // --- «шарик»: успокаивающее окошко, которое успокаивает плохо
        Transform _ball; float _ballT; readonly List<Transform> _bs = new List<Transform>(); readonly List<Vector2> _bv = new List<Vector2>(); const float RR = 150;
        public void Ball()
        {
            if (_ball != null || Calm) return; _ballT = 15; _ball = Ui.Group(_ui, new Vector2(350, 250), "ball"); Ui.Rect(_ball, new Vector2(0, -8), new Vector2(360, 420), 40, new Color(0.03f, 0.08f, 0.25f, 0.88f), 50); var m = new MeshB(); m.RingXY(RR - 10, RR, Color.white); new Shape(_ball, new Vector2(0, -24), m, 51); Ui.Stroke(_ball, "о, шарик", new Vector2(0, 164), 46, Color.white, Ui.Ink, 52); AddBall(new Vector2(0, 40), new Vector2(140, 0)); Tween.Go(0.3f, k => { if (_ball) { float s = Ease.Back(k); _ball.localScale = new Vector3(s, s, 1); } });
        }
        void AddBall(Vector2 p, Vector2 v) { var c = new[] { Ui.Gold, Ui.Red, Ui.Cyan, Ui.Green, Palette.Hex(0xB07CFF) }[_bs.Count % 5]; var s = Ui.Rect(_ball, p, new Vector2(44, 44), 22, Color.Lerp(c, Color.white, 0.4f), c, 53); _bs.Add(s.tr); _bv.Add(v); }
        void TickBall()
        {
            if (_adT > 0 && _ad != null) { _adT -= Clock.Udt; if (_adT <= 0) EndAd(); } if (_ball == null) return; float dt = Clock.Udt; if ((_ballT -= dt) < 0) { var b = _ball; _ball = null; _bs.Clear(); _bv.Clear(); Tween.Go(0.25f, k => { if (b) b.localScale = new Vector3(1 - k, 1 - k, 1); }, () => { if (b) Ui.Destroy(b); }); return; }
            for (int i = 0; i < _bs.Count; i++) { var v = _bv[i]; v.y -= 900 * dt; var p = (Vector2)_bs[i].localPosition - new Vector2(0, -24) + v * dt; if (p.magnitude > RR - 32) { var n = p.normalized; p = n * (RR - 32); float vn = Vector2.Dot(v, n); if (vn > 0) { v -= n * (vn * 2.02f); if (v.magnitude > 760) v = v.normalized * 760; Sfx.Play("pop", 0.16f, 0.8f + 0.07f * i); if (_bs.Count < 9 && _r.Chance(0.35f)) AddBall(p + new Vector2(0, -24), new Vector2(-v.x, v.y)); } } _bv[i] = v; _bs[i].localPosition = p + new Vector2(0, -24); }
        }

        // --- события в мире
        sealed class Actor { public Transform tr; public Body body; public Vector3 v; public float t, life; public int kind; public Label l; }
        readonly List<Actor> _actors = new List<Actor>();
        public void Pigeon()
        {
            int s = _r.Sign; var t = new GameObject("pigeon-fly").transform; t.SetParent(_world, false); t.position = new Vector3(-s * 9, 2.6f, _g.Z + 19); var b = Kit.Obj("p", t, Hats.PigeonMesh(), Kit.Clay); b.transform.localScale = Vector3.one * 3.4f; var m = new MeshB(); m.At(new Vector3(0, -0.1f, 0.35f), Quaternion.Euler(0, 0, 90)); m.Ball(Vector3.zero, new Vector3(0.14f, 0.85f, 0.14f), Palette.Hex(0xE9A24B), 12); m.Reset(); for (int i = -2; i <= 2; i++) m.Box(new Vector3(i * 0.26f, 0.03f, 0.35f), new Vector3(0.05f, 0.03f, 0.2f), 0.01f, Palette.Hex(0xFFE0A6)); Kit.Obj("baton", t, m.ToMesh("baton"), Kit.Clay);
            for (int k = -1; k <= 1; k += 2) { var w = new MeshB(); w.Ball(new Vector3(k * 0.55f, 0, 0), new Vector3(0.58f, 0.05f, 0.30f), Palette.Hex(0x6B7C9E), 10); Kit.Obj("wing", t, w.ToMesh("wing"), Kit.Clay, new Vector3(k * 0.2f, 0.52f, -0.05f)); } t.rotation = Quaternion.Euler(0, s * 62, 0); _actors.Add(new Actor { tr = t, v = new Vector3(s * 5.2f, 0, 7.5f), life = 4, kind = 0 }); Sfx.Play("coo", 0.8f); _g.Hud.Say("pigeon", 1);
        }
        public void Chaser()
        {
            int s = _r.Sign; if (_g.Track.Exit != null && _g.Track.Exit.Side == s && _g.Z > _g.Track.Exit.Z - 30 && _g.Z < _g.Track.Exit.Z + 60) s = -s; var b = new Body(_world, RedView.Red, 1); b.Scale = 1.5f; b.tr.position = new Vector3(s * 6.6f, Track.GY, _g.Z - 7); b.Play(Clip.Run, 0, 1.25f); var l = new Label(b.tr, "ГДЕ МОЙ ЗАКАЗ?!", new Vector3(0, 2.15f, 0), 0.5f, Color.white, Palette.Hex(0x9E1329), 0.36f, false, 3, 2.6f); _actors.Add(new Actor { tr = b.tr, body = b, v = new Vector3(0, 0, 15.5f), life = 3.6f, kind = 1, l = l }); _g.Hud.Say("chase", 1);
        }
        public void Balloon()
        {
            int s = _r.Sign; var t = new GameObject("balloon").transform; t.SetParent(_world, false); t.position = new Vector3(s * 4.6f, -3.5f, _g.Z + 27); var c = _r.Pick(new[] { Ui.Red, Ui.Gold, Ui.Cyan, Palette.Hex(0xB07CFF) }); var m = new MeshB(); m.Ball(new Vector3(0, 1.5f, 0), new Vector3(1.05f, 1.25f, 1.05f), c, 18); m.Cyl(new Vector3(0, 0.15f, 0), new Vector3(0, 0.30f, 0), 0.12f, 0.04f, 0.02f, c, 8); m.Cyl(new Vector3(0, -1.4f, 0), new Vector3(0, 0.2f, 0), 0.015f, 0.015f, 0.003f, Color.white, 5); Kit.Obj("b", t, m.ToMesh("balloon"), Kit.Clay);
            new Label(t, _r.Pick(Thoughts), new Vector3(0, 1.5f, -1.15f), 0.42f, Color.white, Palette.Hex(0x1B2440), 0.36f, false, 3, 1.9f); _actors.Add(new Actor { tr = t, v = new Vector3(0, 1.7f, 0), life = 6, kind = 2 });
        }
        void TickActors()
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                var a = _actors[i]; a.t += Clock.Dt; a.tr.position += a.v * Clock.Dt; if (a.kind == 0) { a.tr.position += Vector3.up * (Mathf.Sin(a.t * 14) * 0.03f); float w = Mathf.Sin(a.t * 26) * 48 + 8; a.tr.GetChild(2).localRotation = Quaternion.Euler(0, 0, -w); a.tr.GetChild(3).localRotation = Quaternion.Euler(0, 0, w); }
                if (a.kind == 1) a.body.Tick(Clock.Dt); if (a.kind == 2) a.tr.rotation = Quaternion.Euler(0, 0, Mathf.Sin(a.t * 1.6f) * 7); if (a.t > a.life) { Object.Destroy(a.tr.gameObject); _actors.RemoveAt(i--); }
            }
        }
    }
}
