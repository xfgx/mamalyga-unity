using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    /// <summary>Ежедневные подарки: семь по кругу. Пропустил день — ничего не сгорает, круг просто ждёт.</summary>
    public static class Gifts
    {
        public struct Gift { public int Coins, Parcels; }
        public static readonly Gift[] All = { new Gift { Coins = 60 }, new Gift { Parcels = 1 }, new Gift { Coins = 120 }, new Gift { Coins = 40, Parcels = 1 }, new Gift { Coins = 220 }, new Gift { Parcels = 2 }, new Gift { Coins = 400, Parcels = 2 } };
        /// <summary>Номер дня по местному календарю.</summary>
        public static int Day(DateTime local) => (int)(local.Date - new DateTime(2020, 1, 1)).TotalDays;
        public static bool Ready(SaveData s, int day) => s.giftDay != day;
        public static int Coins(SaveData s, int i) => Goodies.Scale(s, All[i].Coins);
        /// <summary>Забрать сегодняшний; −1 — уже забран.</summary>
        public static int Take(SaveData s, int day) { if (!Ready(s, day)) return -1; int i = s.giftStep % All.Length; s.giftDay = day; s.giftStep = (i + 1) % All.Length; s.coins += Coins(s, i); s.parcels += All[i].Parcels; return i; }
    }

    public enum TaskKind { Coins, Knock, Jumps, Missions, Beats, Rush, Levels, Places, Stand, Poke, Records, Flips }
    /// <summary>Три дела на сегодня: одно на бегу, одно по местам и одно совсем бессмысленное.</summary>
    public static class Tasks
    {
        static readonly (TaskKind k, int lo, int hi, int pay)[][] Pools =
        {
            new[] { (TaskKind.Coins, 80, 140, 70), (TaskKind.Knock, 12, 22, 70), (TaskKind.Missions, 2, 4, 80), (TaskKind.Beats, 8, 16, 70), (TaskKind.Rush, 1, 3, 80) },
            new[] { (TaskKind.Levels, 2, 4, 90), (TaskKind.Places, 2, 4, 90), (TaskKind.Records, 1, 2, 90) },
            new[] { (TaskKind.Stand, 8, 13, 50), (TaskKind.Poke, 5, 9, 40), (TaskKind.Jumps, 15, 26, 50), (TaskKind.Flips, 5, 10, 50) },
        };
        public const int Count = 3;
        /// <summary>Новый день — новые дела. Вчерашние забыты, но за сделанное платят в любом случае.</summary>
        public static bool Roll(SaveData s, int day)
        {
            if (s.taskDay == day) return false; for (int i = 0; i < Count; i++) Claim(s, i); /* сделал, но не забрал — выплатим сами */ Bonus(s); s.taskDay = day; s.taskBonus = false; for (int i = 0; i < Count; i++) { var r = new Rng(s.seed * 7 + day * 31 + i * 977); int k = r.Int(0, Pools[i].Length); for (int a = 0; a < 6 && (int)Pools[i][k].k == s.taskKind[i]; a++) k = r.Int(0, Pools[i].Length); var p = Pools[i][k]; s.taskKind[i] = (int)p.k; s.taskGoal[i] = r.Int(p.lo, p.hi + 1); s.taskProg[i] = 0; s.taskPaid[i] = 0; } return true;
        }
        public static int Pay(SaveData s, int i) { foreach (var p in Pools[i]) if ((int)p.k == s.taskKind[i]) return Goodies.Scale(s, p.pay); return Goodies.Scale(s, 50); }
        public static bool Done(SaveData s, int i) => s.taskGoal[i] > 0 && s.taskProg[i] >= s.taskGoal[i];
        /// <summary>Засчитать дело. Возвращает номер задания, которое только что выполнено, или −1.</summary>
        public static int Add(SaveData s, TaskKind k, int n) { for (int i = 0; i < Count; i++) if (s.taskKind[i] == (int)k && s.taskGoal[i] > 0 && s.taskProg[i] < s.taskGoal[i]) { s.taskProg[i] = Math.Min(s.taskGoal[i], s.taskProg[i] + n); return s.taskProg[i] >= s.taskGoal[i] ? i : -1; } return -1; }
        public static bool Claim(SaveData s, int i) { if (!Done(s, i) || s.taskPaid[i] != 0) return false; s.taskPaid[i] = 1; s.coins += Pay(s, i); return true; }
        /// <summary>Все три закрыты — сверху посылка.</summary>
        public static bool Bonus(SaveData s) { if (s.taskBonus) return false; for (int i = 0; i < Count; i++) if (s.taskPaid[i] == 0) return false; s.taskBonus = true; s.parcels++; return true; }
        public static int Waiting(SaveData s) { int n = 0; for (int i = 0; i < Count; i++) if (Done(s, i) && s.taskPaid[i] == 0) n++; return n; }
        static string F(string s, int n) => s.Replace("#", n.ToString());
        public static string Text(TaskKind k, int n)
        {
            switch (k)
            {
                case TaskKind.Coins: return F(Loc.T("собери мамалыгу: #", "collect mamalyga: #"), n); case TaskKind.Knock: return F(Loc.T("обслужи красных силой: #", "serve red guys by force: #"), n); case TaskKind.Jumps: return F(Loc.T("подпрыгни: #", "jump: #"), n); case TaskKind.Missions: return F(Loc.T("задания на бегу: #", "mid-run orders: #"), n);
                case TaskKind.Beats: return F(Loc.T("попади в такт: #", "hit the beat: #"), n); case TaskKind.Rush: return F(Loc.T("впади в раж: #", "go into a rush: #"), n); case TaskKind.Levels: return F(Loc.T("добеги до пушки: #", "reach the cannon: #"), n); case TaskKind.Places: return F(Loc.T("загляни в места: #", "visit places: #"), n);
                case TaskKind.Stand: return F(Loc.T("постой без дела, секунд: #", "stand around, seconds: #"), n); case TaskKind.Poke: return F(Loc.T("потыкай героя в меню: #", "poke the hero in the menu: #"), n); case TaskKind.Records: return F(Loc.T("побей свои рекорды: #", "beat your records: #"), n); default: return F(Loc.T("сделай сальто: #", "do flips: #"), n);
            }
        }
        public static string Icon(TaskKind k) => k == TaskKind.Coins ? Loc.Mama : k == TaskKind.Knock ? "💪" : k == TaskKind.Jumps ? "🦘" : k == TaskKind.Missions ? "📋" : k == TaskKind.Beats ? "🪩" : k == TaskKind.Rush ? "🔥" : k == TaskKind.Levels ? "🏁" : k == TaskKind.Places ? "🗺" : k == TaskKind.Stand ? "🗿" : k == TaskKind.Poke ? "👆" : k == TaskKind.Records ? "🏅" : "🌀";
    }

    /// <summary>Магнитик на холодильник.</summary>
    public sealed class MagnetDef { public string Model; public Tx Name, About; public int Set; public bool Rare; public string Icon; }
    /// <summary>Коллекция: пять полок по шесть магнитов. Полка собрана — к выплате навсегда +10 %.</summary>
    public static class Fridge
    {
        public const int PerSet = 6; public const float SetBonus = 0.10f; public static readonly Tx[] Sets = { new Tx("Двор", "The Yard"), new Tx("Деревня", "The Village"), new Tx("Доставка", "Delivery"), new Tx("Праздник", "The Party"), new Tx("Космос", "Space") };
        static readonly List<MagnetDef> L = new List<MagnetDef>(); static void M(string model, string ru, string en, string aRu, string aEn) { int i = L.Count; L.Add(new MagnetDef { Model = model, Name = new Tx(ru, en), About = new Tx(aRu, aEn), Set = i / PerSet, Rare = i % PerSet == PerSet - 1, Icon = ((char)(0xE010 + i)).ToString() }); }
        public static readonly MagnetDef[] All;
        static Fridge()
        {
            M("bench", "Скамейка", "Bench", "видела больше, чем ты", "has seen more than you"); M("bin", "Урна", "Trash Bin", "все промахиваются", "everyone misses"); M("dog", "Шарик", "Rex", "лает на посылки", "barks at parcels"); M("playground", "Горка", "The Slide", "ты уже не влезешь", "you no longer fit"); M("pigeon", "Голубь", "Pigeon", "следит за двором", "watches the yard"); M("booth", "Будка", "The Booth", "не влезай. убьёт", "do not enter. it buzzes");
            M("sunflower", "Подсолнух", "Sunflower", "семечки ещё сырые", "the seeds aren't ready"); M("well", "Колодец", "The Well", "туда упал телефон", "someone's phone is in there"); M("haystack", "Стог", "Haystack", "иголку не нашли", "still no needle"); M("pig", "Боря", "Boris", "он не хрюкает. он думает", "he's not oinking. he's thinking"); M("izba_log", "Изба", "Log House", "Wi-Fi только на крыше", "Wi-Fi on the roof only"); M("cow", "Зорька", "Daisy", "директор деревни", "runs the village");
            M("parcel_a", "Посылка", "A Parcel", "внутри другая посылка", "there's a parcel inside"); M("scooter", "Самокат", "Scooter", "припаркован поперёк", "parked sideways"); M("crate", "Ящик", "Crate", "хрупкое. уже нет", "fragile. not anymore"); M("van", "Фургон", "The Van", "едет к вам третий день", "arriving for three days now"); M("bus", "Автобус", "The Bus", "он всё-таки приехал", "it did come after all"); M("pvz", "ПВЗ", "Pickup Point", "открыт, но закрыт", "open, but closed");
            M("lollipop", "Леденец", "Lollipop", "со вкусом кукурузы", "corn flavoured"); M("popcorn_cart", "Попкорн", "Popcorn", "кукуруза на удалёнке", "corn working remotely"); M("balloon", "Шарик", "Balloon", "другой Шарик", "not the dog"); M("teacups", "Чашки", "Teacups", "крутятся. тошнит", "they spin. you feel it"); M("jumping_house", "Дом-прыгун", "Hopping House", "вышел за хлебом", "went out for bread"); M("circus_tent", "Цирк", "The Circus", "уехал. клоуны остались", "left town. the clowns stayed");
            M("solar_panel", "Панель", "Solar Panel", "загорает на работе", "gets paid to sunbathe"); M("moon_dome", "Купол", "Moon Dome", "ипотека на 400 лет", "a 400-year mortgage"); M("glow_mushroom", "Гриб", "Glow Shroom", "светится. не ешь", "it glows. don't eat it"); M("ring_planet", "Планета", "Ringed Planet", "замужем", "she's married"); M("ufo", "НЛО", "The UFO", "корову не вернули", "never gave the cow back"); M("rocket", "Ракета", "The Rocket", "летает на квасе", "runs on kvass"); All = L.ToArray();
        }
        public static bool Full(SaveData s, int set) { for (int i = 0; i < PerSet; i++) if (s.magnets[set * PerSet + i] == 0) return false; return true; }
        public static int FullSets(SaveData s) { int n = 0; for (int i = 0; i < Sets.Length; i++) if (Full(s, i)) n++; return n; }
        public static int Have(SaveData s) { int n = 0; foreach (int c in s.magnets) if (c > 0) n++; return n; } public static float Bonus(SaveData s) => 1 + SetBonus * FullSets(s);
    }

    /// <summary>Посылка-сюрприз: всегда магнит. Повтор превращается в мамалыгу, а после двух повторов подряд точно придёт новый.</summary>
    public static class Parcels
    {
        public struct Prize { public int Magnet, Coins; public bool Fresh, Shelf; }
        public static Prize Open(SaveData s, Rng r)
        {
            if (s.parcels <= 0) return new Prize { Magnet = -1 }; s.parcels--; s.opened++; var miss = new List<int>(); for (int i = 0; i < Fridge.All.Length; i++) if (s.magnets[i] == 0) miss.Add(i); int id; if (miss.Count > 0 && (s.dull >= 2 || r.Chance(0.72f))) { var common = miss.FindAll(i => !Fridge.All[i].Rare); id = common.Count > 0 && !r.Chance(0.22f) ? r.Pick(common) : r.Pick(miss); } else id = r.Int(0, Fridge.All.Length);
            bool fresh = s.magnets[id] == 0; int set = Fridge.All[id].Set; s.magnets[id]++; s.dull = fresh ? 0 : s.dull + 1; int c = Goodies.Scale(s, fresh ? r.Int(15, 31) : Fridge.All[id].Rare ? 120 : 60); s.coins += c; return new Prize { Magnet = id, Coins = c, Fresh = fresh, Shelf = fresh && Fridge.Full(s, set) };
        }
        /// <summary>Каждый третий пройденный уровень привозит посылку.</summary>
        public const int Every = 3; public static bool Level(SaveData s) { if (++s.parcelStep < Every) return false; s.parcelStep = 0; s.parcels++; return true; }
    }

    /// <summary>Должность: растёт сама, пока играешь.</summary>
    public static class Ranks
    {
        static readonly Tx[] N = { new Tx("Стажёр", "Trainee"), new Tx("Пешеход", "Pedestrian"), new Tx("Курьер", "Courier"), new Tx("Быстрый курьер", "Fast Courier"), new Tx("Мастер тапка", "Slipper Master"), new Tx("Друг голубей", "Friend of Pigeons"), new Tx("Бригадир двора", "Yard Foreman"), new Tx("Гроза очередей", "Queue Breaker"), new Tx("Легенда района", "Local Legend"), new Tx("Барон мамалыги", "Mamalyga Baron"), new Tx("Министр доставки", "Minister of Delivery"), new Tx("Повелитель ПВЗ", "Lord of Parcels"), new Tx("Бабушкин любимчик", "Grandma's Favourite") };
        public static int Need(int rank) => 15 * rank * rank + 15 * rank; public static int Of(int xp) { int r = 0; while (Need(r + 1) <= xp) r++; return r; }
        public static string Name(int r) => r < N.Length ? N[r] : N[N.Length - 1] + " ×" + (r - N.Length + 2);
        public static float Progress(int xp) { int r = Of(xp); return (xp - Need(r)) / (float)(Need(r + 1) - Need(r)); }
        /// <summary>Прибавить опыт; за каждую новую должность — посылка. Возвращает, на сколько выросли.</summary>
        public static int Add(SaveData s, int xp) { int a = Of(s.xp); s.xp += Math.Max(0, xp); int up = Of(s.xp) - a; s.parcels += up; return up; }
    }

    public static class Goodies
    {
        /// <summary>Награды растут вместе с игроком, иначе через неделю они ничего не стоят. Округляем до пяти.</summary>
        public static int Scale(SaveData s, int coins) => coins <= 0 ? 0 : Math.Max(5, (int)Math.Round(coins * Economy.Income(s.incomeLvl) * (1 + 0.03f * Math.Min(s.level, 60)) / 5) * 5);
        /// <summary>Есть ли на главной что забрать.</summary>
        public static int Waiting(SaveData s, int day) => (Gifts.Ready(s, day) ? 1 : 0) + Tasks.Waiting(s) + s.parcels;
    }

    /// <summary>Как называются места в списках и анонсах.</summary>
    public static class PlaceNames
    {
        public static string Of(GigKind g)
        {
            switch (g)
            {
                case GigKind.Pvz: return Loc.T("ПВЗ", "pickup point"); case GigKind.Bus: return Loc.T("остановка", "bus stop"); case GigKind.Kvass: return Loc.T("квас", "kvass"); case GigKind.Baba: return Loc.T("бабушка", "grandma"); case GigKind.Fish: return Loc.T("рыбалка", "fishing"); case GigKind.Beer: return Loc.T("гаражи", "the garages");
                case GigKind.Crane: return Loc.T("кран", "crane"); case GigKind.Race: return Loc.T("скачки", "derby"); case GigKind.Penalty: return Loc.T("пенальти", "penalties"); case GigKind.Shells: return Loc.T("горшочки", "three pots"); case GigKind.Range: return Loc.T("тир", "shooting range"); case GigKind.Bounce: return Loc.T("батут", "trampoline"); case GigKind.Club: return Loc.T("дискотека", "disco"); default: return Loc.T("космодром", "spaceport");
            }
        }
    }

    /// <summary>Рекорды мест: число и во что оно переводится.</summary>
    public static class Records
    {
        public static bool Put(SaveData s, GigKind g, int score, out bool first) { int i = (int)g; first = s.best[i] == 0; if (score <= s.best[i]) return false; s.best[i] = score; return true; }
        public static readonly GigKind[] Shown = { GigKind.Crane, GigKind.Race, GigKind.Penalty, GigKind.Shells, GigKind.Range, GigKind.Bounce, GigKind.Club, GigKind.Rocket };
        public static string Format(GigKind g, int v) { if (v <= 0) return "—"; switch (g) { case GigKind.Race: return ((6000 - v) / 100f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + Loc.T(" с", " s"); case GigKind.Club: return v + "%"; case GigKind.Bounce: case GigKind.Rocket: return v + Loc.T(" м", " m"); case GigKind.Penalty: return v + "/5"; case GigKind.Crane: return v + "/10"; default: return v.ToString(); } }
    }
}
