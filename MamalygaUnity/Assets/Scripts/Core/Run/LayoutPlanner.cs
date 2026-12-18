using System;
using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    public enum BranchKind { Pvz, Kiosk, Roof, BusStop, Sports, Yard }

    public sealed class Strip { public V3 a, b; public float width, top; public string tag; }
    public sealed class Ramp { public V3 low, high; public float width; public string tag; }
    public sealed class BranchPlan { public BranchKind kind; public float d; public int side; public V3 origin; public float heading; }
    public sealed class GapPlan { public float d0, d1, rise; }
    public sealed class GateSlot { public float d; public int index; }
    public sealed class PickupPlan { public string id; public V3 pos; }
    public sealed class JokeSlot { public float d; public int side; public string jokeId; public JokePlace place; public V3 pos; public float heading; }

    /// <summary>Чистые данные трассы раунда. Unity-слой только строит по ним геометрию.</summary>
    public sealed class TrackPlan
    {
        public string LayoutId; public float Height = 5f, Width = 6f;
        public List<V3> Path = new List<V3>(); public List<float> Cum = new List<float>();
        public List<Strip> Strips = new List<Strip>();
        public List<Ramp> Ramps = new List<Ramp>();
        public List<BranchPlan> Branches = new List<BranchPlan>();
        public List<GapPlan> Gaps = new List<GapPlan>();
        public List<GateSlot> Gates = new List<GateSlot>();
        public List<PickupPlan> Pickups = new List<PickupPlan>();
        public List<JokeSlot> Jokes = new List<JokeSlot>();
        public V3 Start; public float StartHeading; public bool StartOnGround; public bool PanicReceipt; public bool IntercomArch;
        public float Length => Cum.Count > 0 ? Cum[Cum.Count - 1] : 0;

        public V3 PointAt(float d)
        {
            d = Math.Max(0, Math.Min(Length, d));
            for (int i = 1; i < Path.Count; i++)
                if (d <= Cum[i]) { float t = (d - Cum[i - 1]) / Math.Max(0.001f, Cum[i] - Cum[i - 1]); return Path[i - 1] + (Path[i] - Path[i - 1]) * t; }
            return Path[Path.Count - 1];
        }
        public float HeadingAt(float d)
        {
            for (int i = 1; i < Path.Count; i++)
                if (d <= Cum[i] || i == Path.Count - 1) { var v = Path[i] - Path[i - 1]; return (float)(Math.Atan2(v.x, v.z) * 180 / Math.PI); }
            return 0;
        }
        /// <summary>Ближайшая дистанция по трассе для точки (для привязки шлейфа, шуток, подсказок).</summary>
        public float Project(V3 p, out float lateral)
        {
            float best = float.MaxValue, bestD = 0; lateral = 0;
            for (int i = 1; i < Path.Count; i++)
            {
                var a = Path[i - 1]; var b = Path[i]; var ab = b - a; float len2 = ab.x * ab.x + ab.z * ab.z;
                float t = len2 < 1e-4f ? 0 : ((p.x - a.x) * ab.x + (p.z - a.z) * ab.z) / len2; t = Math.Max(0, Math.Min(1, t));
                var q = a + ab * t; float dx = p.x - q.x, dz = p.z - q.z; float dist = dx * dx + dz * dz;
                if (dist < best)
                {
                    best = dist; bestD = Cum[i - 1] + (float)Math.Sqrt(len2) * t;
                    float len = (float)Math.Sqrt(len2); lateral = len < 1e-3f ? 0 : (ab.z * dx - ab.x * dz) / len;
                }
            }
            return bestD;
        }
        public bool InGap(float d) => Gaps.Any(g => d > g.d0 && d < g.d1);
    }

    public static class LayoutPlanner
    {
        public static readonly string[] StartLayouts = { "receipt_straight", "early_fork", "yard_start", "visible_descent", "hop_start", "curve_start", "narrow_wide", "intercom_arch" };

        public static string PickStartLayout(SaveData save, Rng rng)
        {
            var options = StartLayouts.Where(l => !save.recentLayouts.Contains(l)).ToList();
            if (options.Count == 0) options = StartLayouts.ToList();
            return rng.Pick(options);
        }

        public static TrackPlan Build(string layoutId, Rng rng, float length = 470f, BranchKind[] forcedBranches = null)
        {
            var plan = new TrackPlan { LayoutId = layoutId };
            float H = plan.Height, W = plan.Width;

            // 1. Ось трассы: прямые куски с несколькими поворотами.
            float heading = 0; var p = new V3(0, H, 0); plan.Path.Add(p); plan.Cum.Add(0);
            float d = 0;
            var turnAt = new List<float> { rng.Range(95f, 125f), rng.Range(205f, 235f), rng.Range(330f, 360f) };
            if (layoutId == "curve_start") turnAt.Insert(0, 14f);
            float lastSign = rng.Chance(0.5f) ? 1 : -1;
            foreach (var t in turnAt.Concat(new[] { length }))
            {
                float seg = t - d; if (seg <= 1) continue;
                p = p + V3.FromHeading(heading) * seg; d = t; plan.Path.Add(p); plan.Cum.Add(d);
                if (t < length)
                {
                    lastSign = layoutId == "curve_start" && t < 20 ? 1 : (rng.Chance(0.7f) ? -lastSign : lastSign);
                    heading += lastSign * rng.Range(22f, 38f);
                    heading = Math.Max(-55f, Math.Min(55f, heading));
                }
            }

            // 2. Разрывы с кромкой для виса (всегда хотя бы один).
            float gapD = rng.Range(250f, 280f);
            plan.Gaps.Add(new GapPlan { d0 = gapD, d1 = gapD + 3.2f, rise = 1.4f });
            if (layoutId == "hop_start")
            {
                plan.Gaps.Add(new GapPlan { d0 = 22f, d1 = 23.6f, rise = 0f });
                plan.Gaps.Add(new GapPlan { d0 = 36f, d1 = 37.8f, rise = 0f });
            }
            if (rng.Chance(0.5f)) { float g2 = rng.Range(385f, 405f); plan.Gaps.Add(new GapPlan { d0 = g2, d1 = g2 + 2.8f, rise = 1.3f }); }

            // 3. Полосы трассы. Развилка заменяет участок двумя узкими дорожками.
            float forkA = -1, forkB = -1;
            if (layoutId == "early_fork") { forkA = 14f; forkB = 52f; }
            var cuts = new List<(float a, float b)>();
            foreach (var g in plan.Gaps) cuts.Add((g.d0, g.d1));
            float cursor = 0;
            var breakpoints = new SortedSet<float> { 0, plan.Length };
            foreach (var c in plan.Cum) breakpoints.Add(c);
            foreach (var g in plan.Gaps) { breakpoints.Add(g.d0); breakpoints.Add(g.d1); breakpoints.Add(Math.Min(plan.Length, g.d1 + 6f)); }
            if (forkA > 0) { breakpoints.Add(forkA); breakpoints.Add(forkB); }
            if (layoutId == "narrow_wide") breakpoints.Add(32f);
            var bp = breakpoints.ToList();
            for (int i = 1; i < bp.Count; i++)
            {
                float a = bp[i - 1], b = bp[i]; if (b - a < 0.05f) continue;
                float mid = (a + b) / 2;
                if (cuts.Any(c => mid > c.a && mid < c.b)) continue;
                float top = H;
                var g = plan.Gaps.FirstOrDefault(x => mid > x.d1 && mid < x.d1 + 6f);
                if (g != null) top = H + g.rise;
                float w = W;
                if (layoutId == "narrow_wide") w = mid < 32f ? 3.2f : 8f;
                if (forkA > 0 && mid > forkA && mid < forkB)
                {
                    var A = plan.PointAt(a); var B = plan.PointAt(b); float hd = plan.HeadingAt(mid); var r = V3.RightOf(hd);
                    plan.Strips.Add(new Strip { a = A + r * 3.4f, b = B + r * 3.4f, width = 2.6f, top = top, tag = "fork" });
                    plan.Strips.Add(new Strip { a = A - r * 3.4f, b = B - r * 3.4f, width = 2.6f, top = top, tag = "fork" });
                }
                else plan.Strips.Add(new Strip { a = plan.PointAt(a), b = plan.PointAt(b), width = w, top = top, tag = "main" });
                cursor = b;
            }
            if (forkA > 0)
            {
                // перемычка в начале и в конце развилки
                plan.Strips.Add(new Strip { a = plan.PointAt(forkA - 0.1f), b = plan.PointAt(forkA + 2.2f), width = W + 3f, top = H, tag = "pad" });
                plan.Strips.Add(new Strip { a = plan.PointAt(forkB - 2.2f), b = plan.PointAt(forkB + 0.1f), width = W + 3f, top = H, tag = "pad" });
            }
            // площадки на стыках поворотов
            for (int i = 1; i < plan.Path.Count - 1; i++)
            {
                float c = plan.Cum[i]; if (plan.InGap(c)) continue;
                plan.Strips.Add(new Strip { a = plan.PointAt(c - 2.5f), b = plan.PointAt(c + 2.5f), width = W * 1.35f, top = H, tag = "pad" });
            }

            // 4. Ворота: ~5 штук, вдали от разрывов и стыков.
            // первый осмысленный выбор — через 3–6 с бега; дальше неровный ритм, а не пять одинаковых опорных дистанций
            var gateTargets = new List<float>();
            float first = layoutId == "early_fork" ? 64f : layoutId == "yard_start" ? 26f : rng.Range(22f, 34f);
            for (float gdist = first; gdist < length - 45f; gdist += rng.Range(68f, 108f)) gateTargets.Add(gdist);
            int gi = 0;
            foreach (var gt in gateTargets)
            {
                float gd = gt;
                if (plan.Gaps.Any(x => Math.Abs(gd - x.d0) < 18f || Math.Abs(gd - x.d1) < 18f)) gd += 22f;
                if (plan.Cum.Any(c => Math.Abs(gd - c) < 8f)) gd += 9f;
                if (gd > plan.Length - 40f) continue;
                plan.Gates.Add(new GateSlot { d = gd, index = gi++ });
            }

            // 5. Ответвления: 3–4 короткие сцены внизу у трассы.
            var kinds = new List<BranchKind> { BranchKind.Pvz, BranchKind.Kiosk, BranchKind.Roof, BranchKind.BusStop, BranchKind.Sports, BranchKind.Yard };
            rng.Shuffle(kinds);
            int nb = rng.Chance(0.5f) ? 3 : 4;
            if (forcedBranches != null && forcedBranches.Length > 0)
            {
                foreach (var k in forcedBranches) kinds.Remove(k);
                kinds.InsertRange(0, forcedBranches); nb = Math.Min(4, Math.Max(3, forcedBranches.Length));
            }
            // ПВЗ и киоск — самые интерактивные сцены из видео, чаще попадают в раунд
            if (forcedBranches == null && !kinds.Take(nb).Contains(BranchKind.Pvz) && rng.Chance(0.7f)) { kinds.Remove(BranchKind.Pvz); kinds.Insert(0, BranchKind.Pvz); }
            if (forcedBranches == null && !kinds.Take(nb).Contains(BranchKind.Kiosk) && rng.Chance(0.6f)) { kinds.Remove(BranchKind.Kiosk); kinds.Insert(1, BranchKind.Kiosk); }
            float[] slots = { 78f, 175f, 300f, 375f };
            if (layoutId == "visible_descent") slots[0] = 30f;
            for (int i = 0; i < nb; i++)
            {
                float bd = slots[i] + rng.Range(-6f, 6f);
                int side = rng.Chance(0.5f) ? 1 : -1;
                if (layoutId == "visible_descent" && i == 0) side = -1;
                var tp = plan.PointAt(bd); float hd = plan.HeadingAt(bd);
                var origin = tp + V3.RightOf(hd) * (side * (W / 2 + 13f)); origin.y = 0;
                plan.Branches.Add(new BranchPlan { kind = kinds[i], d = bd, side = side, origin = origin, heading = hd });
                // путь вниз виден заранее, путь назад и выход вперёд — пандусы к трассе
                AddRamp(plan, bd - 26f, side, "branch_back");
                AddRamp(plan, bd + 24f, side, "branch_exit");
            }
            // Страховочные пандусы, чтобы с земли всегда был путь к пушке.
            for (float rd = 56f; rd < plan.Length - 30f; rd += 56f)
            {
                if (plan.Ramps.Any(r => Math.Abs(plan.Project(r.high, out _) - rd) < 25f)) continue;
                AddRamp(plan, rd, ((int)(rd / 56f)) % 2 == 0 ? 1 : -1, "safety");
            }
            if (layoutId == "visible_descent") AddRamp(plan, 8f, -1, "descent", reverse: true);

            // 6. Старт.
            plan.StartHeading = 0;
            if (layoutId == "yard_start")
            {
                plan.StartOnGround = true;
                plan.Start = new V3(0, 0.05f, -34f);
                plan.Ramps.Add(new Ramp { low = new V3(0, 0, -20f), high = new V3(0, H, -1f), width = 4.5f, tag = "yard_start" });
            }
            else plan.Start = new V3(0, H + 0.05f, 2f);
            plan.PanicReceipt = layoutId == "receipt_straight";
            plan.IntercomArch = layoutId == "intercom_arch";

            // 7. Мамалыга на основной трассе: «змейки» по полосам.
            int pid = 0; float lane = 0;
            for (float pd = 10f; pd < plan.Length - 12f; pd += 4.2f)
            {
                if (plan.InGap(pd) || plan.Gaps.Any(g => pd > g.d0 - 2f && pd < g.d1 + 1f)) continue;
                if (plan.Gates.Any(g => Math.Abs(g.d - pd) < 2.5f)) continue;
                if (rng.Chance(0.12f)) continue; // нерегулярные паузы
                if (rng.Chance(0.2f)) lane = rng.Pick(new[] { -1.6f, 0f, 1.6f });
                float lw = layoutId == "narrow_wide" && pd < 32f ? 0f : lane;
                if (layoutId == "early_fork" && pd > forkA && pd < forkB) lw = (pid % 2 == 0 ? 3.4f : -3.4f);
                var pos = plan.PointAt(pd) + V3.RightOf(plan.HeadingAt(pd)) * lw;
                var gg = plan.Gaps.FirstOrDefault(x => pd > x.d1 && pd < x.d1 + 6f); if (gg != null) pos.y += gg.rise;
                pos.y += 0.6f;
                plan.Pickups.Add(new PickupPlan { id = "m" + pid++, pos = pos });
            }
            return plan;
        }

        static void AddRamp(TrackPlan plan, float dTop, int side, string tag, bool reverse = false)
        {
            dTop = Math.Max(14f, Math.Min(plan.Length - 4f, dTop));
            if (plan.InGap(dTop) || plan.Gaps.Any(g => dTop > g.d0 - 14f && dTop < g.d1 + 7f)) dTop += 16f;
            float hd = plan.HeadingAt(dTop); var r = V3.RightOf(hd) * (side * (plan.Width / 2 + 1.7f));
            float dLow = reverse ? dTop + 12f : dTop - 12f;
            var high = plan.PointAt(dTop) + r; var low = plan.PointAt(dLow) + r; low.y = 0;
            plan.Ramps.Add(new Ramp { low = low, high = high, width = 3.2f, tag = tag });
        }
    }
}
