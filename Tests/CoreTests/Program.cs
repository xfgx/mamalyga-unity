using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Mamalyga.Core;

/// <summary>Тесты ядра без Unity: проходимость уровней тремя типами игроков, экономика, ПВЗ, тексты и сохранение.</summary>
static class Program
{
    static int _ok, _bad;
    static void Check(bool c, string what) { if (c) _ok++; else { _bad++; if (_bad < 40) Console.WriteLine("FAIL " + what); } }
    sealed class Json : ISaveSerializer
    {
        static readonly JsonSerializerOptions O = new JsonSerializerOptions { IncludeFields = true };
        public string ToJson(SaveData d) => JsonSerializer.Serialize(d, O); public SaveData FromJson(string j) => JsonSerializer.Deserialize<SaveData>(j, O);
    }

    enum Bot { Best, Random, Worst }
    /// <summary>Проход уровня без рук: ворота выбираются по типу бота, красных ловкий бот обходит, если они сильнее.</summary>
    static RunState Play(LevelPlan p, int upgrade, Bot bot, Rng r)
    {
        var s = new RunState(RunStart(upgrade));
        foreach (var it in p.Items)
        {
            s.CollectDebt(it.Z);
            if (it.Kind == ItemKind.Gates)
            {
                int a = it.L.Apply(s.Power), b = it.R.Apply(s.Power); bool left = bot == Bot.Best ? a >= b : bot == Bot.Worst ? a < b : r.Chance(0.5f);
                s.ApplyGate(left ? it.L : it.R, it.Z);
            }
            else if (it.Kind == ItemKind.Red)
            {
                bool dodge = s.Power < it.N && (bot == Bot.Best || (bot == Bot.Random && r.Chance(0.5f))) && !(it.Boss && bot != Bot.Best);
                if (!dodge) s.HitRed(it.N);
            }
            else if (it.Kind == ItemKind.Spinner && r.Chance(0.4f)) s.HitSpinner();
            if (s.Dead) break;
        }
        return s;
    }
    static int RunStart(int up) => LevelGenerator.StartPower(up);

