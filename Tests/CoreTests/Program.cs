using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Mamalyga.Core;

static class Program
{
    static int _fail, _pass;
    static void Check(bool ok, string what) { if (ok) _pass++; else { _fail++; Console.WriteLine("FAIL: " + what); } }

    sealed class JsonSer : ISaveSerializer
    {
        static readonly JsonSerializerOptions O = new JsonSerializerOptions { IncludeFields = true };
        public string ToJson(SaveData d) => JsonSerializer.Serialize(d, O);
        public SaveData FromJson(string j) => JsonSerializer.Deserialize<SaveData>(j, O);
    }

    static int Main()
    {
        Catalogs();
        Gates();
        Layouts();
        Jokes();
        Final();
        EconomyTests();
        Shop();
        Console.WriteLine($"PASS {_pass}  FAIL {_fail}");
        return _fail == 0 ? 0 : 1;
    }

    static void Catalogs()
    {
        var chars = CharacterCatalog.All;
        Check(chars.Count >= 60, "characters >= 60: " + chars.Count);
        Check(chars.Select(c => c.Archetype).Distinct().Count() == chars.Count, "archetypes unique");
        var dupSil = chars.GroupBy(c => c.SilhouetteKey).Where(g => g.Count() > 1).Select(g => g.Key + ":" + string.Join(",", g.Select(c => c.Id))).ToList();
        Check(dupSil.Count == 0, "silhouettes unique: " + string.Join(" ; ", dupSil));
        Check(GateThemes.All.Count >= 40, "themes >= 40: " + GateThemes.All.Count);
        Check(GateThemes.All.Select(t => t.Id).Distinct().Count() == GateThemes.All.Count, "theme ids unique");
        foreach (var t in GateThemes.All)
        {
            Check(t.Pool.Length >= 2, "theme pool >=2 " + t.Id);
            foreach (var id in t.Pool) Check(CharacterCatalog.Get(id) != null, "pool char exists " + t.Id + "/" + id);
        }
        var unusedChars = chars.Where(c => !GateThemes.All.Any(t => t.Pool.Contains(c.Id))).Select(c => c.Id).ToList();
        Console.WriteLine("Персонажи без темы (только как шутки/скины): " + string.Join(", ", unusedChars));
        Check(SkinCatalog.All.Count >= 13, "skins");
        Check(JokeCatalog.All.Count >= 30, "jokes >= 30: " + JokeCatalog.All.Count);
    }

    static void Gates()
    {
        var save = new SaveData();
        var rng = new Rng(12345);
        int gatesShown = 0, noGate = 0, maxTrail = 0;
        var pairHistory = new List<string>();
        var firstHist = new List<(int round, string a, string b)>();
        var skins = SkinCatalog.All.ToList();
        var ser = new JsonSer();
        for (int round = 1; round <= 400; round++)
        {
            save = ser.FromJson(ser.ToJson(save)); // каждый раунд — как после перезапуска приложения
            save.roundCounter = round;
            var skin = skins[round % skins.Count];
            var run = new RunState("r" + round, round, (ulong)round, skin.Archetype);
            for (int g = 0; g < 5; g++)
            {
                var comp = new GateComposer(save, rng);
                var excluded = run.ExcludedArchetypes();
                var lastThree = save.recentPairThemes.ToList();
                var last60 = save.recentPairKeys.ToList();
                var pair = comp.Compose(g == 0, excluded, run.ThemesShown, 3);
                if (pair == null) { noGate++; continue; }
                gatesShown++;
                Check(GateComposer.Validate(pair, excluded), "validate");
                Check(!last60.Contains(pair.Key), "pair not in last 60");
                Check(!lastThree.Contains(pair.Left.ThemeId) && !lastThree.Contains(pair.Right.ThemeId), "themes not in last 3 pairs");
                if (g == 0)
                {
                    var banned = firstHist.Where(f => f.round >= round - 10).SelectMany(f => new[] { f.a, f.b }).ToHashSet();
                    Check(!banned.Contains(pair.Left.ThemeId) && !banned.Contains(pair.Right.ThemeId), "first gate not in last 10 rounds' first gates (round " + round + ")");
                    firstHist.Add((round, pair.Left.ThemeId, pair.Right.ThemeId));
                }
                Check(pair.Left.Members.Count >= 1 && pair.Left.Members.Count <= 3 && pair.Right.Members.Count >= 1 && pair.Right.Members.Count <= 3, "1..3 members");
                Check(pair.Left.Label.StartsWith("+" + pair.Left.Members.Count + " "), "label count matches");
                comp.RecordShown(pair, g == 0);
                run.ThemesShown.Add(pair.Left.ThemeId); run.ThemesShown.Add(pair.Right.ThemeId);
                bool greedy = round % 3 == 0; // каждый третий раунд — собираем максимально длинный шлейф
                if (greedy || rng.Chance(0.85f))
                {
                    bool left = greedy ? pair.Left.Members.Count >= pair.Right.Members.Count : rng.Chance(0.5f);
                    int before = run.Trail.Count;
                    var joined = run.JoinGate(pair, left);
                    Check(joined.Count == (left ? pair.Left : pair.Right).Members.Count, "promised count joined");
                    var again = run.JoinGate(pair, !left);
                    Check(again.Count == 0 && run.Trail.Count == before + joined.Count, "second pass does not double");
                }
            }
            var arch = run.Trail.Select(id => CharacterCatalog.Get(id).Archetype).ToList();
            Check(arch.Distinct().Count() == arch.Count, "trail unique round " + round);
            Check(!arch.Contains(skin.Archetype), "hero skin excluded from trail");
            var sil = run.Trail.Select(id => CharacterCatalog.Get(id).SilhouetteKey).ToList();
            Check(sil.Distinct().Count() == sil.Count, "trail silhouettes unique");
            maxTrail = Math.Max(maxTrail, run.Trail.Count);
        }
        Console.WriteLine($"Ворота: показано {gatesShown}, участков без ворот {noGate}, макс. шлейф {maxTrail}");
        Check(noGate < gatesShown / 10, "gate-free sections are rare");
    }

