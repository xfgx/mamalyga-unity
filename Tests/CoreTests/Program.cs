using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Mamalyga.Core;

/// <summary>Тесты ядра без Unity: проходимость и разнообразие уровней, экономика, ПВЗ, тексты на двух языках, глифы и сохранение.</summary>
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
        var s = new RunState(LevelGenerator.StartPower(upgrade)); float ride = -99;
        foreach (var it in p.Items)
        {
            s.CollectDebt(it.Z);
            switch (it.Kind)
            {
                case ItemKind.Gates: { int a = it.L.Apply(s.Power), b = it.R.Apply(s.Power); bool left = bot == Bot.Best ? a >= b : bot == Bot.Worst ? a < b : r.Chance(0.5f); s.ApplyGate(left ? it.L : it.R, it.Z); break; }
                case ItemKind.Scooter: ride = it.Z + 58; break;
                case ItemKind.Red: { if (it.Z < ride) { s.HitRed(Math.Min(it.N, s.Power)); break; } bool dodge = s.Power < it.N && (bot == Bot.Best || (bot == Bot.Random && r.Chance(0.6f))) && !(it.Boss && bot != Bot.Best); if (!dodge) s.HitRed(it.N); break; }
                case ItemKind.Quiz: s.AddPower(0.2f, 2); break;
                case ItemKind.Chief: s.AddPower(0.2f, 4); goto case ItemKind.Boulder; case ItemKind.Traffic: case ItemKind.Watch: case ItemKind.Drop: case ItemKind.Spinner: case ItemKind.Pendulum: case ItemKind.Cross: case ItemKind.Boulder: if (r.Chance(bot == Bot.Best ? 0.08f : 0.3f)) s.Bump(); break;
            }
            if (s.Dead) break;
        }
        return s;
    }

    static int Main()
    {
        string root = AppContext.BaseDirectory; while (root != null && !Directory.Exists(Path.Combine(root, "MamalygaUnity"))) root = Path.GetDirectoryName(root);
        // --- каталог
        var ids = new HashSet<string>(GateCatalog.All.Select(g => g.Id)); Check(ids.Count == GateCatalog.All.Length, "id ворот уникальны");
        foreach (var (l, rr) in GateCatalog.Pairs) { Check(ids.Contains(l) && ids.Contains(rr) && l != rr, $"пара {l}/{rr}"); }
        foreach (var g in GateCatalog.All) { Check(GateCatalog.Pairs.Any(q => q.l == g.Id || q.r == g.Id), "ворота нигде не используются: " + g.Id); Check(g.Title.Ru.Split(' ').Max(w => w.Length) <= 14 && g.Title.En.Split(' ').Max(w => w.Length) <= 14, "длинное слово: " + g.Title.Ru); }

        // --- все символы обоих языков есть в атласе шрифта; каждая русская строка интерфейса стоит рядом с английской
        var font = File.ReadAllBytes(Path.Combine(root, "MamalygaUnity/Assets/Resources/Data/font.bytes")); int n = (int)BitConverter.ToSingle(font, 20); var glyphs = new HashSet<int>(); for (int i = 0; i < n; i++) glyphs.Add(BitConverter.ToInt32(font, 24 + i * 24)); glyphs.Add('\n');
        var texts = new List<string>(); var lit = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\""); int lines = 0;
        foreach (var f in Directory.GetFiles(Path.Combine(root, "MamalygaUnity/Assets/Scripts"), "*.cs", SearchOption.AllDirectories))
            foreach (var raw in File.ReadAllLines(f))
            {
                var t = raw.TrimStart(); if (t.StartsWith("//") || f.EndsWith("AutoPlay.cs")) continue; var code = Regex.Replace(raw, @"\s//[^""]*$", ""); foreach (Match m in lit.Matches(code))
                {
                    string s = m.Groups[1].Value.Replace("\\n", "\n").Replace("\\ue000", "\ue000").Replace("\\\"", "\""); if (s.Any(c => c >= 0x400) || s.Any(char.IsSurrogate)) { texts.Add(s); lines++; }
                    if (f.Contains("/Game/") && s.Any(c => c >= 'А' && c <= 'я' || c == 'ё' || c == 'Ё')) { var before = code.Substring(0, m.Index).TrimEnd(); Check(before.EndsWith("Loc.T(") || before.EndsWith("Loc.A(") || before.EndsWith("new Tx("), $"строка без перевода в {Path.GetFileName(f)}: «{s}»"); }
                }
                foreach (Match m in Regex.Matches(code, "Loc\\.A\\(\"([^\"]*)\", \"((?:[^\"\\\\]|\\\\.)*)\"\\)")) Check(m.Groups[1].Value.Split('|').Length == m.Groups[2].Value.Split('|').Length, "разное число вариантов: " + m.Groups[1].Value);
            }
        foreach (bool en in new[] { false, true })
        {
            Loc.En = en; foreach (var g in GateCatalog.All) { texts.Add(g.Title); texts.Add(g.Say); } foreach (var k in Captions.Keys) texts.AddRange(Captions.LinesOf(k)); foreach (var s in SkinCatalog.All) { texts.Add(s.Name); texts.Add(s.About); } foreach (MissionKind k in Enum.GetValues(typeof(MissionKind))) texts.Add(Mission.Make(k).Text);
            foreach (var (a, b) in Feats.All) { texts.Add(a); texts.Add(b); } foreach (var d in DonateShop.All) { texts.Add(d.Icon); texts.Add(d.Name); texts.Add(d.About); texts.Add(d.Price); texts.Add(d.Done); } foreach (var q in Quiz.All) { texts.Add(q.Ask); foreach (var a in q.A) { texts.Add(a); Check(((string)a).Length <= 18, "длинный ответ: " + a); } } foreach (District d in Enum.GetValues(typeof(District))) texts.Add(LevelGenerator.Name(d)); foreach (Law l in Enum.GetValues(typeof(Law))) texts.Add(LevelGenerator.Name(l));
            if (en) foreach (var t in GateCatalog.All.SelectMany(g => new[] { g.Title.En, g.Say.En }).Concat(Captions.Keys.SelectMany(k => Captions.LinesOf(k))).Concat(SkinCatalog.All.SelectMany(s => new[] { s.Name.En, s.About.En })).Concat(Feats.All.SelectMany(q => new[] { q.name.En, q.about.En })).Concat(DonateShop.All.SelectMany(d => new[] { d.Name.En, d.About.En, d.Price.En, d.Done.En }))) Check(!string.IsNullOrWhiteSpace(t) && !t.Any(c => c >= 0x400 && c < 0x500), "русские буквы в английском: " + t);
        }
        Loc.En = false; foreach (var k in Captions.Keys) { int a = Captions.LinesOf(k).Length; Loc.En = true; Check(a == Captions.LinesOf(k).Length, "разное число реплик: " + k); Loc.En = false; }
        foreach (var t in texts) foreach (var ru in t.EnumerateRunes()) Check(glyphs.Contains(ru.Value), $"нет глифа '{ru}' (U+{ru.Value:X}) в «{t}»"); Check(glyphs.Contains(0xE000), "значок мамалыги в шрифте");
        Check(Feats.All.Length == Enum.GetValues(typeof(Feat)).Length && Feats.All.Length <= 63, "достижения описаны все"); Check(SkinCatalog.All.Length <= 31, "скины помещаются в маску"); for (int i = 1; i < SkinCatalog.All.Length; i++) Check(SkinCatalog.All[i].Price > SkinCatalog.All[i - 1].Price, "цены скинов растут");
        // код озвучивает только существующие ключи
        foreach (var f in Directory.GetFiles(Path.Combine(root, "MamalygaUnity/Assets/Scripts/Game"), "*.cs", SearchOption.AllDirectories)) foreach (Match m in Regex.Matches(File.ReadAllText(f), "Say\\(\"([a-z0-9_]+)\"")) Check(Captions.Has(m.Groups[1].Value), $"нет реплик «{m.Groups[1].Value}» ({Path.GetFileName(f)})");
        foreach (var f in Directory.GetFiles(Path.Combine(root, "MamalygaUnity/Assets/Scripts/Game"), "*.cs", SearchOption.AllDirectories)) foreach (Match m in Regex.Matches(File.ReadAllText(f), "Sfx\\.Play\\(\"([a-z0-9_]+)\"")) Check(File.Exists(Path.Combine(root, $"MamalygaUnity/Assets/Resources/Audio/{m.Groups[1].Value}.ogg")), $"нет звука «{m.Groups[1].Value}» ({Path.GetFileName(f)})");

        // --- плеер
        foreach (var s in Playlist.All) { Check(File.Exists(Path.Combine(root, $"MamalygaUnity/Assets/Resources/Audio/{s.Id}.ogg")), $"нет трека {s.Id}"); Check(s.Bpm >= 60 && s.Bpm <= 180 && s.Author != "" && Playlist.Find(s.Id) == s && Playlist.Valid(s.Id) && !Playlist.FreeBeat(s.Id), $"трек {s.Id} описан"); Check(File.ReadAllText(Path.Combine(root, "Licenses/OpenGameArt-CC0.txt")).Contains("content/" + s.Page), $"лицензия {s.Id} записана"); }
        Check(Playlist.Valid("") && Playlist.Valid("off") && Playlist.Valid("own:content://1") && !Playlist.Valid("own:") && !Playlist.Valid("tr_nope"), "выбор трека проверяется"); Check(Playlist.Clean(null) == "" && Playlist.Clean(" а\nб\uD83D ") == "а б" && Playlist.Clean(new string('ы', 90)).Length == 45 && Playlist.Clean("🎵 ок") == "🎵 ок", "чужие названия чистятся");
        var broken = new SaveData { track = "tr_nope" }; broken.Fix(); Check(broken.track == "", "пропавший трек сбрасывается на радио");

        // --- уровни
        int early = 0, best = 0, rand = 0, worst = 0, total = 0; double lenMin = 1e9, lenMax = 0; var mults = new int[11]; var segs = new Dictionary<string, int>(); double same = 0, sameMax = 0; int pairsN = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            LevelPlan prev = null; for (int level = 1; level <= 150; level++)
            {
                var p = LevelGenerator.Make(level, seed); var q = LevelGenerator.Make(level, seed); total++; string at = $"ур.{level}/{seed}";
                Check(p.Items.Count == q.Items.Count && p.Par == q.Par && p.Length == q.Length && p.Segments.SequenceEqual(q.Segments), "детерминизм");
                Check(p.Items[^1].Kind == ItemKind.Cannon && p.Items.Count(i => i.Kind == ItemKind.Cannon) == 1, "пушка в конце"); Check(p.CoinTotal >= 15, "мало мамалыги");
                float last = 0; foreach (var it in p.Items.Where(i => i.Kind != ItemKind.Coins)) { Check(it.Z >= last - 0.01f, $"порядок {at} {it.Kind}"); last = it.Z; }
                var exits = p.Items.Where(i => i.Kind == ItemKind.Exit).ToList(); Check(exits.Count >= 1, "есть куда свернуть " + at); Check(level == 1 || exits.Select(e => e.Gig).Distinct().Count() == exits.Count, "съезды разные " + at);
                foreach (var a in exits) { Check(a.Z + 45 < p.Length + 1, "дом под пушкой " + at); foreach (var b in exits) if (a != b && a.Side == b.Side) Check(Math.Abs(a.Z - b.Z) > 66, $"дома налезают {at}: {a.Z} {b.Z}"); }
                foreach (var h in p.Items.Where(LevelPlan.IsGap)) Check(!p.Items.Any(i => i != h && i.Kind != ItemKind.Exit && i.Kind != ItemKind.Coins && i.Z > h.Z - 3 && i.Z < h.Z + h.Len + 2), "предмет над разрывом " + at);
                foreach (var it in p.Items.Where(i => i.Kind == ItemKind.Gates)) Check(it.L.Apply(1) >= 1 && it.R.Apply(1) >= 1, "ворота не убивают");
                for (float z = 0; z < p.Length + 20; z += 7) { float s = p.SafeReturn(z); Check(!p.InGap(s, 2) && s >= 4 && s <= p.Length - 10, $"возврат на дорогу {at} z={z}→{s}"); }
                if (prev != null)
                {
                    Check(p.District != prev.District && p.Layout != prev.Layout && p.Law != prev.Law, $"соседи похожи {at}: {p.District}/{p.Layout}/{p.Law}"); if (level > 2) { var A = p.Segments.ToHashSet(); var B = prev.Segments.ToHashSet(); double j = A.Intersect(B).Count() / (double)Math.Max(1, A.Union(B).Count()); same += j; pairsN++; sameMax = Math.Max(sameMax, j); }
                }
                prev = p; foreach (var s in p.Segments) segs[s] = segs.GetValueOrDefault(s) + 1; lenMin = Math.Min(lenMin, p.Length); lenMax = Math.Max(lenMax, p.Length);
                var r = new Rng(level * 100 + seed); int up = (int)((LevelGenerator.ExpectedStart(level) - 5) / 2);
                var bb = Play(p, up, Bot.Best, r); if (!bb.Dead) best++; var aa = Play(p, up, Bot.Random, r); if (!aa.Dead) { rand++; if (level <= 8) early++; } if (!Play(p, up, Bot.Worst, r).Dead) worst++; if (!bb.Dead) mults[Finish.Multiplier(bb.Power, p.Par, 0.9f, 2)]++;
            }
        }
        Console.WriteLine($"Проходимость: внимательный {100.0 * best / total:F0}%, наугад {100.0 * rand / total:F0}% (уровни 1–8: {100.0 * early / 96:F0}%), назло {100.0 * worst / total:F0}%; длина {lenMin:F0}–{lenMax:F0} м; множители внимательного: {string.Join(" ", mults.Skip(1))}");
        Console.WriteLine($"Разнообразие: сегментов {segs.Count} из {LevelGenerator.SegmentKinds}; у соседних уровней в среднем {100 * same / pairsN:F0}% общих сегментов; частоты {string.Join(" ", segs.OrderByDescending(k => k.Value).Select(k => k.Key + ":" + k.Value))}");
        Check(best >= total * 0.98, "внимательный игрок почти всегда доходит"); Check(rand >= total * 0.55 && rand < total, "случайный игрок доходит чаще, чем нет, но не всегда"); Check(worst < best * 0.85, "выбор ворот имеет значение"); Check(segs.Count == LevelGenerator.SegmentKinds, "все сегменты встречаются"); Check(same / pairsN < 0.35, "соседние уровни не похожи");

        // --- строки сравниваем посимвольно: в Unity сравнение «по языку» не видит наши значки (Loc.Mama) и совпадает со всем подряд
        foreach (var f in Directory.GetFiles(Path.Combine(root, "MamalygaUnity/Assets/Scripts"), "*.cs", SearchOption.AllDirectories)) foreach (Match m in Regex.Matches(File.ReadAllText(f), "\\.(StartsWith|EndsWith|IndexOf|LastIndexOf)\\((?!a, )[^()]*\\)")) Check(m.Value.Contains("Ordinal"), $"{Path.GetFileName(f)}: {m.Value} — нужен StringComparison.Ordinal");
        // --- реплик ролика в игре быть не должно
        foreach (var t in GateCatalog.All.SelectMany(g => new[] { g.Title.Ru, g.Say.Ru }).Concat(Captions.Keys.SelectMany(k => Captions.LinesOf(k)))) foreach (var bad in new[] { "куда ты бежишь", "два хороших", "ооой", "решил спрыгнуть", "я пошёл в", "скажи, пожалуйста", "что ты делаешь", "х*йня", "крутизна", "мощнота" }) Check(!t.ToLower().Contains(bad) && t.ToLower() != "зачем?", "реплика из ролика: " + t);
        // --- уровень 1
        var first = LevelGenerator.Make(1, 1); var g1 = first.Items.Where(i => i.Kind == ItemKind.Gates).ToList();
        Check(g1[0].L.Def.Id == "sack" && g1[0].R.Def.Id == "autowin" && g1[1].L.Def.Id == "cool" && g1[1].R.Def.Id == "power", "порядок ворот первого уровня");
        var e1 = first.Items.First(i => i.Kind == ItemKind.Exit); Check(e1.Gig == GigKind.Pvz && e1.Side == -1 && e1.Z < g1[1].Z && e1.Z + e1.Len > g1[1].Z - 12, "съезд в ПВЗ налево прямо перед вторыми воротами");
        Check(first.Items.Where(i => i.Kind == ItemKind.Red).Min(i => i.N) <= 12, "первый красный по силам новичку");

        // --- сила
        var st = new RunState(10); Check(st.HitRed(8) == HitResult.Won && st.Power == 12, "победа даёт четверть"); Check(st.HitRed(20) == HitResult.Hurt && st.Power == 2, "сильный отнимает половину своего"); Check(st.HitRed(9) == HitResult.Dead && st.Power == 0, "ноль — конец");
        st = new RunState(10); st.ApplyGate(GateCatalog.Offer("credit", 10, new Rng(3)), 50); Check(st.Debt > 0 && st.CollectDebt(60) == 0, "кредит не сразу"); int pw = st.Power; int d0 = st.CollectDebt(100); Check(d0 > 0 && st.Power == pw - d0 && st.Power >= 1 && st.CollectDebt(200) == 0, "кредит списан один раз");

        // --- финал и экономика
        Check(Finish.Multiplier(100, 100, 1, 3) >= 6 && Finish.Multiplier(240, 100, 1, 6) == 10 && Finish.Multiplier(1, 100, 0, 0) == 1, "границы множителя"); for (int i = 0; i < 9; i++) Check(Finish.Distance(i + 1.5f) < Finish.Distance(i + 2.5f), "дальность растёт");
        Check(Economy.Payout(40, 5, 0) == 200 && Economy.Payout(40, 5, 5) == 320, "выплата"); foreach (Up u in Enum.GetValues(typeof(Up))) { int c0 = 0; for (int i = 0; i < Math.Min(40, Economy.Max[(int)u]); i++) { int c = Economy.UpgradeCost(u, i); Check(c > c0, "цена растёт " + u); c0 = c; } }

        // --- ПВЗ
        for (int i = 1; i < 400; i++)
        {
            var sh = new PvzShift(i, new Rng(i)); foreach (var o in sh.Orders) { Check(o.Boxes.Distinct().Count() == 3 && o.Boxes[o.Right] == o.Number, "номера коробок"); Check(o.Boxes.All(x => x >= 10 && x <= 99), $"двузначные номера {string.Join(",", o.Boxes)}"); }
            int left = sh.Orders.Count; Check(!sh.Give((sh.Current.Right + 1) % 3) && sh.Mistakes == 1 && sh.Index == 0, "чужую коробку не отдать"); while (!sh.Done) Check(sh.Give(sh.Current.Right), "выдача"); Check(sh.Index == left, "смена закончена");
        }
        Check(PvzShift.Scan(0.1f, out var pf) && pf && PvzShift.Scan(0.9f, out pf) && !pf && !PvzShift.Scan(1.6f, out pf), "сканер");

        // --- микрозадания выполнимы и проваливаемы
        foreach (MissionKind k in Enum.GetValues(typeof(MissionKind)))
        {
            var m = Mission.Make(k); float t = 0; int i = 0; while (m.State == MissionState.Active && t < 10) { t += 1 / 60f; i++; float x = k == MissionKind.HugLeft ? -0.8f : k == MissionKind.Middle ? 0 : k == MissionKind.Shuttle ? (i / 40 % 2 == 0 ? 0.8f : -0.8f) : 0.8f; m.Tick(1 / 60f, x, k == MissionKind.Wiggle ? (i / 12 % 2 == 0 ? 0.02f : -0.02f) : 0, k != MissionKind.Diet && i % 40 == 0 ? 1 : 0, i % 60 == 0 ? 1 : 0, k == MissionKind.Stop && t > 1 ? 0 : 9); }
            Check(m.State == MissionState.Done, "задание выполнимо: " + k); m = Mission.Make(k); for (i = 0; i < 700; i++) m.Tick(1 / 60f, k == MissionKind.Middle ? 0.8f : 0, k == MissionKind.Freeze ? 0.1f : 0, k == MissionKind.Diet && i % 40 == 0 ? 1 : 0); Check(m.State == MissionState.Failed, "задание можно провалить: " + k);
        }
        // --- плюшки: подарки, дела дня, посылки, должности, рекорды
        {
            var s = new SaveData { seed = 5 }; s.Fix(); int day = Gifts.Day(new DateTime(2026, 12, 30)); int c0 = s.coins; for (int i = 0; i < 14; i++) { Check(Gifts.Ready(s, day + i * 2) && Gifts.Take(s, day + i * 2) == i % 7, "подарок по кругу, пропуск дня ничего не отнимает"); Check(Gifts.Take(s, day + i * 2) == -1, "второй раз за день — нет"); } Check(s.coins > c0 && s.parcels == 12, $"подарки дают мамалыгу и посылки: {s.parcels}");
            { var late = new SaveData { level = 3, seed = 5 }; Tasks.Roll(late, 50); for (int i = 0; i < Tasks.Count; i++) late.taskProg[i] = late.taskGoal[i]; int had = late.coins, box = late.parcels, due = 0; for (int i = 0; i < Tasks.Count; i++) due += Tasks.Pay(late, i); Tasks.Roll(late, 51); Check(late.coins == had + due && late.parcels == box + 1 && !late.taskBonus && Tasks.Waiting(late) == 0, "сделал, но не забрал — на следующий день заплатили сами"); Tasks.Roll(late, 52); Check(late.coins == had + due, "за несделанное не платят"); }
            var kinds = new HashSet<int>(); for (int d = 0; d < 200; d++) { var was = (int[])s.taskKind.Clone(); Check(Tasks.Roll(s, day + d) && !Tasks.Roll(s, day + d), "новые дела раз в день"); for (int i = 0; i < Tasks.Count; i++) { kinds.Add(s.taskKind[i]); Check(d == 0 || was[i] != s.taskKind[i], "дело не повторяется на следующий день"); Check(!Tasks.Claim(s, i), "не сделал — не заберёшь"); int hit = Tasks.Add(s, (TaskKind)s.taskKind[i], 9999); Check(hit == i && Tasks.Done(s, i), "дело засчитано"); Check(!Tasks.Bonus(s), "бонус только за все три"); Check(Tasks.Claim(s, i) && !Tasks.Claim(s, i), "награда один раз"); foreach (bool en in new[] { false, true }) { Loc.En = en; Check(Tasks.Text((TaskKind)s.taskKind[i], 5).Contains("5"), "число в тексте дела"); } Loc.En = false; } int q = s.parcels; Check(Tasks.Bonus(s) && !Tasks.Bonus(s) && s.parcels == q + 1, "посылка за все три дела"); } Check(kinds.Count == Enum.GetValues(typeof(TaskKind)).Length, "все виды дел встречаются");
            Check(Fridge.All.Length == 30 && Fridge.All.Length == Fridge.Sets.Length * Fridge.PerSet && Fridge.All.Select(m => m.Model).Distinct().Count() == 30, "тридцать разных магнитов"); int sum = 0; for (int t = 0; t < 40; t++) { var o = new SaveData { parcels = 400 }; var r = new Rng(t); int cnt = 0, shelves = 0; while (Fridge.Have(o) < 30) { var z = Parcels.Open(o, r); Check(z.Magnet >= 0 && z.Coins > 0, "в посылке что-то есть"); if (z.Shelf) shelves++; cnt++; } Check(shelves == 5 && Math.Abs(Fridge.Bonus(o) - 1.5f) < 1e-4f, "пять полок — пять бонусов"); sum += cnt; } Check(sum / 40 < 60, $"коллекция собирается: {sum / 40} посылок"); Check(Parcels.Open(new SaveData(), new Rng(1)).Magnet == -1, "нет посылки — нечего открывать");
            var u = new SaveData(); int ups = 0; for (int i = 0; i < 60; i++) ups += Ranks.Add(u, 12); Check(ups == Ranks.Of(u.xp) && u.parcels == ups && ups >= 5, $"должность растёт: {ups}"); Check(Ranks.Progress(u.xp) >= 0 && Ranks.Progress(u.xp) < 1 && Ranks.Name(40).Length > 3, "полоса должности"); Check(Records.Put(u, GigKind.Crane, 5, out bool f1) && f1 && !Records.Put(u, GigKind.Crane, 5, out _) && Records.Put(u, GigKind.Crane, 7, out f1) && !f1 && u.best[(int)GigKind.Crane] == 7, "рекорд растёт"); foreach (var g in Records.Shown) Check(Records.Format(g, 0) == "—" && Records.Format(g, 50) != "", "рекорд читается");
            for (int i = 16; i < 24; i++) { u.Learn(i); u.Learn(i); Check(u.Learned(i) == 2 && u.Learned(i - 16) == 0, "подсказки второй половины отдельно"); }
        }
        // --- места: в первом круге все, соседние уровни не повторяют друг друга
        for (int sd = 1; sd < 40; sd++) { var all = Enumerable.Range(0, LevelGenerator.Places * 6).Select(i => LevelGenerator.Place(sd, i)).ToList(); for (int c = 0; c < 6; c++) Check(all.Skip(c * LevelGenerator.Places).Take(LevelGenerator.Places).Distinct().Count() == LevelGenerator.Places, "в круге все места"); for (int i = 3; i < all.Count; i++) Check(all[i] != all[i - 1] && all[i] != all[i - 2] && all[i] != all[i - 3], $"место не повторяется рядом: {sd}/{i} {all[i]}"); }
        for (int l = 1; l <= 40; l++) Check(LevelGenerator.Make(l, 7 + l).Items.Any(i => i.Kind == ItemKind.Chief) == (l % LevelGenerator.ChiefEvery == 0), "начальник каждый пятый уровень");
        // --- субтитры не повторяются подряд
        var cap = new Captions(new Rng(5)); foreach (var k in Captions.Keys) { var a = Captions.LinesOf(k); var seen = new HashSet<string>(); for (int i = 0; i < a.Length; i++) seen.Add(cap.Pick(k)); Check(seen.Count == a.Length, "круг без повторов: " + k); }

        // --- сохранение: резервная копия, старая версия, подсказки, достижения
        string dir = Path.Combine(Path.GetTempPath(), "mama_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string path = Path.Combine(dir, "s.json");
        var sv = new SaveService(path, new Json()); sv.Data.coins = 777; sv.Data.level = 9; sv.Save(); sv.Data.coins = 900; sv.Save(); File.WriteAllText(path, "{битый"); var back = new SaveService(path, new Json()); Check(back.Data.coins == 777 && back.Data.level == 9, "битый файл → резервная копия");
        File.WriteAllText(path, "{\"version\":2,\"coins\":50,\"level\":4,\"powerLvl\":3,\"skin\":2,\"skinsOwned\":7,\"lang\":\"xx\"}"); var old = new SaveService(path, new Json()).Data; Check(old.coins == 50 && old.level == 4 && old.powerLvl == 3 && old.skin == 2 && old.lang == "" && old.version == 4 && old.best.Length == LevelGenerator.Places && old.magnets.Length == Fridge.All.Length && old.taskKind.Length == Tasks.Count, "сохранение прошлой версии читается"); Directory.Delete(dir, true);
        var data = new SaveData(); for (int i = 0; i < 5; i++) { data.Learn(2); data.Learn(5); } Check(data.Learned(2) == 3 && data.Learned(5) == 3 && data.Learned(3) == 0, "счётчики подсказок не мешают друг другу"); data.feats |= 1L << (int)Feat.Statue; Check(data.Has(Feat.Statue) && !data.Has(Feat.Step) && data.FeatCount == 1, "достижения");

        Console.WriteLine($"Проверок: {_ok + _bad}, ошибок: {_bad}"); return _bad == 0 ? 0 : 1;
    }
}
