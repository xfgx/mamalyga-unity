using System;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Телефон героя: выезжает снизу прямо на бегу или в меню. Герой при этом бежит сам и медленнее — уткнулся в экран. Внутри плеер и список треков.</summary>
    public sealed class Phone
    {
        const float PW = 760, SW = 704, Shown = 690; const int Rows = 5, Bars = 13; static readonly Color Case = Palette.Hex(0x141A2E), Top = Palette.Hex(0x4B2FC9), Low = Palette.Hex(0x1B1147), Dim = Palette.Hex(0xB9AEF0), Pill = Palette.Hex(0x6A4DF0);
        static readonly int[] Art = { 0xFFC62E, 0xFF6FC4, 0x35C977, 0x19B4FF, 0xFF7A2E, 0xA05CFF, 0xE93B4E };
        readonly App _a; readonly Transform _root; Transform _page, _cover; readonly Shape[] _eq = new Shape[Bars]; Label _by, _note; Btn _play; public bool Open { get; private set; } float _k, _t, _noteT; bool _list; int _pg, _shown;
        /// <summary>0 — в кармане, 1 — перед носом.</summary>
        public float K => _k;

        public Phone(App a)
        {
            _a = a; _root = Ui.Group(Ui.Root, Vector2.zero, "phone"); float y = -430; Ui.Rect(_root, new Vector2(0, y), new Vector2(PW + 14, 900), 86, new Color(0, 0.05f, 0.2f, 0.35f), 200); Ui.Rect(_root, new Vector2(0, y - 8), new Vector2(PW, 880), 80, Case, 201); Ui.Rect(_root, new Vector2(0, y - 10), new Vector2(SW, 832), 58, Top, Low, 202);
            Ui.Text(_root, "13:37", new Vector2(-300, -62), 38, Color.white, 206, -160, -1); Ui.Text(_root, Loc.T("🔋 2 %", "🔋 2%"), new Vector2(0, -62), 38, Dim, 206, -200); new Btn(_root, new Vector2(286, -70), new Vector2(96, 76), "❌", Palette.Hex(0x3A2A8C), () => Show(false), 207, 40, null, 34); _root.gameObject.SetActive(false);
        }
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
            if (_page) Ui.Destroy(_page); _page = Ui.Group(_root, Vector2.zero, "page"); _by = _note = null; _play = null; _cover = null; for (int i = 0; i < Bars; i++) _eq[i] = null; if (_list) List(); else Now();
        }
        void Now()
        {
            int i = _shown = Player.Index; var it = Player.Now; bool own = it.Id.StartsWith(Playlist.Own, System.StringComparison.Ordinal); var c = Palette.Hex(Art[i % Art.Length]); var cv = Ui.Group(_page, new Vector2(-225, -218), "cover"); Ui.Rect(cv, Vector2.zero, new Vector2(200, 200), 40, Color.Lerp(c, Color.white, 0.25f), c, 203); _cover = Ui.Group(cv, Vector2.zero, "spin"); new Label(_cover, i == 0 ? "📺" : it.Id == Playlist.Other ? "📱" : own ? "❤" : i % 3 == 0 ? Loc.Mama : i % 3 == 1 ? "🎵" : "🪩", new Vector3(0, 4, 0), 130, Color.white, Color.Lerp(c, Ui.Ink, 0.55f), 0.16f, true, 205);
            Ui.Text(_page, it.Title, new Vector2(-95, -165), 54, Color.white, 206, -420, -1); _by = Ui.Text(_page, it.By, new Vector2(-95, -220), 38, Dim, 206, -420, -1); _note = Ui.Text(_page, "", new Vector2(-95, -252), 40, Ui.Gold, 206, 400, -1); _note.Active = false; for (int b = 0; b < Bars; b++) { var m = new MeshB(); m.Round(0, 0, 20, 60, 10, Color.white, Color.white); _eq[b] = new Shape(_page, new Vector2(-84 + b * 33, -292), m, 205) { Tint = Color.Lerp(c, Color.white, 0.35f) }; }
            new Btn(_page, new Vector2(-215, -420), new Vector2(180, 130), "◀", Pill, () => Go(-1), 207, 70, null, 60); _play = new Btn(_page, new Vector2(0, -420), new Vector2(210, 150), Player.On ? "⏸" : "▶", Palette.Hex(0xFF4F9A), () => { Player.Toggle(); _play.Title.Set(Player.On ? "⏸" : "▶"); }, 207, 84, null, 70); new Btn(_page, new Vector2(215, -420), new Vector2(180, 130), "⏩", Pill, () => Go(1), 207, 70, null, 60);
            new Btn(_page, new Vector2(-172, -580), new Vector2(330, 108), Loc.T("ТРЕКИ", "TRACKS"), Palette.Hex(0x3A2A8C), () => { _list = true; _pg = Player.Index / Rows; Page(); }, 207, 50, null, 40); new Btn(_page, new Vector2(172, -580), new Vector2(330, 108), Loc.T("МОЯ МУЗЫКА", "MY MUSIC"), Ui.Green, Mine, 207, 50, null, 40);
        }
        void List()
        {
            int n = Player.Items.Count, pages = (n + Rows - 1) / Rows; _pg = (_pg + pages) % pages; for (int r = 0; r < Rows; r++)
            {
                int i = _pg * Rows + r; if (i >= n) break; var it = Player.Items[i]; bool on = i == Player.Index; new Btn(_page, new Vector2(0, -158 - r * 84), new Vector2(650, 72), (on ? "🔊 " : "") + it.Title + (it.By == "" || i == 0 ? "" : " · " + it.By), on ? Ui.Green : Palette.Hex(0x4A36B8), () => { if (Player.Select(i)) Chosen(); else Say(Loc.T("этот файл не играет", "this file won't play")); Page(); }, 207, 42, null, 30) { Pad = 4 };
            }
            new Btn(_page, new Vector2(-235, -600), new Vector2(150, 100), "◀", Pill, () => { _pg--; Page(); }, 207, 56, null, 40); new Btn(_page, new Vector2(0, -600), new Vector2(290, 100), Loc.T("ПЛЕЕР", "PLAYER") + " " + (_pg + 1) + "/" + pages, Palette.Hex(0x3A2A8C), () => { _list = false; Page(); }, 207, 46, null, 40); new Btn(_page, new Vector2(235, -600), new Vector2(150, 100), "▶", Pill, () => { _pg++; Page(); }, 207, 56, null, 40);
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
                    case OwnMusic.St.Ready: _list = true; _pg = Player.FirstOwn / Rows; Page(); break; case OwnMusic.St.Denied: Say(Loc.T("без разрешения не вижу песен", "I can't see songs without permission")); break;
                    case OwnMusic.St.Empty: Say(Loc.T("в телефоне пусто. как в кармане", "no songs. empty like my pockets")); break; default: Say(Loc.T("тут только с настоящим телефоном", "only works on a real phone")); break;
                }
            });
        }
        /// <summary>Короткий ответ телефона вместо имени автора.</summary>
        void Say(string s) { if (_list) { _list = false; Page(); } if (_by == null) return; _note.Set(s); Note(true); _noteT = 2.8f; }
        void Note(bool on) { _note.Active = on; _by.Active = !on; foreach (var e in _eq) if (e != null) e.Active = !on; }

        public void Tick()
        {
            var st = _a.Round != null ? _a.Round.State : Mode.Dead; if (Open && st != Mode.Ready && st != Mode.Run && st != Mode.Roam) Show(false); if (Open && st == Mode.Ready && Touch1.Down && !Over(Touch1.Pos)) { Show(false); Touch1.Eat(); }
            _k = Mathf.MoveTowards(_k, Open ? 1 : 0, Clock.Udt * 4.5f); if (_k <= 0) { if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false); return; } _t += Clock.Udt; _root.localPosition = new Vector3(0, Mathf.Lerp(-Ui.H * 0.5f - 60, Ui.Bottom + Shown, Ease.Out(_k)), 0); if (_list || _by == null) return; if (_shown != Player.Index) Page(); // песня кончилась, заиграла следующая
            if (_noteT > 0 && (_noteT -= Clock.Udt) <= 0) Note(false); bool on = Player.On && Sfx.On && !Clock.Paused; float bt = Sfx.Beat; _cover.localRotation = Quaternion.Euler(0, 0, on ? Mathf.Sin(Sfx.BeatTime * Mathf.PI * 0.5f) * 11 : 0); float cs = 1 + (on ? 0.12f * bt : 0); _cover.localScale = new Vector3(cs, cs, 1);
            for (int i = 0; i < Bars; i++) if (_eq[i] != null) { float h = on ? 0.16f + 0.5f * bt * (0.5f + 0.5f * Mathf.Sin(i * 2.4f + (int)Sfx.BeatTime * 1.7f)) + 0.34f * Mathf.Abs(Mathf.Sin(_t * (2.2f + i % 4) + i)) : 0.12f; _eq[i].tr.localScale = new Vector3(1, h * 1.35f, 1); }
        }
        public void Destroy() => Ui.Destroy(_root);
    }
}