    static void Layouts()
    {
        var save = new SaveData(); var rng = new Rng(77);
        int totalPickups = 0; int n = 60;
        for (int i = 0; i < n; i++)
        {
            var id = LayoutPlanner.PickStartLayout(save, rng);
            Check(!save.recentLayouts.Contains(id), "layout not in last 5");
            SaveData.PushCapped(save.recentLayouts, id, SaveData.LayoutMemory);
            var plan = LayoutPlanner.Build(id, new Rng((ulong)(i + 1)));
            Check(plan.Length > 400 && plan.Length < 520, "length 60-100 s at 6 m/s: " + plan.Length);
            Check(plan.Gaps.Count >= 1, "has hang ledge");
            Check(plan.Branches.Count >= 3, "branches >= 3");
            Check(plan.Branches.Select(b => b.kind).Distinct().Count() == plan.Branches.Count, "branches distinct");
            Check(plan.Ramps.Count(r => r.tag == "branch_exit") == plan.Branches.Count && plan.Ramps.Count(r => r.tag == "branch_back") == plan.Branches.Count, "each branch has exit and way back");
            // с земли всегда есть пандус вперёд не дальше ~90 м
            var rampDs = plan.Ramps.Select(r => plan.Project(r.high, out _)).OrderBy(x => x).ToList();
            float prev = 0; float maxGap = 0; foreach (var rd in rampDs) { maxGap = Math.Max(maxGap, rd - prev); prev = rd; }
            maxGap = Math.Max(maxGap, plan.Length - prev);
            Check(maxGap < 95f, "ramp spacing from ground < 95 m: " + maxGap);
            Check(plan.Gates.Count >= 4, "gates >= 4");
            totalPickups += plan.Pickups.Count;
        }
        Console.WriteLine("Средняя мамалыга на основной трассе: " + totalPickups / n);
        Check(totalPickups / n >= 60, "main path earning noticeable");
        int perRound = totalPickups / n;
        var first = SkinCatalog.All.Where(s => s.Price > 0).Min(s => s.Price);
        Check(first <= perRound * 2, "first skin affordable in 1-2 plain rounds (x1): price " + first + ", per round " + perRound);
    }

    static void Jokes()
    {
        var save = new SaveData(); var rng = new Rng(9);
        for (int r = 0; r < 50; r++)
        {
            var plan = LayoutPlanner.Build("receipt_straight", new Rng((ulong)(r + 100)));
            var recent = save.recentJokes.ToList();
            JokeDirector.Fill(plan, save, rng, r % 5 == 0);
            var ids = plan.Jokes.Select(j => j.jokeId).ToList();
            Check(ids.Distinct().Count() == ids.Count, "no standalone joke repeat in a run");
            Check(!ids.Any(recent.Contains), "last 6 seen jokes excluded");
            Check(ids.Count >= 8, "enough jokes: " + ids.Count);
            var run = new RunState("j" + r, r, 1, "blue_man");
            foreach (var id in ids.Take(10)) JokeDirector.RecordSeen(save, run, id);
        }
    }

