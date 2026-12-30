using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Автоигрок: настоящими касаниями проходит уровни, снимает ключевые кадры и пишет отчёт. Запуск: -autotest [-autotestOut папка] [-levels N].</summary>
    public sealed class AutoPlay
    {
        public static Action<string> Shot; public static float Linger = 3.4f; /// <summary>Играть назло: худшие ворота, бежать на сильных.</summary>
        public static bool Bad; App _a; readonly string _out; readonly int _levels; readonly StringBuilder _log = new StringBuilder(); int _pass, _fail; public bool Done; Vector2 _f; float _tapT, _wait, _stateT; Mode _was = Mode.Ready; readonly HashSet<string> _shots = new HashSet<string>(); bool _tap; int _startLevel, _walletBefore, _frames; float _dtSum, _dtMax, _roundT; public bool SkipExit; int _finished; readonly List<float> _dts = new List<float>(); string _lastCap = "";
        public AutoPlay(string outDir, int levels) { _out = outDir; _levels = levels; }
        public static AutoPlay FromArgs()
        {
            string[] a; try { a = Environment.GetCommandLineArgs(); } catch { return null; } int i = Array.IndexOf(a, "-autotest"); if (i < 0) return null; string o = "."; int n = 4; for (int k = 0; k < a.Length - 1; k++) { if (a[k] == "-autotestOut") o = a[k + 1]; if (a[k] == "-levels") int.TryParse(a[k + 1], out n); } return new AutoPlay(o, n);
        }
        public SaveData StartSave() => new SaveData { level = 1, seed = 7 };
        public void Init(App a) { _a = a; Touch1.Synthetic = true; _f = new Vector2(Screen.width * 0.5f, Screen.height * 0.28f); _startLevel = a.Save.level; Line("# Автопрогон «Мамалыги»"); Line($"Экран {Screen.width}×{Screen.height}, Unity {Application.unityVersion}"); }
        void Line(string s) { _log.Append(s).Append('\n'); Debug.Log("[auto] " + s); }
        void Check(bool ok, string s) { if (ok) _pass++; else _fail++; Line((ok ? "- PASS " : "- **FAIL** ") + s); }
        void Snap(string n) { if (!_shots.Add(n)) return; Line("- SHOT " + n); if (Shot != null) Shot(n);
#if !PREVIEW
            else ScreenCapture.CaptureScreenshot(Path.Combine(_out, n + ".png"));
#endif
        }
        void TapPx(Vector2 p) { if (_tapT > 0) return; _tap = true; _tapT = 0.16f; Touch1.SynPos = p; Touch1.SynHeld = true; }
        void TapUi(Vector2 u) => TapPx(Ui.ToPx(u));

        public void Tick()
        {
            if (Done) return; float dt = Clock.Udt; _frames++; _dtSum += dt; if (_frames > 30) _dts.Add(Time.unscaledDeltaTime); _tapT -= dt; if (_tap) { if (_tapT < 0.09f) { _tap = false; Touch1.SynHeld = false; } return; } var r = _a.Round; if (r == null) return; if (r.State != _was) { Line($"  · {_was} -> {r.State} (ур. {r.Plan.Number}, сила {r.St.Power}, мамалыга {r.St.Coins}, z={r.Z:F0})"); _was = r.State; _stateT = 0; } _stateT += dt; _roundT += dt; string L = "L" + r.Plan.Number + "_"; var cap = r.Hud.Caption; if (cap != "" && cap != _lastCap) Line("  «" + cap + "»"); _lastCap = cap;
            if (_roundT > 150) { Check(false, $"уровень {r.Plan.Number} завис в состоянии {r.State}"); Finish(); return; }
            if (r.Adhd.AdOpen) { Touch1.SynHeld = false; if ((_wait -= dt) < 0) { _wait = 0.45f; Snap(L + "ad"); TapUi(r.Adhd.AdClose); } return; }
            switch (r.State)
            {
                case Mode.Ready: if (_stateT < 0.8f) return; Snap(L + "00_menu"); if (_stateT < 1.1f) return; if (_stateT < 1.15f) { Touch1.SynPos = _f; Touch1.SynHeld = true; } else Touch1.SynPos += new Vector2(Screen.width * 0.6f * dt, 0); _walletBefore = _a.Save.coins; break;
                case Mode.Run: Steer(r, dt, L); break;
                case Mode.Leap: Touch1.SynHeld = false; if (_stateT > 0.55f) Snap(L + "20_leap"); break;
                case Mode.Gig: PlayGig(r, dt, L); break;
                case Mode.Hang: Touch1.SynHeld = false; if (r.HangLeft > 0 && r.HangTaps >= 0 && r.Hero.Current != Clip.Leap) { if (r.HangTaps == 3) Snap(L + "30_hang"); TapPx(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f)); } break;
                case Mode.Cannon: Touch1.SynHeld = false; if (r.Cannon.Aiming) { Snap(L + "40_aim"); if (_stateT > 1.8f && Mathf.Abs(r.Cannon.Needle - 0.5f) < 0.05f) TapPx(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f)); } break;
                case Mode.Flight: Touch1.SynHeld = false; if (_stateT > 1.0f) Snap(L + "41_flight"); if (_stateT > 0.4f && r.Cannon.Flips < 3) TapPx(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f)); if (r.Mult > 0) Snap(L + "42_land"); break;
                case Mode.Result: Touch1.SynHeld = false; if (_stateT > 2.6f) Snap(L + "50_dance"); if (_stateT < Linger) return; if (r.Payout >= 0 && !_shots.Contains(L + "ok")) { _shots.Add(L + "ok"); Check(r.Mult >= 1 && r.Mult <= 10, $"уровень {r.Plan.Number}: пушка ×{r.Mult}, сила {r.St.Power}/{r.Plan.Par}, {_roundT:F0} с"); Check(_a.Save.coins == _walletBefore + r.Payout, $"кошелёк {_walletBefore} + {r.Payout} = {_a.Save.coins}"); Check(_a.Save.level == r.Plan.Number + 1, "уровень засчитан"); _finished++; } if (_finished >= _levels) { Finish(); return; } if ((_wait -= dt) < 0) { _wait = 1.2f; _roundT = 0; TapUi(new Vector2(0, Ui.Bottom + 190)); } break;
                case Mode.Dead: Touch1.SynHeld = false; if (_stateT > 2.2f) { Snap(L + "60_dead"); Line("- INFO упал, пробует ещё раз"); _wait = 0; _stateT = 0; _roundT = 0; TapUi(new Vector2(0, Ui.Bottom + 230)); Bad = false; } break;
            }
        }

        void Steer(Round r, float dt, string L)
        {
            if (!Touch1.SynHeld) { Touch1.SynHeld = true; Touch1.SynPos = _f; return; } float want = r.TX; bool set = false; var e = r.Track.Exit; float z = r.Z;
            foreach (var g in r.Gates) { float d = g.Item.Z - z; if (g.Passed || d < 0 || d > 20) continue; want = g.Item.L.Apply(r.St.Power) >= g.Item.R.Apply(r.St.Power) ? -1.7f : 1.7f; if (Bad) want = -want; set = true; if (d < 12) Snap(L + "10_gate" + (int)g.Item.Z); break; }
            if (e != null && !e.Used && !SkipExit && z > e.Z - 3 && z < e.Z + e.Len) { if (z > e.Z - 1) Snap(L + "19_exit"); if (z > e.Z + 5) { want = e.Side * (Track.W + 1.3f); set = true; } }
            if (!set) foreach (var c in r.CoinViews) { float d = c.Pos.z - z; if (!c.Taken && d > 0.5f && d < 13) { want = c.Pos.x; break; } }
            if (!set) foreach (var s in r.Spins) { float d = s.Item.Z - z; if (d > -1 && d < 11) { want = s.Item.X > 0 ? -3.1f : 3.1f; if (d < 7) Snap(L + "15_spinner"); } }
            foreach (var q in r.Reds) { float d = q.Pos.z - z; if (q.Done || d < -0.5f || d > 13) continue; if (r.St.Power >= q.Item.N || Bad) { if (!set) want = q.Pos.x; } else if (Mathf.Abs(want - q.Pos.x) < 1.5f) want = q.Pos.x > 0 ? q.Pos.x - 2.2f : q.Pos.x + 2.2f; if (d < 6) Snap(L + "12_red" + (int)q.Item.Z / 10); break; }
            var m = r.Hud.Mission; if (m != null && !set) { Snap(L + "14_mission_" + m.Kind); if (m.Kind == MissionKind.HugLeft) want = -3; if (m.Kind == MissionKind.HugRight) want = 3; if (m.Kind == MissionKind.Wiggle) want = Mathf.Sin(_stateT * 11) * 2; if (m.Kind == MissionKind.Freeze) want = r.TX; }
            if (_stateT > 6) Snap(L + "11_run"); float need = Mathf.Clamp(want - r.TX, -9 * dt * 1.6f, 9 * dt * 1.6f); Touch1.SynPos += new Vector2(need / (Track.W * 2 * 1.45f) * Screen.width, 0);
        }

        void PlayGig(Round r, float dt, string L)
        {
            Touch1.SynHeld = false; if (_stateT > 0.35f) Snap(L + "21_street");
            if (r.Gig is PvzGig p) { if (p.Step == 1) { if (_stateT > 0) Snap(L + "23_scan"); _wait += dt; if (_wait > 1.2f && Mathf.Abs(p.LaserOffset) < 0.3f) { _wait = 0; TapPx(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f)); } } else if (p.Step == 2) { _wait += dt; if (_wait > 0.9f) { Snap(L + "24_boxes"); _wait = 0; var o = p.Order; int b = o.Right; if (_shots.Add(L + "wrong")) b = (b + 1) % 3; var sp = _a.Cam.C.WorldToScreenPoint(p.BoxPos(b)); TapPx(new Vector2(sp.x, sp.y)); } } else _wait = 0; if (_stateT > 2.2f) Snap(L + "22_inside"); if (r.St.Served > 0) Snap(L + "25_given"); }
            else if (r.Gig is BusGig b) { if (b.Waiting && b.Left < 2) Snap(L + "23_wait"); if (!b.Waiting && b.Left <= 0) { _wait += dt; if (_wait > 1.5f) Snap(L + "24_bus"); } }
            else if (r.Gig is KvassGig k) { if (k.Pouring) { Touch1.SynPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.35f); _wait += dt; if (_wait > 0.7f && k.Level < k.Target - 0.02f) { Touch1.SynHeld = true; if (k.Level > 0.4f) Snap(L + "23_pour"); } } else _wait = 0; }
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
