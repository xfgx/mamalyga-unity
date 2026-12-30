using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Автоигрок: настоящими касаниями ходит по меню, проходит уровни, гуляет, работает, снимает ключевые кадры и пишет отчёт. Запуск: -autotest [-autotestOut папка] [-levels N] [-lang ru|en].</summary>
    public sealed class AutoPlay
    {
        public static Action<string> Shot; public static float Linger = 3.4f; /// <summary>Играть назло: худшие ворота, бежать на сильных.</summary>
        public static bool Bad; public static string Lang = "ru"; public static bool Tour = true; App _a; readonly string _out; readonly int _levels; readonly StringBuilder _log = new StringBuilder(); int _pass, _fail; public bool Done; Vector2 _f; float _tapT, _wait, _stateT; Mode _was = Mode.Ready; readonly HashSet<string> _shots = new HashSet<string>(); bool _tap; int _walletBefore, _frames, _tour; float _dtSum, _roundT; int _finished; readonly List<float> _dts = new List<float>(); string _lastCap = "";
        // сцена внутри забега
        float _rel, _flick, _stuckT, _sideT, _roamT; int _sideD = 1; Vector3 _lastPos; Round _round; int _script; readonly HashSet<string> _did = new HashSet<string>(); Gig _wantGig; Vector2 _joy;
        public AutoPlay(string outDir, int levels) { _out = outDir; _levels = levels; }
        public static AutoPlay FromArgs()
        {
            string[] a; try { a = Environment.GetCommandLineArgs(); } catch { return null; } int i = Array.IndexOf(a, "-autotest"); if (i < 0) return null; string o = "."; int n = 4; for (int k = 0; k < a.Length - 1; k++) { if (a[k] == "-autotestOut") o = a[k + 1]; if (a[k] == "-levels") int.TryParse(a[k + 1], out n); if (a[k] == "-lang") Lang = a[k + 1]; } if (Array.IndexOf(a, "-notour") >= 0) Tour = false; return new AutoPlay(o, n);
        }
        public SaveData StartSave() => new SaveData { level = 1, seed = 7, lang = Lang, coins = 700 };
        public void Init(App a) { _a = a; Touch1.Synthetic = true; _f = new Vector2(Screen.width * 0.5f, Screen.height * 0.28f); Line("# Автопрогон «Мамалыги»"); Line($"Экран {Screen.width}×{Screen.height}, Unity {Application.unityVersion}, язык {Lang}"); if (!Tour) _tour = 99; }
        void Line(string s) { _log.Append(s).Append('\n'); Debug.Log("[auto] " + s); }
        void Check(bool ok, string s) { if (ok) _pass++; else _fail++; Line((ok ? "- PASS " : "- **FAIL** ") + s); }
        void Snap(string n) { if (!_shots.Add(n)) return; Line("- SHOT " + n); if (Shot != null) Shot(n);
#if !PREVIEW
            else ScreenCapture.CaptureScreenshot(Path.Combine(_out, n + ".png"));
#endif
        }
        void TapPx(Vector2 p) { if (_tapT > 0) return; _tap = true; _tapT = 0.16f; Touch1.SynPos = p; Touch1.SynHeld = true; }
        void TapUi(Vector2 u) => TapPx(Ui.ToPx(u)); void TapMid() => TapPx(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f));
        Btn Find(params string[] titles) { for (int i = Ui.Buttons.Count - 1; i >= 0; i--) { var b = Ui.Buttons[i]; if (b.Visible && b.Enabled) foreach (var t in titles) if (b.Title.Text == t) return b; } return null; }
        bool Press(params string[] titles) { var b = Find(titles); if (b == null) return false; TapUi(b.Center); return true; }

        public void Tick()
        {
            if (Done) return; float dt = Clock.Udt; _frames++; _dtSum += dt; if (_frames > 30) _dts.Add(Time.unscaledDeltaTime); _tapT -= dt; if (_tap) { if (_tapT < 0.09f) { _tap = false; Touch1.SynHeld = false; } return; } var r = _a.Round; if (r == null) return; if (r != _round) { _round = r; _did.Clear(); _script = r.Plan.Number % 4; _wantGig = null; _roundT = 0; _stateT = 0; _was = r.State; }
            if (r.State != _was) { Line($"  · {_was} -> {r.State} (ур. {r.Plan.Number}, сила {r.St.Power}, мамалыга {r.St.Coins}, z={r.Z:F0}, {Clock.UNow:F0} с)"); _was = r.State; _stateT = 0; _roamT = 0; _wait = 0; _wantGig = null; Touch1.SynHeld = false; } _stateT += dt; _roundT += dt; string L = "L" + r.Plan.Number + "_"; var cap = r.Hud.Caption; if (cap != "" && cap != _lastCap) Line("  «" + cap + "»"); _lastCap = cap;
            if (_roundT > 240) { Check(false, $"уровень {r.Plan.Number} завис в состоянии {r.State}, z={r.Z:F0}, x={r.X:F1}, гиг {r.Active?.GetType().Name}"); Finish(); return; }
            if (r.Adhd.AdOpen) { Touch1.SynHeld = false; if ((_wait -= dt) < 0) { _wait = 0.45f; Snap("ad"); TapUi(r.Adhd.AdClose); } return; }
            switch (r.State)
            {
                case Mode.Ready: MenuTour(r, dt, L); break;
                case Mode.Run: Steer(r, dt, L); break;
                case Mode.Leap: Touch1.SynHeld = false; if (_stateT > 0.55f) Snap(L + "20_leap"); break;
                case Mode.Roam: Walk(r, dt, L); break;
                case Mode.Gig: PlayGig(r, dt, L); break;
                case Mode.Hang: Touch1.SynHeld = false; if (r.HangLeft > 0 && r.Hero.Current != Clip.Leap) { if (r.HangTaps == 3) Snap(L + "30_hang"); TapMid(); } break;
                case Mode.Cannon: Touch1.SynHeld = false; if (r.Cannon.Aiming) { Snap(L + (r.Cannon.Kick ? "40_kick" : "40_aim")); if (_stateT > 1.8f && Mathf.Abs(r.Cannon.Needle - 0.5f) < 0.05f) TapMid(); } break;
                case Mode.Flight: Touch1.SynHeld = false; if (_stateT > 0.17f && r.Cannon.Kick) Snap(L + "40_kick2"); if (_stateT > 1.2f) Snap(L + "41_flight"); if (_stateT > 0.6f && r.Cannon.Flips < 3) TapMid(); if (r.Mult > 0) Snap(L + "42_land"); break;
                case Mode.Result: Touch1.SynHeld = false; if (_stateT > 2.6f) Snap(L + "50_dance"); if (_stateT < Linger) return; if (_shots.Add(L + "ok")) { Check(r.Mult >= 1 && r.Mult <= 10, $"уровень {r.Plan.Number}: ×{r.Mult}, сила {r.St.Power}/{r.Plan.Par}, {_roundT:F0} с, прогулок {r.St.Roams}, танцев {r.St.Dances}, прыжков {r.St.Jumps}"); Check(_a.Save.coins >= _walletBefore + r.Payout, $"кошелёк {_walletBefore} + {r.Payout} -> {_a.Save.coins}"); Check(_a.Save.level == r.Plan.Number + 1, "уровень засчитан"); _finished++; } if (_finished >= _levels) { Finish(); return; } if ((_wait -= dt) < 0) { _wait = 1.2f; if (_finished % 2 == 1) TapUi(new Vector2(105, Ui.Bottom + 190)); else TapUi(new Vector2(-418, Ui.Bottom + 190)); } break;
                case Mode.Dead: Touch1.SynHeld = false; if (_stateT > 2.2f) { Snap(L + "60_dead"); Line("- INFO упал, пробует ещё раз"); _stateT = 0; TapUi(new Vector2(105, Ui.Bottom + 190)); Bad = false; } break;
            }
        }

        // ================================================================= меню: пройтись по всем вкладкам, купить всё, потыкать героя
        void MenuTour(Round r, float dt, string L)
        {
            Touch1.SynHeld = false; var m = _a.Menu; if (m == null) return; if ((_wait -= dt) > 0) return; _walletBefore = _a.Save.coins; if (_stateT < 0.9f) return; void Next(float w) { _tour++; _wait = w; }
            switch (_tour)
            {
                case 0: Snap(L + "00_menu"); Next(0.15f); break; case 1: TapPx(P(r.Hero.tr.position + Vector3.up)); Next(0.45f); break; case 2: Snap(L + "01_poke"); Next(0.3f); break;
                case 3: TapUi(m.TabAt(Tab.Skins)); Next(0.6f); break; case 4: Press("▶"); Next(0.45f); break; case 5: Snap(L + "02_skins"); { int c = _a.Save.coins, own = _a.Save.OwnedCount; TapUi(new Vector2(0, Ui.Bottom + 283)); _skinC = c; _skinN = own; } Next(0.6f); break;
                case 6: Check(_a.Save.OwnedCount == _skinN + 1 && _a.Save.coins < _skinC, "скин куплен за мамалыгу"); Snap(L + "03_bought"); Next(0.3f); break; case 7: TapUi(m.TabAt(Tab.Ups)); Next(0.6f); break; case 8: { int c = _a.Save.powerLvl; Snap(L + "04_ups"); var b = FirstPrice(); if (b != null) TapUi(b.Center); _skinN = c; } Next(0.6f); break; case 9: Check(_a.Save.powerLvl == _skinN + 1, "сила прокачана"); Next(0.2f); break;
                case 10: TapUi(m.TabAt(Tab.Donate)); Next(0.6f); break; case 11: { Snap(L + "05_donate"); _skinC = _a.Save.nothing; var d = DonateShop.All[0]; Press(d.Price); } Next(1.2f); break; case 12: Snap(L + "06_paying"); Next(3.0f); break; case 13: Check(_a.Save.nothing == _skinC + 1, "куплено ничего"); Snap(L + "07_nothing"); if (_a.Box != null && _a.Box.Open) TapUi(_a.Box.OkAt); Next(0.5f); break;
                case 14: Press("⚙"); Next(0.6f); break; case 15: Snap(L + "08_settings"); Press(Loc.T("ГОТОВО", "DONE")); Next(0.4f); break; case 16: TapUi(new Vector2(330, Ui.Top - 60)); Next(0.6f); break; case 17: Snap(L + "09_trophies"); Press(Loc.T("ЯСНО", "GOT IT")); Next(0.4f); break; case 18: TapUi(m.TabAt(Tab.Home)); Next(0.6f); break;
                case 19: Press("🎵"); Next(0.7f); break; case 20: Snap(L + "09_phone"); Check(_a.Phone.Open, "телефон открылся в меню"); Press(Loc.T("ТРЕКИ", "TRACKS")); Next(0.4f); break; case 21: Snap(L + "09_phone_list"); { var t = Player.Items[2].Title; foreach (var b in Ui.Buttons) if (b.Visible && b.Title.Text.StartsWith(t, System.StringComparison.Ordinal)) { TapUi(b.Center); break; } } Next(0.4f); break;
                case 22: Check(Sfx.Now == Playlist.All[1].Id && Mathf.Abs(Sfx.BeatLen - 60f / 116) < 0.01f, "трек из списка играет, темп " + Sfx.BeatLen); Press(Loc.T("ПЛЕЕР", "PLAYER") + " 1/3"); Next(0.4f); break; case 23: Snap(L + "09_phone_track"); Press(Loc.T("МОЯ МУЗЫКА", "MY MUSIC")); Next(0.5f); break;
                case 24: Snap(L + "09_phone_own"); TapPx(new Vector2(Screen.width * 0.5f, Screen.height * 0.7f)); Next(0.5f); break; case 25: Check(!_a.Phone.Open && _a.Round.State == Mode.Ready, "тап мимо убрал телефон"); Next(0.2f); _tour = 30; break;
                case 30: TapUi(m.PillAt(0)); Next(0.7f); break; case 31: Snap(L + "10_gift"); _skinC = _a.Save.coins; Press(Loc.T("ЗАБРАТЬ", "GRAB IT")); Next(0.9f); break; case 32: Check(_a.Save.giftStep == 1 && _a.Save.coins > _skinC && !Gifts.Ready(_a.Save, _a.Today), "подарок дня забран"); Snap(L + "10_gift_ok"); Next(0.9f); break;
                case 33: TapUi(m.PillAt(1)); Next(0.7f); break; case 34: Snap(L + "10_tasks"); Check(_a.Save.taskGoal[0] > 0 && _a.Save.taskGoal[2] > 0, "дела на сегодня выданы"); Press(Loc.T("ЯСНО", "GOT IT")); Next(0.5f); break;
                case 35: _a.Save.parcels++; m.Refresh(); TapUi(m.PillAt(2)); Next(0.7f); break; case 36: Snap(L + "10_fridge"); foreach (var b in Ui.Buttons) if (b.Visible && b.Title.Text.StartsWith(Loc.T("ОТКРЫТЬ", "OPEN"), System.StringComparison.Ordinal)) { TapUi(b.Center); break; } Next(1.1f); break;
                case 37: Snap(L + "10_box"); Check(_a.Opening != null, "посылка прилетела"); TapMid(); Next(0.4f); break; case 38: TapMid(); Next(0.4f); break; case 39: TapMid(); Next(0.32f); break; case 40: Next(1.4f); break; case 41: Snap(L + "10_prize"); Check(_a.Opening != null && _a.Opening.Opened && Fridge.Have(_a.Save) == 1 && _a.Save.parcels == 0, "магнит из посылки"); Press(Loc.T("НА ХОЛОДИЛЬНИК", "TO THE FRIDGE")); Next(0.7f); break;
                case 42: Snap(L + "10_fridge_ok"); Check(_a.Opening == null && _a.Busy, "холодильник открыт"); Press("🏅"); Next(0.6f); break; case 43: Snap(L + "10_records"); Next(0.2f); break; case 44: _a.Back(); Next(0.5f); break; case 45: Check(!_a.Busy, "кнопка «назад» закрыла окно"); Next(0.1f); _tour = 99; break;
                default: Snap(L + "00_menu"); if (m.Tab != Tab.Home) { TapUi(m.TabAt(Tab.Home)); _wait = 0.6f; return; } TapUi(m.Play); _wait = 1; break;
            }
        }
        int _skinC, _skinN; Btn FirstPrice() { foreach (var b in Ui.Buttons) if (b.Visible && b.Title.Text.EndsWith(Loc.Mama, System.StringComparison.Ordinal)) return b; return null; }
        Vector2 P(Vector3 w) { var p = _a.Cam.C.WorldToScreenPoint(w); return new Vector2(p.x, p.y); }

        // ================================================================= дорога
        void Steer(Round r, float dt, string L)
        {
            if (Ring(r, dt, L)) return; float z = r.Z; if (r.Aloft) { Snap(L + "15_fly_air"); CoinView n = null; foreach (var o in r.Obstacles) if (o is Fly fl && z > fl.I.Z && z < fl.I.Z + fl.I.Len) n = fl.Next; if (n != null) { bool up = n.Pos.y > r.Y + 0.35f; if (!up) { Touch1.SynHeld = false; return; } if (!Touch1.SynHeld) { Touch1.SynHeld = true; Touch1.SynPos = _f; return; } Touch1.SynPos += new Vector2(Mathf.Clamp(n.Pos.x - r.TX, -14 * dt, 14 * dt) / (Track.W * 2 * 1.45f) * Screen.width, 0); } return; } if (r.Beamed) { Snap(L + "15_beam_air"); return; } if (r.Fever) Snap(L + "18_rush"); if (_rel > 0) { _rel -= dt; Touch1.SynHeld = false; return; } // стоит и думает
            if (_flick != 0) { Touch1.SynHeld = true; Touch1.SynPos += new Vector2(0, _flick * Screen.height * 2.4f * dt); if (Mathf.Abs(Touch1.SynPos.y - _f.y) > Screen.height * 0.16f) { _f.y = Screen.height * 0.28f; _flick = 0; Touch1.SynHeld = false; } return; }
            if (!Touch1.SynHeld) { Touch1.SynHeld = true; Touch1.SynPos = _f; return; } float want = r.TX; bool set = false; LevelItem e = r.Track.ExitAt(z, 2);
            if (r.Dancing) { Snap(L + "16_dance"); float bf = Sfx.BeatTime % 1; if (bf > 0.9f || bf < 0.1f) { Touch1.SynHeld = false; TapMid(); } if (r.DanceHits >= 4) Snap(L + "17_dance2"); return; }
            if (e == null && r.Grounded && _stateT > 3 && z > 12 && r.Clear(14)) // показать свободу: постоять, побежать назад, спрыгнуть где попало
            { if (_script == 1 && _did.Add("stop")) { _rel = 2.4f; return; } if (_script == 2 && _did.Add("back")) { _flick = -1; return; } if (_script == 3 && _did.Add("off")) _off = r.R.Sign; if (_did.Add("salto")) { _flick = 1; return; } } if (r.Stopped > 1.6f) Snap(L + "18_stop"); if (r.Reversing) Snap(L + "18_back");
            foreach (var g in r.Gates) { float d = g.Item.Z - z; if (g.Passed || d < 0 || d > 20) continue; want = g.Item.L.Apply(r.St.Power) >= g.Item.R.Apply(r.St.Power) ? -1.7f : 1.7f; if (Bad) want = -want; set = true; if (d < 12) Snap(L + "10_gate" + (int)g.Item.Z); break; }
            foreach (var g in r.Gaps) { float d = g.Z - z; if (g.Kind == ItemKind.Bridge && d < 13 && d > -g.Len) { want = g.N > 1 && Mathf.Abs(r.TX + g.X) < Mathf.Abs(r.TX - g.X) ? -g.X : g.X; set = true; if (d < 3) Snap(L + "13_bridge"); } if (g.Kind == ItemKind.Hang && !g.Used && d > 0 && d < 1.7f && r.Grounded && r.Plan.Number % 3 == 0 && _did.Add("over" + g.Z)) { _flick = 1; return; } }
            if (!set) foreach (var o in r.Obstacles) { var i = o.I; float d = i.Z - z; if (d < -i.Len - 1 || d > 12) continue; Snap(L + "15_" + i.Kind); if (i.Kind == ItemKind.Puddle || i.Kind == ItemKind.Cross) want = i.X > 0 ? -2.4f : 2.4f; else if (i.Kind == ItemKind.Pad || i.Kind == ItemKind.Scooter) want = i.X; else if (i.Kind == ItemKind.Pendulum) want = d < 6 ? (Mathf.Sin(Clock.Now) > 0 ? -2.9f : 2.9f) : 0; else if (i.Kind == ItemKind.Quiz) want = -2.4f + 2.4f * (i.N % 3); else if (o is Traffic tf) want = tf.Free; else if (o is Watch wt) { if ((wt.Looking || wt.Soon) && d < 0) { Snap(L + "15_Watch_red"); _rel = 0.1f; Touch1.SynHeld = false; return; } continue; } else if (i.Kind == ItemKind.Beam) want = i.X; else if (o is Belt bl) want = bl.Fast; else if (o is Drop dr) { if (d < -8) Snap(L + "15_Drop_mid"); want = dr.Safe; } else if (o is Chief ch) { if (d < -14) Snap(L + "15_Chief_mid"); if (d < -60) Snap(L + "15_Chief_late"); want = ch.Want; } else continue; set = true; break; }
            if (e != null && z > e.Z - 1) { Snap(L + "19_exit"); if (z > e.Z + 3) { want = e.Side * (Track.W + 1.4f); set = true; } } if (_off != 0) { want = _off * (Track.W + 1.6f); set = true; Snap(L + "19_edge"); if (r.State != Mode.Run) _off = 0; }
            if (!set) foreach (var c in r.CoinViews) { float d = c.Pos.z - z; if (!c.Taken && d > 0.5f && d < 13 && c.Pos.y > -2) { want = Mathf.Clamp(c.Pos.x, -3, 3); break; } } if (!set) foreach (var s in r.Spins) { float d = s.Item.Z - z; if (d > -1 && d < 11) { want = s.Item.X > 0 ? -3.1f : 3.1f; if (d < 7) Snap(L + "15_spinner"); } }
            foreach (var q in r.Reds) { float d = q.Pos.z - z; if (q.Done || d < -0.5f || d > 13) continue; if (r.St.Power >= q.Item.N || Bad) { if (!set) want = q.Pos.x; } else if (Mathf.Abs(want - q.Pos.x) < 1.5f) want = q.Pos.x > 0 ? q.Pos.x - 2.2f : q.Pos.x + 2.2f; if (d < 6) Snap(L + (q.Item.Boss ? "12_boss" : "12_red") + (int)q.Item.Z / 10); break; }
            if (!set && r.Adhd.Gold is Vector3 au && au.z > z && au.z < z + 14 && au.y < 2.5f) { want = au.x; Snap(L + "18_goldbird"); } var m = r.Hud.Mission; if (m != null && !set) { Snap(L + "14_mission_" + m.Kind); if (m.Kind == MissionKind.HugLeft) want = -3; if (m.Kind == MissionKind.HugRight) want = 3; if (m.Kind == MissionKind.Wiggle) want = Mathf.Sin(_stateT * 11) * 2; if (m.Kind == MissionKind.Freeze) want = r.TX; if (m.Kind == MissionKind.Middle) want = 0; if (m.Kind == MissionKind.Shuttle) want = 3 * Mathf.Sign(Mathf.Sin(_stateT * 4)); if (m.Kind == MissionKind.Diet) foreach (var c in r.CoinViews) { float d = c.Pos.z - z; if (!c.Taken && d > 0 && d < 5 && Mathf.Abs(c.Pos.x - want) < 1.3f) want = c.Pos.x > 0 ? c.Pos.x - 1.9f : c.Pos.x + 1.9f; } if (m.Kind == MissionKind.Stop) { _rel = 2.6f; return; } if (m.Kind == MissionKind.Jump && r.Grounded) { _flick = 1; return; } }
            if (_stateT > 6) Snap(L + "11_run"); float need = Mathf.Clamp(want - r.TX, -14 * dt, 14 * dt); Touch1.SynPos += new Vector2(need / (Track.W * 2 * 1.45f) * Screen.width, 0);
        }
        int _off; string _song; float _ringZ; bool _byEdge;
        /// <summary>Достать телефон на бегу, посмотреть, переключить трек, убрать. Герой в это время стоит.</summary>
        bool Ring(Round r, float dt, string L)
        {
            var p = _a.Phone; if (!p.Open) { if (_stateT < 4 || !r.Grounded || r.Dancing || r.Hud.Mission != null || !r.Clear(13) || _did.Contains("phone")) return false; foreach (var q in r.Reds) if (!q.Done && q.Item.N > r.St.Power && q.Pos.z > r.Z - 1 && q.Pos.z < r.Z + 13) return false; _did.Add("phone"); Touch1.SynHeld = false; _song = Sfx.Now; _wait = 1.25f; Press("📱"); return true; }
            if ((_wait -= dt) > 0) return true; if (_did.Add("ph1")) { _ringZ = r.Z; Snap(L + "11_phone"); Press("⏩"); _wait = 0.9f; } else if (_did.Add("ph2")) { Check(Sfx.Now != _song, $"трек на бегу: {_song} -> {Sfx.Now}"); Check(Mathf.Abs(r.Z - _ringZ) < 0.05f, $"с телефоном стоит: z {_ringZ:F2} -> {r.Z:F2}"); Snap(L + "11_phone_next"); Press("❌"); _wait = 0.4f; } else { Check(false, "телефон не закрылся"); p.Show(false); } return true;
        }

        // ================================================================= двор: к пацанам, потом на дорогу — кнопкой, батутом или через край
        void Walk(Round r, float dt, string L)
        {
            _off = 0; _roamT += dt; if (_roamT < 0.9f) { Touch1.SynHeld = false; return; } if (_roamT > 1.6f) Snap(L + "28_yard"); if (_wantGig == null || _wantGig.Played) { _wantGig = null; foreach (var g in r.Gigs) if (!g.Played && Vector3.Distance(g.Out, new Vector3(r.X, Track.GY, r.Z)) < 26) { _wantGig = g; break; } }
            { var q = r.Zone; if (r.X < q.xMin - 0.1f || r.X > q.xMax + 0.1f || r.Z < q.yMin - 0.1f || r.Z > q.yMax + 0.1f) Check(false, $"вышел за край места: x={r.X:F1} z={r.Z:F1}, место {q}"); } Vector3 goal; if (_wantGig != null) { goal = _wantGig.Out + new Vector3(0, 0, 2.2f); if (_wantGig is BeerGig) Snap(L + "27_lads"); } else if (r.St.Roams % 3 == 0) { if (_roamT > 2.6f) { Touch1.SynHeld = false; Press(Loc.T("НА ДОРОГУ", "TO THE ROAD")); return; } goal = new Vector3(r.X, 0, r.Z + 3); }
            else { var q = r.Zone; goal = new Vector3(r.X, 0, q.yMax + 3); if (r.St.Roams % 3 == 2) { float best = 1e9f; foreach (var t in r.Yard.Tramps) { float d = Mathf.Abs(t.x - r.X) + Mathf.Abs(t.z - r.Z); if (d < best && q.Contains(new Vector2(t.x, t.z))) { best = d; goal = t; } } } if (_a.Fade > 0.15f) Snap(L + "28_edge"); }
            var pos = new Vector3(r.X, 0, r.Z); if ((pos - _lastPos).magnitude < 1.2f * dt) _stuckT += dt; else _stuckT = Mathf.Max(0, _stuckT - dt); _lastPos = pos; if (_stuckT > 0.35f) { _stuckT = 0; _sideT = 0.9f; _sideD = -_sideD; } _sideT -= dt; var dir = new Vector2(goal.x - r.X, goal.z - r.Z); dir = dir.normalized; if (_sideT > 0) dir = new Vector2(-dir.y, dir.x) * _sideD + dir * 0.15f; dir = dir.normalized;
            if (!Touch1.SynHeld) { _joy = new Vector2(Screen.width * 0.5f, Screen.height * 0.25f); Touch1.SynPos = _joy; Touch1.SynHeld = true; return; } Touch1.SynPos = _joy + dir * (Screen.width * 0.135f); if (_roamT > 45) { Check(false, $"не вернулся на дорогу: x={r.X:F1} z={r.Z:F1} цель {goal.x:F1};{goal.z:F1}"); Finish(); }
        }

        // ================================================================= подработки
        void PlayGig(Round r, float dt, string L)
        {
            var g = r.Active; if (!(g is KvassGig) && !(g is BabaGig)) Touch1.SynHeld = false; if (_stateT > 0.35f) Snap(L + "21_street"); if (g == null) return;
            if (g is PvzGig p) { if (p.Step == 1) { if (_stateT > 0) Snap(L + "23_scan"); _wait += dt; if (_wait > 1.2f && Mathf.Abs(p.LaserOffset) < 0.3f) { _wait = 0; TapMid(); } } else if (p.Step == 2) { _wait += dt; if (_wait > 0.9f) { Snap(L + "24_boxes"); _wait = 0; var o = p.Order; int b = o.Right; if (_shots.Add(L + "wrong")) b = (b + 1) % 3; TapPx(P(p.BoxPos(b))); } } else _wait = 0; if (_stateT > 2.2f) Snap(L + "22_inside"); if (r.St.Served > 0) Snap(L + "25_given"); }
            else if (g is BusGig b) { if (b.Waiting && b.Left < 2) Snap(L + "23_wait"); if (!b.Waiting && b.Left <= 0) { _wait += dt; if (_wait > 1.5f) Snap(L + "24_bus"); } }
            else if (g is KvassGig k) { if (k.Pouring) { Touch1.SynPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.35f); _wait += dt; bool pour = _wait > 0.7f && k.Level < k.Target - 0.02f; Touch1.SynHeld = pour; if (pour && k.Level > 0.4f) Snap(L + "23_pour"); } else { _wait = 0; Touch1.SynHeld = false; } }
            else if (g is BeerGig w) { if (_stateT > 2.4f) Snap(L + "31_beer"); if (w.Ringing) { if (w.Ring < 1.6f) Snap(L + "32_toast"); if (Mathf.Abs(w.Ring - 1) < 0.1f) { TapMid(); _wait = 0; } } if (_stateT > 13.6f) Snap(L + "33_photo"); }
            else if (g is BabaGig q)
            {
                if (q.Step == 1) { var c = P(q.PotPos); float a = _stateT * 8; Touch1.SynPos = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Screen.width * 0.14f); Touch1.SynHeld = true; if (q.Stirred > 1) Snap(L + "31_stir"); _wait = 0; } else if (q.Step == 2) { _wait += dt; if (_wait > 0.7f) { Snap(L + "32_flip"); TapMid(); } } else if (q.Step == 3) { Touch1.SynHeld = false; float w0 = q.Cuts * 45 + 5; if (Mathf.Abs(Mathf.DeltaAngle(q.ThreadA * 2, w0 * 2)) < 8) TapMid(); if (q.Cuts >= 2) Snap(L + "33_cut"); } else { Touch1.SynHeld = false; if (q.Cuts >= 4) { _wait += dt; if (_wait > 0.9f) Snap(L + "34_slice"); } else _wait = 0; if (_stateT > 0.9f) Snap(L + "30_baba"); }
            }
            else if (g is FunGig u) Fun(u, dt, L);
            else if (g is FishGig f) { if (f.Bite) { Snap(L + "31_bite"); TapMid(); _wait = 0; } if (f.Casts > 0) { _wait += dt; if (r.St.Fish > 0 && _wait > 0.6f) Snap(L + "32_catch"); } }
        }

        Vector2 _sw; float _swT;
        /// <summary>Аттракционы сами говорят, что сделал бы хороший игрок: автопрогон только водит пальцем.</summary>
        void Fun(FunGig u, float dt, string L)
        {
            if (u.Scene != "") Snap(L + "23_" + u.E.Gig + "_" + u.Scene); if (_stateT > 0.9f && _stateT < 1.2f) Snap(L + "22_" + u.E.Gig); var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.35f); if (u is RocketGig rk && rk.Flying) { if (!Touch1.SynHeldLast) { Touch1.SynPos = c; Touch1.SynHeld = true; return; } Touch1.SynHeld = true; Touch1.SynPos += new Vector2(Mathf.Clamp(rk.Want - rk.Rx, -9 * dt, 9 * dt) / 7.4f * Screen.width, 0); return; }
            if (_swT > 0) { _swT -= dt; Touch1.SynHeld = _swT > 0; Touch1.SynPos += _sw * (Screen.width * 0.36f * dt / 0.13f); return; } var a = u.Bot(out var at); if (a == Act.Tap) TapPx(at); else if (a == Act.Swipe) { _sw = at.normalized; _swT = 0.13f; Touch1.SynPos = c; Touch1.SynHeld = true; }
        }

        void Finish()
        {
            Done = true; _dts.Sort(); if (_dts.Count > 0) Line($"- INFO кадров {_dts.Count}, медиана {_dts[_dts.Count / 2] * 1000:F1} мс, p95 {_dts[(int)(_dts.Count * 0.95f)] * 1000:F1} мс (программный рендер — не телефон)"); Line($"\nPASS {_pass} · FAIL {_fail}");
#if !PREVIEW
            try { File.WriteAllText(Path.Combine(_out, "report.md"), _log.ToString()); } catch (IOException) { } Application.Quit(_fail == 0 ? 0 : 1);
#endif
        }
        public bool Ok => _fail == 0 && _finished > 0;
    }
}