    static void Final()
    {
        var rng = new Rng(4242); int ok = 0; float maxP = 0;
        for (int i = 0; i < 120; i++)
        {
            var m = Mountain.GenerateVerified(rng, out var sol);
            Check(sol.Count == 4, "all four zones reachable with full flip");
            foreach (var kv in sol)
            {
                var o = ShotVerifier.Simulate(m, kv.Value.angleDeg, kv.Value.power01, kv.Value.releaseAtDeg);
                Check(FinalScoring.Multiplier(o) == kv.Key + 1, "solution gives x" + (kv.Key + 1));
            }
            if (m.Id != "safe") ok++;
            maxP = Math.Max(maxP, sol[4].power01);
        }
        Console.WriteLine("Случайных гор прошло проверку с первой серии попыток: " + ok + "/120, макс. сила для вершины " + maxP);
        var safe = new Rng(1);
        // все пять исходов
        var mv = Mountain.GenerateVerified(new Rng(5), out var s5);
        var miss = ShotVerifier.Simulate(mv, 20f, 0f, 300f);
        Check(FinalScoring.Multiplier(miss) == 1, "miss -> x1");
        Console.WriteLine("Промах: " + FinalScoring.Explain(miss, mv));
        // вершина без сальто
        var top = s5[4];
        var f = new Flight(mv, top.angleDeg, top.power01); Flight.Outcome noFlip = null;
        for (int i = 0; i < 3000 && noFlip == null; i++) noFlip = f.Step(false, 0);
        Check(noFlip.result == Flight.Result.Landed && noFlip.terrace.zone == 4 && FinalScoring.Multiplier(noFlip) == 1, "summit without flip -> x1");
        Console.WriteLine("Вершина без сальто: " + FinalScoring.Explain(noFlip, mv));
        // два сальто с промахом: держим группировку долго и стреляем слабо
        var two = ShotVerifier.Simulate(mv, 70f, 0.15f, 900f);
        Check(two.rotation >= 720f && FinalScoring.Multiplier(two) == 1, "two flips with miss -> x1 (rot " + (int)two.rotation + ", " + two.result + ")");
        Console.WriteLine("Два сальто с промахом: " + FinalScoring.Explain(two, mv));
        // Сценарий «обойти все ворота и взять ×5 в одиночку»: шлейф пуст, в Flight нет входа для шлейфа/скина.
        var solo = new RunState("solo", 1, 1, "blue_man");
        for (int i = 0; i < 84; i++) solo.Award("m" + i, 1);
        var topShot = ShotVerifier.Simulate(mv, s5[4].angleDeg, s5[4].power01, s5[4].releaseAtDeg);
        Check(solo.Trail.Count == 0 && FinalScoring.Multiplier(topShot) == 5 && solo.Collected * FinalScoring.Multiplier(topShot) == 420, "solo x5 with empty trail = 420");
        for (int z = 1; z <= 4; z++) Console.WriteLine("  зона " + z + ": угол " + s5[z].angleDeg + "°, сила " + (int)(s5[z].power01 * 100) + "%, раскрыться на " + s5[z].releaseAtDeg + "° → " + FinalScoring.Explain(ShotVerifier.Simulate(mv, s5[z].angleDeg, s5[z].power01, s5[z].releaseAtDeg), mv));
        // не раскрылся
        var tucked = ShotVerifier.Simulate(mv, s5[2].angleDeg, s5[2].power01, 99999f);
        Check(FinalScoring.Multiplier(tucked) == 1, "landing tucked -> x1");
        Console.WriteLine("В группировке: " + FinalScoring.Explain(tucked, mv));
        // скин/шлейф не влияют на полёт: в Flight нет таких входов — проверяем детерминизм
        var a = ShotVerifier.Simulate(mv, 45, 0.6f, 270); var b = ShotVerifier.Simulate(mv, 45, 0.6f, 270);
        Check(a.x == b.x && a.rotation == b.rotation, "deterministic flight");
    }

