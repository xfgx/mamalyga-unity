using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Воспроизводимые прогоны с реальным конвейером жестов (синтетические касания) и скриншотами.
    /// Запуск: игра с аргументом -autotest [-autotestOut путь]. Фиксированные seed; время идёт шагами 1/30 с (Time.captureFramerate),
    /// поэтому результат не зависит от скорости машины. В обычной игре не активируется.</summary>
    public sealed class AutoTest : MonoBehaviour
    {
        public static bool Requested => Environment.GetCommandLineArgs().Contains("-autotest");
        string _out; readonly List<string> _checks = new List<string>(); readonly List<float> _frameMs = new List<float>();
        int _pass, _fail; GameRoot _g; float _lastReal;
        GestureInput In => GestureInput.I;
        RunDirector Run => _g.run;
        Hero H => _g.run.hero;

        IEnumerator Start()
        {
            _g = GetComponent<GameRoot>();
            var args = Environment.GetCommandLineArgs();
            int oi = Array.IndexOf(args, "-autotestOut");
            _out = oi >= 0 && oi + 1 < args.Length ? args[oi + 1] : Path.Combine(Application.persistentDataPath, "autotest");
            Directory.CreateDirectory(_out);
            Time.captureFramerate = 30;
            _g.saves.Data.wallet = 300; // как в примере из промпта: 300 → 300 + итог
            yield return Frames(20);
            yield return Shot("00_menu");
            _g.screen = Screen2.Skins; yield return Frames(4); yield return Shot("01_skins");
            _g.screen = Screen2.Shop; yield return Frames(4); yield return Shot("02_shop");
            _g.screen = Screen2.Menu;
            yield return Guard(ScenarioPvz());
            yield return Guard(ScenarioKiosk());
            yield return Guard(ScenarioTrail15());
            yield return Guard(ScenarioDanceAndHang());
            yield return Guard(ScenarioFinal());
            WriteReport();
            yield return Frames(2);
            Application.Quit(_fail == 0 ? 0 : 3);
        }

        IEnumerator Guard(IEnumerator scenario)
        {
            while (true)
            {
                object cur;
                try { if (!scenario.MoveNext()) break; cur = scenario.Current; }
                catch (Exception e) { Check(false, "исключение в сценарии: " + e.GetType().Name + ": " + e.Message); Debug.LogException(e); break; }
                yield return cur;
            }
        }

        // ————————————————— сценарий 1: ворота → прыжок к ПВЗ → вход → сканер → код → ошибка коробкой → исправление → выдача → выход
        IEnumerator ScenarioPvz()
        {
            _g.StartRun(new RunDirector.Options { seed = 12345, layout = "receipt_straight", branches = new[] { BranchKind.Pvz, BranchKind.Kiosk, BranchKind.Roof } });
            yield return Frames(30);
            yield return Shot("10_start");
            var gate = Run.plan.Gates[0];
            // подбегаем к первым воротам: снимок в момент выбора (ворота ~17 м впереди)
            yield return Until(() => Run.HeroD > gate.d - 17f, 30f);
            yield return Shot("11_gate_choice");
            int before = Run.run.Trail.Count;
            yield return Lane(-1.4f); // левая панель
            yield return Until(() => Run.HeroD > gate.d + 1.5f, 10f);
            yield return Frames(20);
            var gv = Run.gates.FirstOrDefault();
            Check(gv != null && Run.run.Trail.Count - before == (gv != null ? gv.pair.Left.Members.Count : -1), "левая панель дала ровно обещанный состав: " + (Run.run.Trail.Count - before));
            yield return Shot("12_gate_joined");

            var pvzPlan = Run.plan.Branches.First(b => b.kind == BranchKind.Pvz);
            var pvz = Run.branches.OfType<PvzScene>().First();
            yield return Until(() => Run.HeroD > pvzPlan.d - 9f, 40f);
            yield return Shot("13_pvz_visible_from_track");
            // сход: уводим героя за край со стороны ПВЗ
            yield return Lane(pvzPlan.side * 5.5f);
            // на медленном CI-рендере герой может успеть упасть ещё во время ведения пальцем — это тоже сход
            yield return Until(() => (!H.Grounded && H.transform.position.y < Run.plan.Height - 0.5f) || (H.Grounded && H.transform.position.y < 1f), 5f);
            Check(!H.OnTrack, "сход с трассы к ПВЗ");
            yield return Frames(6); yield return Shot("14_drop");
            yield return Until(() => H.Grounded && H.transform.position.y < 1f, 5f);
            yield return Frames(15); yield return Shot("15_landed"); 
            // идём к двери пальцем (виртуальный джойстик)
            var door = pvz.transform.position + Quaternion.Euler(0, pvzPlan.heading, 0) * Vector3.right * pvzPlan.side * -4.8f;
            yield return Walk(door, 12f, 0.8f);
            var inside = pvz.transform.position + Quaternion.Euler(0, pvzPlan.heading, 0) * Vector3.right * pvzPlan.side * -2.6f;
            yield return Walk(inside, 6f, 0.6f);
            yield return Frames(20); yield return Shot("16_inside"); 
            Check(Interior.At(H.transform.position) != null, "герой внутри ПВЗ, камера — интерьерная");
            Check(Run.trail.followers.All(f => Interior.At(f.pos) == null), "компания осталась снаружи");

            yield return TapObject(GameObject.Find("Scanner").transform.position, 8f, () => H.carriedKind == "scanner");
            Check(H.carriedKind == "scanner", "сканер взят"); yield return Frames(10); yield return Shot("17_scanner");
            var customer = pvz.GetComponentsInChildren<Rig>().First(r => r.speaker == "Покупатель");
            yield return TapObject(customer.transform.position + Vector3.up * 1.45f, 8f, () => pvz.step == PvzScene.Step.FindParcel);
            Check(pvz.step == PvzScene.Step.FindParcel, "код считан, номер " + pvz.orderId); yield return Frames(6); yield return Shot("18_scanned");
            var parcels = pvz.GetComponentsInChildren<Parcel>();
            var wrong = parcels.First(p => p.orderId != pvz.orderId); var right = parcels.First(p => p.orderId == pvz.orderId);
            yield return TapObject(wrong.transform.position + Vector3.up * 0.2f, 8f, () => H.carried == wrong.gameObject);
            Check(H.carried == wrong.gameObject, "взята неверная коробка " + wrong.orderId);
            yield return TapObject(customer.transform.position + Vector3.up * 1.45f, 8f, () => H.state == HeroState.Move && Speech.Current != null && Speech.Current.text.Contains("не моя"));
            Check(pvz.step != PvzScene.Step.Done, "неверная коробка не принята"); yield return Frames(8); yield return Shot("19_wrong_box");
            yield return TapObject(right.transform.position + Vector3.up * 0.2f, 8f, () => H.carried == right.gameObject);
            Check(H.carried == right.gameObject && wrong.transform.parent != H.rig.handR, "коробка заменена одним действием");
            int col0 = Run.run.Collected;
            yield return TapObject(customer.transform.position + Vector3.up * 1.45f, 8f, () => pvz.step == PvzScene.Step.Done);
            Check(pvz.step == PvzScene.Step.Done && Run.run.Collected - col0 == 8, "выдано, +8 один раз (" + (Run.run.Collected - col0) + ")");
            yield return Frames(20); yield return Shot("20_delivered");
            yield return TapObject(customer.transform.position + Vector3.up * 1.45f, 3f, () => false);
            Check(Run.run.Collected - col0 == 8, "повторная выдача не дублирует награду");
            // выход пальцем, как игрок: из-за стойки по проходу к двери и на улицу
            foreach (var wp in new[] { pvz.FloorPoint(2.3f, 3.2f), pvz.FloorPoint(0.3f, 3.2f), pvz.FloorPoint(-3.2f, 0f), pvz.FloorPoint(-5.6f, 0f) })
                yield return Walk(wp, 6f, 0.6f);
            yield return Frames(30); yield return Shot("21_outside_followers_waited");
            Check(Interior.At(H.transform.position) == null, "герой вышел из ПВЗ");
            Check(Run.trail.followers.Count == Run.run.Trail.Count && Run.trail.followers.All(f => Vector3.Distance(f.pos, H.transform.position) < 12f), "состав сохранён после выхода, компания ждала у входа");
        }

        // ————————————————— сценарий 1б: киоск — выпить, бросить бутылку, помочь трезвому с пьяным забором
        IEnumerator ScenarioKiosk()
        {
            _g.StartRun(new RunDirector.Options { seed = 555, layout = "receipt_straight", branches = new[] { BranchKind.Kiosk, BranchKind.Pvz, BranchKind.Roof } });
            yield return Frames(10);
            var k = Run.branches.OfType<KioskScene>().First(); var bp = Run.plan.Branches.First(b => b.kind == BranchKind.Kiosk);
            H.Teleport(k.FloorPoint(-6.5f, 0.4f) + Vector3.up * 0.2f, bp.heading + 90f * bp.side); H.running = false;
            yield return Frames(45); yield return Shot("60_kiosk");
            var bottle = k.transform.Find("Bottle");
            yield return TapObject(bottle.position, 8f, () => H.drunk > 0);
            Check(H.drunk > 0 && Run.run.Has("drank"), "киоск: выпил из бутылки"); yield return Frames(20); yield return Shot("61_kiosk_drunk");
            yield return TapObject(bottle.position, 4f, () => Run.run.Has("bottle_thrown"));
            Check(Run.run.Has("bottle_thrown"), "киоск: бутылка брошена");
            int c0 = Run.run.Collected;
            var sober = k.GetComponentsInChildren<Rig>().First(x => x.transform.parent == k.transform && x.speaker != "Приятель" && x.speaker != "Второй приятель");
            yield return TapObject(sober.transform.position + Vector3.up * 1.2f, 8f, () => Run.run.Has("fence_home"));
            Check(Run.run.Has("fence_home") && Run.run.Collected - c0 == 4, "киоск: забор ушёл домой, +4 (" + (Run.run.Collected - c0) + ")");
            yield return Frames(40); yield return Shot("62_fence_home");
        }

        // ————————————————— сценарий 2: компания из 15 на трассе, производительность, видимость героя
        IEnumerator ScenarioTrail15()
        {
            _g.StartRun(new RunDirector.Options { seed = 777, layout = "receipt_straight" });
            yield return Frames(10);
            var ex = Run.run.ExcludedArchetypes(); int added = 0;
            foreach (var c in CharacterCatalog.All) { if (added >= 15) break; if (ex.Contains(c.Archetype)) continue; Run.run.Trail.Add(c.Id); ex.Add(c.Archetype); Run.trail.Add(c.Id, H.transform.position - H.Forward * (2 + added)); added++; }
            Check(Run.trail.followers.Select(f => f.def.Archetype).Distinct().Count() == 15, "15 уникальных спутников");
            _frameMs.Clear(); _lastReal = Time.realtimeSinceStartup;
            int occl = 0, samples = 0;
            for (int i = 0; i < 300; i++)
            {
                yield return null; float now = Time.realtimeSinceStartup; _frameMs.Add((now - _lastReal) * 1000f); _lastReal = now;
                if (i % 10 == 0) { samples++; if (HeroOccluded()) occl++; }
                if (i == 120) yield return Shot("30_trail15_run");
                if (i == 240) yield return Shot("31_trail15_run_b");
            }
            Check(occl <= samples / 5, "герой виден с 15 спутниками (перекрыт в " + occl + " из " + samples + " проверок)");
            var sorted = _frameMs.OrderBy(x => x).ToList();
            _checks.Add("INFO кадр (CI, программный рендер — не телефон): медиана " + sorted[sorted.Count / 2].ToString("0.0") + " мс, p95 " + sorted[(int)(sorted.Count * 0.95f)].ToString("0.0") + " мс, память " + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024)) + " МБ, GC(0) " + GC.CollectionCount(0));
            // стоп у ворот без выбора и разворот
            In.InjectSwipe(new Vector2(Screen.width / 2f, Screen.height * 0.55f), new Vector2(Screen.width / 2f, Screen.height * 0.35f));
            yield return Frames(30);
            Check(H.speed < 0.5f, "свайп вниз — остановка");
            In.InjectSwipe(new Vector2(Screen.width / 2f, Screen.height * 0.55f), new Vector2(Screen.width / 2f, Screen.height * 0.35f));
            yield return Frames(30);
            Check(H.dirSign == -1, "второй свайп вниз — разворот"); yield return Frames(15); yield return Shot("32_turned_around");
            float camD = Vector3.Distance(Camera.main.transform.position, H.transform.position + Vector3.up * 1.4f);
            Check(camD > 3f && !HeroOccluded(), "после разворота камера не в затылке и герой виден (" + camD.ToString("0.0") + " м)");
        }

        // ————————————————— сценарий 3: танец спереди и вис на кромке
        IEnumerator ScenarioDanceAndHang()
        {
            _g.StartRun(new RunDirector.Options { seed = 4242, layout = "receipt_straight" });
            yield return Frames(20);
            In.InjectSwipe(new Vector2(Screen.width / 2f, Screen.height * 0.55f), new Vector2(Screen.width / 2f, Screen.height * 0.35f));
            yield return Frames(30);
            var hs = Camera.main.WorldToScreenPoint(H.transform.position + Vector3.up);
            In.InjectDown(hs); for (int i = 0; i < 20; i++) { In.InjectMove(hs); yield return null; }
            In.InjectUp(hs);
            yield return Frames(45);
            Check(H.state == HeroState.Dance, "удержание на герое — танец"); yield return Shot("40_dance_front");
            int c0 = Run.run.Collected; yield return Frames(15); In.InjectTap(new Vector2(20, 20)); yield return Frames(5);
            Check(Run.run.Collected - c0 == 2, "награда за танец дольше 1,5 с");
            // вис: телепорт к разрыву, прыжок
            var gap = Run.plan.Gaps[0];
            H.Teleport(V.U(Run.plan.PointAt(gap.d0 - 7f)) + Vector3.up * 0.1f, Run.plan.HeadingAt(gap.d0)); H.running = true;
            yield return Until(() => Run.HeroD > gap.d0 - 0.6f, 5f);
            In.InjectSwipe(new Vector2(Screen.width / 2f, Screen.height * 0.4f), new Vector2(Screen.width / 2f, Screen.height * 0.6f));
            yield return Until(() => H.state == HeroState.Hang, 4f);
            Check(H.state == HeroState.Hang, "прыжок к кромке — вис"); yield return Frames(10); yield return Shot("41_hang");
            In.InjectTap(new Vector2(20, 20)); yield return Frames(10); yield return Shot("42_pullup");
            yield return Frames(20);
            In.InjectSwipe(new Vector2(Screen.width / 2f, Screen.height * 0.4f), new Vector2(Screen.width / 2f, Screen.height * 0.6f));
            yield return Until(() => H.state == HeroState.Move, 3f);
            Check(H.state == HeroState.Move && H.transform.position.y > Run.plan.Height + 1f, "свайп вверх — вылез на кромку");
        }

        // ————————————————— сценарий 4: финал ×5, зачисление ровно один раз
        IEnumerator ScenarioFinal()
        {
            _g.StartRun(new RunDirector.Options { seed = 99, layout = "receipt_straight" });
            yield return Frames(10);
            for (int i = 0; i < 84; i++) Run.run.Award("auto" + i, 1);
            int wallet0 = _g.saves.Data.wallet;
            H.Teleport(V.U(Run.plan.PointAt(Run.plan.Length - 4f)) + Vector3.up * 0.1f, Run.plan.HeadingAt(Run.plan.Length)); H.running = true;
            yield return Until(() => Run.cannon.phase == CannonStage.Phase.Aim, 6f);
            yield return Frames(20); yield return Shot("50_cannon_aim_view");
            var sol = ShotVerifier.FindShot(Run.cannon.mountain, 4);
            float Hh = Mathf.Max(480, Screen.height), len = Mathf.Max(0.05f, sol.power01) * 0.38f * Hh;
            var s = new Vector2(Screen.width * 0.6f, Screen.height * 0.5f);
            var to = s - new Vector2(Mathf.Cos(sol.angleDeg * Mathf.Deg2Rad), Mathf.Sin(sol.angleDeg * Mathf.Deg2Rad)) * len;
            In.InjectDown(s); for (int i = 0; i < 6; i++) { In.InjectMove(Vector2.Lerp(s, to, (i + 1) / 6f)); yield return null; }
            yield return Frames(4); yield return Shot("51_aiming");
            In.InjectUp(to);
            yield return Until(() => Run.cannon.phase == CannonStage.Phase.Flying, 2f);
            bool tucking = false, opened = false;
            for (int i = 0; i < 400 && Run.cannon.phase == CannonStage.Phase.Flying; i++)
            {
                var fl = Run.cannon.Flight;
                if (!tucking && !opened && fl.Time >= 0.11f) { In.InjectDown(new Vector2(Screen.width / 2f, Screen.height / 2f)); tucking = true; }
                else if (tucking && fl.Rotation >= sol.releaseAtDeg) { In.InjectUp(new Vector2(Screen.width / 2f, Screen.height / 2f)); tucking = false; opened = true; }
                else if (tucking) In.InjectMove(new Vector2(Screen.width / 2f, Screen.height / 2f));
                if (i == 20) yield return Shot("52_flight");
                yield return null;
            }
            yield return Frames(10); yield return Shot("53_landed");
            yield return Until(() => _g.screen == Screen2.Results, 5f);
            yield return Frames(5); yield return Shot("54_results");
            var r = _g.lastResult;
            Check(r != null && r.multiplier == 5 && r.payout == 420 && r.walletAfter == wallet0 + 420, "84 × 5 = 420, кошелёк " + wallet0 + " → " + (r != null ? r.walletAfter : -1));
            var again = Economy.Commit(_g.saves, Run.run, 5);
            Check(again.alreadyCommitted && _g.saves.Data.wallet == wallet0 + 420, "повторное зачисление невозможно");
        }

        // ————————————————— помощники
        IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
        IEnumerator Until(Func<bool> cond, float seconds)
        {
            float t = 0; while (!cond() && t < seconds) { t += Time.deltaTime; yield return null; }
            if (!cond()) Check(false, "таймаут ожидания (" + seconds + " с) на " + new System.Diagnostics.StackTrace().GetFrame(1)?.GetMethod()?.Name);
        }
        /// <summary>Ведём пальцем вбок, пока герой не выйдет на нужное боковое смещение.</summary>
        IEnumerator Lane(float lat)
        {
            var p = new Vector2(Screen.width / 2f, Screen.height * 0.3f); In.InjectDown(p);
            for (int i = 0; i < 90; i++)
            {
                float dx = (lat - H.lateralTarget) * H.dirSign / 0.0075f * Mathf.Max(320, Screen.width) / 1080f;
                if (Mathf.Abs(dx) < 2f || !H.OnTrack) break;
                p.x += Mathf.Clamp(dx, -40f, 40f); In.InjectMove(p); yield return null;
            }
            In.InjectUp(p); yield return Frames(2);
        }
        /// <summary>Виртуальный джойстик: держим палец со смещением в сторону цели на экране.</summary>
        IEnumerator Walk(Vector3 target, float seconds, float tolerance)
        {
            var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.7f); In.InjectDown(c); yield return null;
            float t = 0; int ramp = 0;
            while (t < seconds)
            {
                var d = target - H.transform.position; d.y = 0; if (d.magnitude < tolerance) break;
                var cam = Camera.main.transform; var cf = cam.forward; cf.y = 0; cf.Normalize(); var cr = cam.right; cr.y = 0; cr.Normalize();
                var dirS = new Vector2(Vector3.Dot(d.normalized, cr), Vector3.Dot(d.normalized, cf));
                ramp = Mathf.Min(ramp + 1, 10); // плавно, как палец: не взмах
                In.InjectMove(c + dirS * Screen.height * 0.1f * (ramp / 10f)); t += Time.deltaTime; yield return null;
            }
            In.InjectUp(c); yield return Frames(3);
            var left = target - H.transform.position; left.y = 0;
            var pvzL = Run.branches.OfType<PvzScene>().FirstOrDefault();
            string loc = pvzL ? (" · в координатах ПВЗ x=" + Vector3.Dot(H.transform.position - pvzL.transform.position, pvzL.OutwardDir).ToString("0.0") + " z=" + Vector3.Dot(H.transform.position - pvzL.transform.position, pvzL.AlongDir).ToString("0.0")) : "";
            _checks.Add("INFO Walk" + loc + ": осталось " + left.magnitude.ToString("0.00") + " м, позиция " + H.transform.position.ToString("F1") + ", состояние " + H.state + ", onTrack " + H.OnTrack + ", скорость " + H.measuredSpeed.ToString("0.0") + ", за " + t.ToString("0.0") + " с");
        }
        /// <summary>Отладочный кадр сверху: где герой и спутники относительно сцены.</summary>
        IEnumerator TopShot(string name, Vector3 center)
        {
            var rig = _g.camRig; rig.enabled = false; var tr = rig.transform; var p0 = tr.position; var r0 = tr.rotation;
            tr.SetPositionAndRotation(center + Vector3.up * 28f, Quaternion.Euler(90, 0, 0));
            yield return Shot(name);
            tr.SetPositionAndRotation(p0, r0); rig.enabled = true;
        }
        /// <summary>Тап по точке мира и ожидание результата (герой сам подходит по проходам).</summary>
        IEnumerator TapObject(Vector3 world, float seconds, Func<bool> done)
        {
            var sp = Camera.main.WorldToScreenPoint(world);
            In.InjectTap(new Vector2(sp.x, sp.y));
            yield return Frames(3);
            float t = 0; while (!done() && t < seconds) { t += Time.deltaTime; if (H.state == HeroState.Move && t > 1.2f && !done()) { sp = Camera.main.WorldToScreenPoint(world); In.InjectTap(new Vector2(sp.x, sp.y)); t += 0.5f; } yield return null; }
            yield return Frames(5);
        }
        bool HeroOccluded()
        {
            var cam = Camera.main; var hp = H.transform.position;
            var hc = cam.WorldToScreenPoint(hp + Vector3.up); var hh = cam.WorldToScreenPoint(hp + Vector3.up * 2f); float r = Mathf.Abs(hh.y - hc.y) * 0.8f;
            foreach (var f in Run.trail.followers)
            {
                var fc = cam.WorldToScreenPoint(f.rig.transform.position + Vector3.up); if (fc.z <= 0 || fc.z >= hc.z) continue;
                if (Vector2.Distance(fc, hc) < r) return true;
            }
            return false;
        }
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_out, name + ".png"));
            Debug.Log("[AutoTest] кадр " + name + " на " + Time.frameCount + " (реальное время " + Time.realtimeSinceStartup.ToString("0") + " с)");
            _checks.Add("SHOT " + name + " · камера: " + (_g.camRig ? _g.camRig.subMode : "") + (Run != null ? " · seed " + Run.Seed + " · d=" + Run.HeroD.ToString("0") + " · состояние " + H.state : ""));
            yield return null;
        }
        void Check(bool ok, string what) { if (ok) _pass++; else _fail++; _checks.Add((ok ? "PASS " : "FAIL ") + what); Debug.Log("[AutoTest] " + (ok ? "PASS " : "FAIL ") + what); WriteReport(); }
        void WriteReport()
        {
            var lines = new List<string> { "# Автопрогон «Мамалыги»", "", "Экран " + Screen.width + "×" + Screen.height + ", Unity " + Application.unityVersion + ", " + DateTime.UtcNow.ToString("u"), "", "PASS " + _pass + " · FAIL " + _fail, "" };
            lines.AddRange(_checks.Select(c => "- " + c));
            if (Run != null) { lines.Add(""); lines.Add("## Журнал последнего раунда"); lines.AddRange(Run.log.Select(l => "- " + l)); }
            File.WriteAllLines(Path.Combine(_out, "report.md"), lines);
        }
    }
}