    static int Main()
    {
        // --- каталог
        var ids = new HashSet<string>(GateCatalog.All.Select(g => g.Id)); Check(ids.Count == GateCatalog.All.Length, "id ворот уникальны");
        foreach (var (l, rr) in GateCatalog.Pairs) { Check(ids.Contains(l) && ids.Contains(rr) && l != rr, $"пара {l}/{rr}"); }
        foreach (var g in GateCatalog.All) { Check(GateCatalog.Pairs.Any(q => q.l == g.Id || q.r == g.Id), "ворота нигде не используются: " + g.Id); Check(g.Title.Split(' ').Max(w => w.Length) <= 14, "длинное слово: " + g.Title); }

        // --- все символы есть в атласе шрифта
        string root = AppContext.BaseDirectory; while (root != null && !Directory.Exists(Path.Combine(root, "MamalygaUnity"))) root = Path.GetDirectoryName(root);
        var font = File.ReadAllBytes(Path.Combine(root, "MamalygaUnity/Assets/Resources/Data/font.bytes")); int n = (int)BitConverter.ToSingle(font, 20); var glyphs = new HashSet<int>();
        for (int i = 0; i < n; i++) glyphs.Add(BitConverter.ToInt32(font, 24 + i * 24));
        var texts = new List<string>(); foreach (var g in GateCatalog.All) { texts.Add(g.Title); texts.Add(g.Say); } foreach (var k in Captions.Keys) texts.AddRange(Captions.LinesOf(k)); foreach (var s in SkinCatalog.All) texts.Add(s.Name);
        foreach (MissionKind k in Enum.GetValues(typeof(MissionKind))) texts.Add(Mission.Make(k).Text);
        foreach (var f in Directory.GetFiles(Path.Combine(root, "MamalygaUnity/Assets/Scripts"), "*.cs", SearchOption.AllDirectories)) // строки интерфейса
            foreach (var line in File.ReadAllLines(f)) { var code = line.Split("//")[0]; var q = code.Split('"'); for (int i = 1; i < q.Length; i += 2) if (q[i].Any(c => c >= 0x400) || q[i].Any(char.IsSurrogate)) texts.Add(q[i].Replace("\\n", " ")); }
        foreach (var t in texts) foreach (var ru in t.EnumerateRunes()) Check(glyphs.Contains(ru.Value), $"нет глифа '{ru}' (U+{ru.Value:X}) в «{t}»");

        // --- уровни
        int early = 0, best = 0, rand = 0, worst = 0, total = 0; double lenMin = 1e9, lenMax = 0; var mults = new int[11];
        for (int level = 1; level <= 150; level++)
            for (int seed = 1; seed <= 12; seed++)
            {
                var p = LevelGenerator.Make(level, seed); var q = LevelGenerator.Make(level, seed); total++;
                Check(p.Items.Count == q.Items.Count && p.Par == q.Par, "детерминизм");
                Check(p.Items[^1].Kind == ItemKind.Cannon && p.Items.Count(i => i.Kind == ItemKind.Cannon) == 1, "пушка в конце");
                Check(p.Items.Count(i => i.Kind == ItemKind.Exit) == 1, "ровно один съезд"); Check(p.CoinTotal >= 15, "мало мамалыги");
                float last = 0; foreach (var it in p.Items.Where(i => i.Kind != ItemKind.Coins)) { Check(it.Z >= last, $"порядок ур.{level}/{seed} {it.Kind}"); last = it.Z; }
                var ex = p.Items.First(i => i.Kind == ItemKind.Exit); Check(ex.ReturnZ > ex.Z + ex.Len && ex.ReturnZ < p.Length - 10, "возврат со съезда");
                foreach (var h in p.Items.Where(i => i.Kind == ItemKind.Hang)) { Check(ex.ReturnZ < h.Z - 3 || ex.ReturnZ > h.Z + h.Len + 3, $"возврат в разрыв ур.{level}/{seed}"); Check(!p.Items.Any(i => i != h && i.Kind != ItemKind.Exit && i.Z > h.Z - 4 && i.Z < h.Z + h.Len + 3), $"предмет над разрывом ур.{level}/{seed}"); }
                foreach (var it in p.Items.Where(i => i.Kind == ItemKind.Gates)) { Check(it.L.Apply(1) >= 1 && it.R.Apply(1) >= 1, "ворота не убивают"); Check(Math.Abs(it.Z - ex.ReturnZ) > 3.5, $"возврат внутрь ворот ур.{level}/{seed}"); }
                lenMin = Math.Min(lenMin, p.Length); lenMax = Math.Max(lenMax, p.Length);
                var r = new Rng(level * 100 + seed); int up = (int)((LevelGenerator.ExpectedStart(level) - 5) / 2);
                var b = Play(p, up, Bot.Best, r); if (!b.Dead) best++; var a = Play(p, up, Bot.Random, r); if (!a.Dead) { rand++; if (level <= 8) early++; } if (!Play(p, up, Bot.Worst, r).Dead) worst++;
                if (!b.Dead) mults[Finish.Multiplier(b.Power, p.Par, 0.9f, 2)]++;
            }
        Console.WriteLine($"Проходимость: внимательный {100.0 * best / total:F0}%, наугад {100.0 * rand / total:F0}% (уровни 1–8: {100.0 * early / 96:F0}%), назло {100.0 * worst / total:F0}%; длина {lenMin:F0}–{lenMax:F0} м; множители внимательного: {string.Join(" ", mults.Skip(1))}");
        Check(best >= total * 0.99, "внимательный игрок почти всегда доходит"); Check(rand >= total * 0.55 && rand < total, "случайный игрок доходит чаще, чем нет, но не всегда"); Check(worst < best * 0.8, "выбор ворот имеет значение");

        // --- уровень 1 — ролик
        var first = LevelGenerator.Make(1, 1); var g1 = first.Items.Where(i => i.Kind == ItemKind.Gates).ToList();
        Check(g1[0].L.Def.Id == "junk" && g1[0].R.Def.Id == "autowin" && g1[1].L.Def.Id == "cool" && g1[1].R.Def.Id == "power", "порядок ворот как в референсе");
        var e1 = first.Items.First(i => i.Kind == ItemKind.Exit); Check(e1.Gig == GigKind.Pvz && e1.Side == -1 && e1.Z < g1[1].Z && e1.Z + e1.Len > g1[1].Z - 12, "съезд в ПВЗ налево прямо перед «Крутизна/Мощнота»");
        int minPow = first.Items.Where(i => i.Kind == ItemKind.Red).Min(i => i.N); Check(minPow <= 12, "первый красный по силам новичку");

        // --- сила
        var st = new RunState(10); Check(st.HitRed(8) == HitResult.Won && st.Power == 12, "победа даёт четверть"); Check(st.HitRed(20) == HitResult.Hurt && st.Power == 2, "сильный отнимает половину своего"); Check(st.HitRed(9) == HitResult.Dead && st.Power == 0, "ноль — конец");
        st = new RunState(10); st.ApplyGate(GateCatalog.Offer("credit", 10, new Rng(3)), 50); Check(st.Debt > 0 && st.CollectDebt(60) == 0, "кредит не сразу"); int pw = st.Power; int d = st.CollectDebt(100); Check(d > 0 && st.Power == pw - d && st.Power >= 1 && st.CollectDebt(200) == 0, "кредит списан один раз");

        // --- финал и экономика
        Check(Finish.Multiplier(100, 100, 1, 3) >= 6 && Finish.Multiplier(240, 100, 1, 6) == 10 && Finish.Multiplier(1, 100, 0, 0) == 1, "границы множителя");
        for (int i = 0; i < 9; i++) Check(Finish.Distance(i + 1.5f) < Finish.Distance(i + 2.5f), "дальность растёт");
        Check(Economy.Payout(40, 5, 0) == 200 && Economy.Payout(40, 5, 5) == 320, "выплата"); int c0 = 0; for (int i = 0; i < 40; i++) { int c = Economy.UpgradeCost(i); Check(c > c0, "цена растёт"); c0 = c; }

        // --- ПВЗ
        for (int i = 1; i < 400; i++)
        {
            var sh = new PvzShift(i, new Rng(i)); foreach (var o in sh.Orders) { Check(o.Boxes.Distinct().Count() == 3 && o.Boxes[o.Right] == o.Number, "номера коробок"); Check(o.Boxes.All(x => x >= 10 && x <= 99), $"двузначные номера {string.Join(",", o.Boxes)}"); }
            int left = sh.Orders.Count; Check(!sh.Give((sh.Current.Right + 1) % 3) && sh.Mistakes == 1 && sh.Index == 0, "чужую коробку не отдать"); while (!sh.Done) Check(sh.Give(sh.Current.Right), "выдача"); Check(sh.Index == left, "смена закончена");
        }
        Check(PvzShift.Scan(0.1f, out var pf) && pf && PvzShift.Scan(0.9f, out pf) && !pf && !PvzShift.Scan(1.6f, out pf), "сканер");

        // --- микрозадания выполнимы
        foreach (MissionKind k in Enum.GetValues(typeof(MissionKind)))
        {
            var m = Mission.Make(k); float t = 0; int i = 0; while (m.State == MissionState.Active && t < 10) { t += 1 / 60f; i++; float x = k == MissionKind.HugLeft ? -0.8f : 0.8f; m.Tick(1 / 60f, x, k == MissionKind.Wiggle ? (i / 12 % 2 == 0 ? 0.02f : -0.02f) : 0, i % 40 == 0 ? 1 : 0); }
            Check(m.State == MissionState.Done, "задание выполнимо: " + k); m = Mission.Make(k); for (i = 0; i < 700; i++) m.Tick(1 / 60f, 0, k == MissionKind.Freeze ? 0.1f : 0, 0); Check(m.State == MissionState.Failed, "задание можно провалить: " + k);
        }
        // --- субтитры не повторяются подряд
        var cap = new Captions(new Rng(5)); foreach (var k in Captions.Keys) { var a = Captions.LinesOf(k); var seen = new HashSet<string>(); for (int i = 0; i < a.Length; i++) seen.Add(cap.Pick(k)); Check(seen.Count == a.Length, "круг без повторов: " + k); }

        // --- сохранение
        string dir = Path.Combine(Path.GetTempPath(), "mama_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string path = Path.Combine(dir, "s.json");
        var sv = new SaveService(path, new Json()); sv.Data.coins = 777; sv.Data.level = 9; sv.Save(); sv.Data.coins = 900; sv.Save(); File.WriteAllText(path, "{битый");
        var back = new SaveService(path, new Json()); Check(back.Data.coins == 777 && back.Data.level == 9, "битый файл → резервная копия"); Directory.Delete(dir, true);
        var data = new SaveData(); var rr2 = new Rng(1); for (int i = 0; i < SkinCatalog.All.Length - 1; i++) { int s = SkinCatalog.Roll(data, rr2); Check(s > 0 && !data.Owns(s), "скин новый"); data.skinsOwned |= 1 << s; } Check(SkinCatalog.Roll(data, rr2) == -1, "скины закончились");

        Console.WriteLine($"Проверок: {_ok + _bad}, ошибок: {_bad}"); return _bad == 0 ? 0 : 1;
    }
}