    static void EconomyTests()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mamalyga_test_" + Guid.NewGuid());
        var path = Path.Combine(dir, "save.json");
        var svc = new SaveService(path, new JsonSer());
        svc.Data.wallet = 300;
        var run = new RunState("round-1", 1, 1, "blue_man");
        for (int i = 0; i < 84; i++) Check(run.Award("m" + i, 1), "award");
        Check(!run.Award("m5", 1), "same pickup twice pays once");
        Check(run.Collected == 84, "collected 84");
        var r = Economy.Commit(svc, run, 5);
        Check(r.payout == 420 && svc.Data.wallet == 720, "84 x5 = 420, wallet 300 -> 720 (got " + r.payout + "/" + svc.Data.wallet + ")");
        var r2 = Economy.Commit(svc, run, 5);
        Check(r2.alreadyCommitted && svc.Data.wallet == 720, "second commit ignored");
        // «закрыли приложение на экране итогов»: перезагрузка и повторная попытка
        var svc2 = new SaveService(path, new JsonSer());
        Check(svc2.Data.wallet == 720, "persisted wallet");
        var r3 = Economy.Commit(svc2, run, 5);
        Check(r3.alreadyCommitted && svc2.Data.wallet == 720, "after restart still exactly once");
        // испорченный основной файл -> берём .bak
        File.WriteAllText(path, "{broken");
        var svc3 = new SaveService(path, new JsonSer());
        Check(svc3.Data.wallet >= 300, "fallback to backup on corrupted save");
        // мульт не трогает старые накопления
        var run2 = new RunState("round-2", 2, 2, "blue_man"); run2.Award("x", 10);
        int before = svc2.Data.wallet; Economy.Commit(svc2, run2, 3);
        Check(svc2.Data.wallet == before + 30, "multiplier applies only to this round");
        // скины
        svc2.Data.wallet = 100;
        Check(Economy.TryBuySkin(svc2, "instruction_man", out _) && svc2.Data.wallet == 10 && svc2.Data.equippedSkin == "instruction_man", "buy & equip skin");
        Check(!Economy.TryBuySkin(svc2, "pullup_judge", out _), "cannot buy expensive skin");
        Directory.Delete(dir, true);
    }

    static void Shop()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mamalyga_shop_" + Guid.NewGuid());
        var svc = new SaveService(Path.Combine(dir, "s.json"), new JsonSer());
        svc.Data.wallet = 50;
        var store = new TestStorefront(() => svc.Data.purchasedLots);
        Check(store.IsTest, "test storefront flagged");
        foreach (var lot in WasteShop.Lots)
        {
            var o = WasteShop.OfferFor(svc.Data, store, lot.Id, out var price);
            Check(o == WasteShop.Offer.Buy && price.Contains("тест"), "offer shows store price " + lot.Id);
            store.Purchase(lot.Id, (ok, msg) => { if (ok) WasteShop.Grant(svc, lot.Id); });
            Check(WasteShop.OfferFor(svc.Data, store, lot.Id, out _) == WasteShop.Offer.Owned, "one-time purchase " + lot.Id);
        }
        Check(svc.Data.wallet == 50 && svc.Data.ownedSkins.Count == 1, "paid jokes give no mamalyga/skins");
        WasteShop.Toggle(svc, "second_boom");
        Check(!WasteShop.EffectOn(svc.Data, "second_boom"), "effect can be disabled");
        // цена выше 9 центов -> бесплатная шутка, а не подорожание
        var exp = new ExpensiveStore();
        var d2 = new SaveData();
        Check(WasteShop.OfferFor(d2, exp, "vip_air", out var t1) == WasteShop.Offer.FreeJoke, "price > 9c -> free joke: " + t1);
        Check(WasteShop.OfferFor(d2, exp, "gold_pea", out var t2) == WasteShop.Offer.FreeJoke, "unavailable in region -> free joke: " + t2);
        Check(WasteShop.OfferFor(d2, null, "gold_pea", out _) == WasteShop.Offer.Disabled, "no store -> disabled");
        Directory.Delete(dir, true);
    }

    sealed class ExpensiveStore : IStorefront
    {
        public bool IsTest => false;
        public IReadOnlyList<StoreProduct> Products => new List<StoreProduct> { new StoreProduct { id = "vip_air", available = true, priceMicros = 490000, currency = "USD", localizedPrice = "$0.49" } };
        public void Purchase(string id, Action<bool, string> done) => done(false, "");
        public void Restore(Action<IEnumerable<string>> done) => done(new string[0]);
    }
}
