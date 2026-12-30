using System;
using System.IO;

namespace Mamalyga.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 4, coins, level = 1, powerLvl, incomeLvl, magnetLvl, jumpLvl, crewLvl, skin, skinsOwned = 1, seed = 1, runs, bestMult, nothing, hints, spins; public long feats;
        public bool sound = true, haptics = true, calm; public string lang = "", track = "", trackName = "", trackBy = ""; public bool phoneSeen; // "" — по языку телефона
        // плюшки: рекорды мест, подарок дня, дела на сегодня, магниты, посылки, опыт
        public int hints2, chiefs, giftDay, giftStep, taskDay, parcels, parcelStep, opened, dull, xp, lastDay; public bool taskBonus; public int[] best = new int[LevelGenerator.Places], taskKind = { -1, -1, -1 }, taskGoal = new int[Tasks.Count], taskProg = new int[Tasks.Count], taskPaid = new int[Tasks.Count], magnets = new int[30];
        public bool Owns(int i) => (skinsOwned & (1 << i)) != 0;
        public int OwnedCount { get { int c = 0; for (int i = 0; i < SkinCatalog.All.Length; i++) if (Owns(i)) c++; return c; } }
        public int Lvl(Up u) => u == Up.Power ? powerLvl : u == Up.Income ? incomeLvl : u == Up.Magnet ? magnetLvl : u == Up.Jump ? jumpLvl : crewLvl;
        public void Raise(Up u) { if (u == Up.Power) powerLvl++; else if (u == Up.Income) incomeLvl++; else if (u == Up.Magnet) magnetLvl++; else if (u == Up.Jump) jumpLvl++; else crewLvl++; }
        public bool Has(Feat f) => (feats & (1L << (int)f)) != 0;
        public int FeatCount { get { int c = 0; for (int i = 0; i < Feats.All.Length; i++) if ((feats & (1L << i)) != 0) c++; return c; } }
        /// <summary>Подсказку показываем, пока игрок не сделал действие дважды: 2 бита на действие.</summary>
        public int Learned(int action) => action < 16 ? (hints >> (action * 2)) & 3 : (hints2 >> ((action - 16) * 2)) & 3;
        public void Learn(int action) { int v = Learned(action); if (v >= 3) return; if (action < 16) hints += 1 << (action * 2); else hints2 += 1 << ((action - 16) * 2); }
        public void Fix()
        {
            coins = Math.Max(0, coins); level = Math.Max(1, level); powerLvl = Math.Max(0, powerLvl); incomeLvl = Math.Max(0, incomeLvl); magnetLvl = Lim(magnetLvl, Up.Magnet); jumpLvl = Lim(jumpLvl, Up.Jump); crewLvl = Lim(crewLvl, Up.Crew); skinsOwned |= 1; if (lang != "ru" && lang != "en") lang = ""; track ??= ""; trackName ??= ""; trackBy ??= ""; if (!Playlist.Valid(track)) track = ""; version = 4;
            best = Size(best, LevelGenerator.Places); magnets = Size(magnets, 30); taskGoal = Size(taskGoal, Tasks.Count); taskProg = Size(taskProg, Tasks.Count); taskPaid = Size(taskPaid, Tasks.Count); if (taskKind == null || taskKind.Length != Tasks.Count) { taskKind = new[] { -1, -1, -1 }; taskDay = 0; } giftStep = Math.Max(0, giftStep) % Gifts.All.Length; parcels = Math.Max(0, parcels); xp = Math.Max(0, xp);
            if (skin < 0 || skin >= SkinCatalog.All.Length || !Owns(skin)) skin = 0;
        }
        static int[] Size(int[] a, int n) { if (a != null && a.Length == n) return a; var b = new int[n]; if (a != null) Array.Copy(a, b, Math.Min(n, a.Length)); return b; } // старое сохранение могло не знать про новые места
        static int Lim(int v, Up u) => Math.Max(0, Math.Min(v, Economy.Max[(int)u]));
    }

    public interface ISaveSerializer { string ToJson(SaveData d); SaveData FromJson(string json); }

    /// <summary>Атомарная запись с резервной копией: битый файл не обнуляет кошелёк.</summary>
    public sealed class SaveService
    {
        readonly string _path; readonly ISaveSerializer _s; public SaveData Data;
        public SaveService(string path, ISaveSerializer s) { _path = path; _s = s; Data = Read(path) ?? Read(path + ".bak") ?? new SaveData(); Data.Fix(); }
        SaveData Read(string p) { try { return File.Exists(p) ? _s.FromJson(File.ReadAllText(p)) : null; } catch { return null; } }
        public void Save()
        {
            try
            {
                string tmp = _path + ".tmp"; File.WriteAllText(tmp, _s.ToJson(Data));
                if (File.Exists(_path)) File.Copy(_path, _path + ".bak", true);
                File.Copy(tmp, _path, true); File.Delete(tmp);
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    public enum Hat { None, Crown, Cone, Chef, Cap, Corn, Antenna, Pigeon, Pot, Halo, Bucket, Party, Ushanka, Mama, Scarf, Box, Shades }
    /// <summary>Скин — цвет тела, одежда и вещь на голове. Цвет −1 — без этой вещи.</summary>
    public sealed class SkinDef { public string Id; public Tx Name, About, Back; public int Body, Shirt, Shorts, Shoes, Price; public Hat Hat; }
    public static class SkinCatalog
    {
        static SkinDef S(string ru, string en, string aRu, string aEn, int price, int body, int shirt, int shorts, int shoes, Hat h, Tx back = default) => new SkinDef { Back = back, Name = new Tx(ru, en), About = new Tx(aRu, aEn), Price = price, Body = body, Shirt = shirt, Shorts = shorts, Shoes = shoes, Hat = h };
        public static readonly SkinDef[] All =
        {
            S("Обычный", "Regular", "просто бежит. никто не просил", "just runs. nobody asked", 0, 0x12B4FF, 0xFFFFFF, 0x2447B5, 0xFFFFFF, Hat.None, new Tx("\ue000", "\ue000")),
            S("Курьер ПВЗ", "Parcel Guy", "смена 24/8", "works 24/8", 120, 0x12B4FF, 0x2F5BE8, 0x22315F, 0xFFFFFF, Hat.Cap, new Tx("ПВЗ", "POST")),
            S("Клиент", "Customer", "он только спросить", "just has a question", 200, 0xE0283C, -1, -1, 0x3A1020, Hat.None),
            S("С района", "Local Legend", "есть семечки. не поделится", "has sunflower seeds. won't share", 300, 0xFFC9A3, 0x20263F, 0x20263F, 0xFFFFFF, Hat.Cap, new Tx("РАЙОН", "HOOD")),
            S("Голубь", "Pigeon", "курлык", "coo", 400, 0x9AA7BC, -1, -1, 0xFF7A4F, Hat.Pigeon),
            S("Мамалыга", "Mamalyga", "ты то, что ты ешь", "you are what you eat", 500, 0xFFC62E, -1, -1, 0x8A5A2B, Hat.Mama),
            S("Конус", "Traffic Cone", "объезжайте", "please go around", 600, 0xFF7A1F, 0xFFFFFF, 0xFF7A1F, 0x22315F, Hat.Cone),
            S("Дачник", "Gardener", "рассаду не трогай", "don't touch the tomatoes", 750, 0xFFB98A, 0xF7F3E8, 0x6FA34A, 0x2E8B57, Hat.Bucket, new Tx("🌽", "🌽")),
            S("Повар", "Chef", "солит слезами", "seasons with tears", 900, 0xFFC9A3, 0xFFFFFF, 0x2B3354, 0x1B2440, Hat.Chef),
            S("Кукуруза", "Corn", "мамалыга в молодости", "mamalyga when it was young", 1100, 0xF7D838, 0x58B947, -1, 0x3E8E37, Hat.Corn),
            S("Зимний", "Winter Mode", "мама сказала надеть", "mom said to wear it", 1300, 0x7FD4FF, 0xC23B4E, 0x3C4A6E, 0x5A3A22, Hat.Ushanka),
            S("Бабушка", "Grandma", "и пирожок с собой", "and a pie for the road", 1500, 0xFFD3B5, 0xD96AA7, 0x7A4FA0, 0x8A5A2B, Hat.Scarf),
            S("Марсианин", "Martian", "тоже курьер, просто далеко", "also a courier, just far away", 1800, 0x57D94B, 0x4B3FA8, 0x4B3FA8, 0xC9D6EA, Hat.Antenna, new Tx("👽", "👽")),
            S("Блогер", "Influencer", "трое подписчиков, двое — мама", "three followers, two are mom", 2100, 0xFFC9A3, 0xFF5CA8, 0xF2F2F2, 0xB7E84F, Hat.Shades, new Tx("❤ 3", "❤ 3")),
            S("Посылка", "Parcel", "не кантовать", "this side up", 2500, 0xD9B98C, -1, 0xC39B66, 0x7A4A16, Hat.Box),
            S("Именинник", "Birthday Boy", "день рождения каждый день", "birthday every day", 3000, 0xFF62B0, 0x35B7F5, 0xFFE14A, 0xFFFFFF, Hat.Party, new Tx("🎁", "🎁")),
            S("Святой", "Saint", "ни разу не отменил заказ", "never cancelled an order", 3600, 0xFFF1C9, 0xFFFFFF, 0xFFFFFF, 0xFFC62E, Hat.Halo),
            S("Казан", "Cauldron", "полный", "full", 4300, 0x4A5878, -1, 0x2B3354, 0xE09A2B, Hat.Pot),
            S("Царь", "The King", "донатил только мамалыгой", "paid in mamalyga only", 5500, 0x8E4DFF, 0xE0283C, 0xFFFFFF, 0xFFC62E, Hat.Crown, new Tx("№1", "№1")),
        };
        /// <summary>Имена персонажей в наборе для художника, в том же порядке.</summary>
        static readonly string[] Ids = "regular courier customer local pigeon mamalyga cone gardener chef corn winter grandma martian influencer parcel birthday saint cauldron king".Split(' '); static SkinCatalog() { for (int i = 0; i < All.Length; i++) All[i].Id = Ids[i]; }
    }

    /// <summary>Достижения: за всё подряд. Смысла столько же, сколько в жизни.</summary>
    public enum Feat { Step, Stop, Reverse, Jump, LeapOff, Fall, Pvz, Beer, Baba, Bus, BusFail, Kvass, Fish, Boot, Dance, Poke, Dog, Cow, Car, Flock, Ufo, Giant, Flat, Crew, Scooter, Mult10, Mult1, Donate, Nothing, Lang, Quiz, Skin, Ad, Dead, Boss, Statue, Dj, OwnSong, Builder, Cowboy, Striker, Eye, Sniper, Sky, Star, Cosmos, Roof, Ghost, Balloons, Taken, Rider, Rush, Chief, Shelf, Regular }
    public static class Feats
    {
        static (Tx n, Tx d) F(string ru, string en, string dRu, string dEn) => (new Tx(ru, en), new Tx(dRu, dEn));
        public static readonly (Tx name, Tx about)[] All =
        {
            F("Первый шаг", "First Step", "ты нажал на экран. вау", "you touched the screen. wow"), F("Стою", "Standing", "перестал бежать в игре про бег", "stopped running in a running game"), F("Не туда", "Wrong Way", "побежал обратно", "ran backwards"), F("Прыг", "Hop", "оторвался от земли", "left the ground"), F("Сошёл с дороги", "Off the Road", "а мог бы бежать", "could've kept running"), F("Гравитация", "Gravity", "нашёл дырку в мосту", "found the hole in the bridge"),
            F("Стажёр", "Trainee", "отработал смену в ПВЗ", "finished a parcel shift"), F("С пацанами", "With the Lads", "чокнулся с Толяном", "clinked with Tolyan"), F("Внучок", "Good Grandkid", "сварил мамалыгу", "cooked mamalyga"), F("Терпение", "Patience", "пять секунд ничего не трогал", "touched nothing for five seconds"), F("Нетерпение", "Impatience", "не смог пять секунд", "couldn't do five seconds"), F("Квасовар", "Kvass Master", "налил по черту три раза", "three perfect pours"), F("Рыбак", "Fisherman", "поймал что-то в луже", "caught something in a puddle"), F("Сапог", "The Boot", "и это тоже улов", "still counts as a catch"),
            F("Танцор", "Dancer", "танцевал посреди работы", "danced in the middle of work"), F("Не тыкай", "Stop Poking", "потыкал героя десять раз", "poked the hero ten times"), F("Собака", "Dog", "теперь она с тобой", "it's yours now"), F("Му", "Moo", "потрогал корову", "touched a cow"), F("Сигнализация", "Car Alarm", "разбудил двор", "woke up the block"), F("Голубиный пастух", "Pigeon Herder", "распугал голубей", "scared the pigeons"), F("Контакт", "Contact", "видел НЛО. никто не поверит", "saw a UFO. no one will believe you"), F("Валера", "Valera", "видел большого Валеру", "saw big Valera"), F("Коврик", "Rug", "раскатан мамалыгой", "flattened by mamalyga"), F("Толпой", "Squad", "бежал не один", "didn't run alone"), F("Самокатчик", "Scooter Menace", "сбил всех", "ran everyone over"),
            F("×10", "×10", "улетел дальше некуда", "flew as far as it goes"), F("×1", "×1", "и так тоже можно", "that's one way to do it"), F("Меценат", "Patron", "задонатил. зря", "donated. pointlessly"), F("Владелец ничего", "Owner of Nothing", "купил ничего", "bought nothing"), F("Полиглот", "Polyglot", "сменил язык", "switched the language"), F("Эрудит", "Scholar", "ответил. правильно ли — неясно", "answered. correctness unclear"), F("Модник", "Fashionista", "купил скин за мамалыгу", "bought a skin with mamalyga"), F("Рекламная пауза", "Ad Break", "закрыл рекламу", "closed an ad"), F("Лицом в пол", "Face to Floor", "проиграл красиво", "lost beautifully"), F("Начальник", "The Boss", "уволил начальника", "fired the boss"), F("Поклонник", "Worshipper", "нашёл памятник мамалыге", "found the mamalyga monument"),
            F("Диджей", "DJ", "сменил трек прямо на бегу", "changed the track mid-run"), F("Мой плейлист", "My Playlist", "принёс свою музыку", "brought your own music"),
            F("Прораб", "Foreman", "сдал башню из чего попало", "built a tower out of anything"), F("Ковбой", "Cowboy", "первый на корове", "first place on a cow"), F("Нападающий", "Striker", "забил бабушке пять", "scored five on grandma"), F("Глаз-алмаз", "Eagle Eye", "четыре горшка подряд", "four pots in a row"), F("Снайпер", "Sniper", "тапком в яблочко", "bullseye with a slipper"), F("Выше крыш", "Above It All", "сорок метров на батуте", "forty meters on a trampoline"), F("Звезда", "The Star", "перетанцевал пацана", "out-danced the lad"), F("Космонавт", "Cosmonaut", "на квасе в космос", "to space on kvass"),
            F("По крышам", "Roof Hopper", "оттолкнулся от машины", "bounced off a car"), F("Невидимка", "Invisible", "прошёл, пока смотрели", "walked past while they watched"), F("На шариках", "Up, Up", "улетел на шариках", "flew away on balloons"), F("Похищенный", "Abducted", "покатался на НЛО", "took a UFO ride"), F("Наездник", "Rider", "сел на то, что бегало", "rode whatever was running"), F("Раж", "The Rush", "наелся до скорости света", "ate his way to light speed"), F("Тапком по начальству", "Slipper Justice", "победил главного", "beat the big one"), F("Полка", "Full Shelf", "собрал полку магнитов", "filled a magnet shelf"), F("Свой человек", "One of Us", "зашёл в третий день", "came back on a third day"),
        };
    }
}
