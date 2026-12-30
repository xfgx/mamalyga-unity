using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Телефон героя: выезжает снизу прямо на бегу или в меню. Герой на это время останавливается и утыкается в экран; тап по дороге убирает телефон, и он бежит дальше. Внутри плеер и список треков.
    /// Лежит боком, чтобы занимать мало места; субтитры и камера поднимаются на его высоту (Rise), в меню на это время прячется всё лишнее.</summary>
    public sealed class Phone
    {
        const float PW = 984; const int Cols = 2, Bars = 8; static readonly Color Case = Palette.Hex(0x05070E), Top = Palette.Hex(0x22305A), Low = Palette.Hex(0x0F172E), Dim = Ui.Soft, Dark = new Color(1, 1, 1, 0.12f);
        static readonly int[] Art = { 0xFFC62E, 0xFF6FC4, 0x35C977, 0x19B4FF, 0xFF7A2E, 0xA05CFF, 0xE93B4E };
        readonly App _a; readonly Transform _root; Transform _page, _cover; readonly Shape[] _eq = new Shape[Bars]; Label _by, _note; Btn _play; public bool Open { get; private set; } float _k, _t, _noteT, _h = 330; bool _list; int _pg, _shown;
        /// <summary>0 — в кармане, 1 — перед носом.</summary>
        public float K => _k;
        /// <summary>Сколько места снизу занимает телефон прямо сейчас.</summary>
        public float Rise => _k <= 0 ? 0 : Mathf.Max(0, _root.localPosition.y - Ui.Bottom);
        /// <summary>Строк в списке: на бегу три, чтобы видеть дорогу; в меню на высоком экране четыре.</summary>
        int Rows => Ui.H > 2050 && _a.Round != null && _a.Round.State == Mode.Ready ? 4 : 3;
        int PerPage => Rows * Cols;

        public Phone(App a) { _a = a; _root = Ui.Group(Ui.Root, Vector2.zero, "phone"); _root.gameObject.SetActive(false); }
        public void Toggle() => Show(!Open);
        public void Show(bool on)
        {
            if (on == Open) return; Open = on; Sfx.Play(on ? "notif" : "whoosh", on ? 0.5f : 0.4f); Haptics.Light(); if (!on) return; _root.gameObject.SetActive(true); _list = false; Page(); _a.Save.phoneSeen = true;
        }
        /// <summary>Палец на телефоне — это не руль.</summary>
        public bool Over(Vector2 px) { if (!Open || _a.Paused) return false; var p = Ui.FromPx(px); return Mathf.Abs(p.x) < PW * 0.5f + 10 && p.y < _root.localPosition.y + 20; }
        public bool Press(bool down, bool up) => Ui.Press(Touch1.Pos, down, up, _root);

        void Page()
        {
            if (_page) Ui.Destroy(_page); _page = Ui.Group(_root, Vector2.zero, "page"); _by = _note = null; _play = null; _cover = null; for (int i = 0; i < Bars; i++) _eq[i] = null; _h = _list ? 175 + Rows * 82 : 330; float y = -_h * 0.5f;
            Ui.Shade(_page, new Vector2(0, y - 10), new Vector2(PW, _h), 70, new Color(0, 0.01f, 0.05f, 0.5f), 199); Ui.Rect(_page, new Vector2(0, y), new Vector2(PW, _h), 70, Color.Lerp(Case, Color.white, 0.12f), Case, 200); Ui.Edge(_page, new Vector2(0, y), new Vector2(PW, _h), 70, new Color(1, 1, 1, 0.42f), new Color(1, 1, 1, 0.12f), 201, 4); Ui.Rect(_page, new Vector2(0, y), new Vector2(PW - 28, _h - 28), 58, Top, Low, 202); if (_list) List(); else Now();
        }
        void Now()
        {
            int i = _shown = Player.Index; var it = Player.Now; bool own = it.Id.StartsWith(Playlist.Own, System.StringComparison.Ordinal); var c = Palette.Hex(Art[i % Art.Length]); var cv = Ui.Group(_page, new Vector2(-385, -98), "cover"); Ui.Rect(cv, Vector2.zero, new Vector2(132, 132), 34, Color.Lerp(c, Color.white, 0.25f), Color.Lerp(c, Ui.Night, 0.35f), 203); _cover = Ui.Group(cv, Vector2.zero, "spin"); new Label(_cover, i == 0 ? "📺" : it.Id == Playlist.Other ? "📱" : own ? "❤" : i % 3 == 0 ? Loc.Mama : i % 3 == 1 ? "🎵" : "🪩", Vector3.zero, 104, Color.white, Color.clear, 0, true, 206);
            Ui.Text(_page, it.Title, new Vector2(-296, -72), 54, Color.white, 206, -440, -1); _by = Ui.Text(_page, it.By, new Vector2(-296, -128), 38, Dim, 206, -440, -1); _note = Ui.Text(_page, "", new Vector2(-296, -128), 40, Ui.Gold, 206, -640, -1); _note.Active = false; for (int b = 0; b < Bars; b++) { var m = new MeshB(); m.Round(0, 0, 17, 60, 8, Color.white, Color.white); _eq[b] = new Shape(_page, new Vector2(182 + b * 25, -100), m, 205) { Tint = Color.Lerp(c, Color.white, 0.35f) }; }
            new Btn(_page, new Vector2(420, -78), new Vector2(84, 72), "❌", Dark, () => Show(false), 207, 38, null, 28); Ui.Text(_page, Loc.T("🔋 2 %", "🔋 2%"), new Vector2(420, -138), 28, Dim, 206, -96);
            new Btn(_page, new Vector2(-399, -234), new Vector2(112, 112), "◀", Dark, () => Go(-1), 207, 62, null, 46); _play = new Btn(_page, new Vector2(-268, -234), new Vector2(134, 118), Player.On ? "⏸" : "▶", Ui.Main, () => { Player.Toggle(); _play.Title.Set(Player.On ? "⏸" : "▶"); }, 207, 72, null, 52); new Btn(_page, new Vector2(-137, -234), new Vector2(112, 112), "⏩", Dark, () => Go(1), 207, 62, null, 46);
            new Btn(_page, new Vector2(20, -234), new Vector2(186, 112), Loc.T("ТРЕКИ", "TRACKS"), Dark, () => { _list = true; _pg = Player.Index / PerPage; Page(); }, 207, 46, null, 40); new Btn(_page, new Vector2(292, -234), new Vector2(340, 112), Loc.T("МОЯ МУЗЫКА", "MY MUSIC"), Dark, Mine, 207, 46, null, 40);
        }
        void List()
        {
            int n = Player.Items.Count, per = PerPage, pages = (n + per - 1) / per; _pg = (_pg % pages + pages) % pages; for (int r = 0; r < per; r++)
            {
                int i = _pg * per + r; if (i >= n) break; var it = Player.Items[i]; bool on = i == Player.Index; string s = it.Title.Length > 25 ? it.Title.Substring(0, 24) + "…" : it.Title; new Btn(_page, new Vector2(r % Cols == 0 ? -231 : 231, -66 - r / Cols * 82), new Vector2(446, 70), (on ? "🔊 " : "") + s, on ? Ui.Main : new Color(1, 1, 1, 0.08f), () => { if (Player.Select(i)) Chosen(); else Say(Loc.T("этот файл не играет", "this file won't play")); Page(); }, 207, 42, null, 30) { Pad = 4 };
            }
            float y = -_h + 92; new Btn(_page, new Vector2(-400, y), new Vector2(104, 96), "◀", Dark, () => { _pg--; Page(); }, 207, 52, null, 40); new Btn(_page, new Vector2(-208, y), new Vector2(262, 96), Loc.T("ПЛЕЕР", "PLAYER") + " " + (_pg + 1) + "/" + pages, Dark, () => { _list = false; Page(); }, 207, 44, null, 40); new Btn(_page, new Vector2(-16, y), new Vector2(104, 96), "▶", Dark, () => { _pg++; Page(); }, 207, 52, null, 40);
            new Btn(_page, new Vector2(201, y), new Vector2(312, 96), Loc.T("МОЯ МУЗЫКА", "MY MUSIC"), Dark, Mine, 207, 44, null, 40); new Btn(_page, new Vector2(412, y), new Vector2(92, 96), "❌", Dark, () => Show(false), 207, 40, null, 40);
        }
        void Go(int d) { bool other = Player.Other; Player.Step(d); if (other) { Say(Loc.T("нажал кнопку тому плееру", "pressed the button over there")); return; } Page(); Chosen(); }
        void Chosen() { var r = _a.Round; if (r != null && r.State != Mode.Ready) r.Hud.Say("track", 1); if (r != null) r.Hero.Punch(3); if (Player.Other) Say(Loc.T("игра молчит, играет твой плеер", "the game shuts up, your player plays")); }
        /// <summary>Музыка, которая лежит на телефоне игрока.</summary>
        void Mine()
        {
            OwnMusic.Ask(() =>
            {
                Player.Fill(); switch (OwnMusic.State)
                {
                    case OwnMusic.St.Ready: _list = true; _pg = Player.FirstOwn / PerPage; Page(); break; case OwnMusic.St.Denied: Say(Loc.T("без разрешения не вижу песен", "I can't see songs without permission")); break;
                    case OwnMusic.St.Empty: Say(Loc.T("в телефоне пусто. как в кармане", "no songs. empty like my pockets")); break; default: Say(Loc.T("тут только с настоящим телефоном", "only works on a real phone")); break;
                }
            });
        }
        /// <summary>Короткий ответ телефона вместо имени автора.</summary>
        void Say(string s) { if (_list) { _list = false; Page(); } if (_by == null) return; _note.Set(s); Note(true); _noteT = 2.8f; }
        void Note(bool on) { _note.Active = on; _by.Active = !on; foreach (var e in _eq) if (e != null) e.Active = !on; }

        public void Tick()
        {
            var st = _a.Round != null ? _a.Round.State : Mode.Dead; if (Open && st != Mode.Ready && st != Mode.Run && st != Mode.Roam) Show(false); if (Open && Touch1.Down && !_a.Paused && !Over(Touch1.Pos)) { Show(false); if (st == Mode.Ready) Touch1.Eat(); }
            _k = Mathf.MoveTowards(_k, Open ? 1 : 0, Clock.Udt * 4.5f); if (_k <= 0) { if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false); return; } _t += Clock.Udt; _root.localPosition = new Vector3(0, Mathf.Lerp(-Ui.H * 0.5f - 60, Ui.Bottom + _h, Ease.Out(_k)), 0); if (_list || _by == null) return; if (_shown != Player.Index) Page(); // песня кончилась, заиграла следующая
            if (_noteT > 0 && (_noteT -= Clock.Udt) <= 0) Note(false); bool on = Player.On && Sfx.On && !Clock.Paused; float bt = Sfx.Beat; _cover.localRotation = Quaternion.Euler(0, 0, on ? Mathf.Sin(Sfx.BeatTime * Mathf.PI * 0.5f) * 11 : 0); float cs = 1 + (on ? 0.12f * bt : 0); _cover.localScale = new Vector3(cs, cs, 1);
            for (int i = 0; i < Bars; i++) if (_eq[i] != null) { float h = on ? 0.16f + 0.5f * bt * (0.5f + 0.5f * Mathf.Sin(i * 2.4f + (int)Sfx.BeatTime * 1.7f)) + 0.34f * Mathf.Abs(Mathf.Sin(_t * (2.2f + i % 4) + i)) : 0.12f; _eq[i].tr.localScale = new Vector3(1, h * 1.35f, 1); }
        }
        public void Destroy() => Ui.Destroy(_root);
    }
}
