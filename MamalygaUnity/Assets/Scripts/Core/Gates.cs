using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    public enum GateOp { Add, Mul, Sub, Div, Mystery }

    /// <summary>Что ворота делают с героем (кроме числа). Каждое изменение сразу видно на экране.</summary>
    public enum Mut
    {
        None, Glasses, Buff, Belly, BigHead, BigHands, BigFeet, LongNeck, Giant, Tiny, Crown, Pigeon, Drunk, Lag, Backwards, Jelly,
        FakeWin, Ad, MoreGates, Ball, Party, Random, Credit
    }

    public sealed class GateDef
    {
        public string Id, Title, Say; public GateOp Op; public float Mag; public Mut Mut; public int MinLevel;
        public bool Good => Op == GateOp.Add || Op == GateOp.Mul;
        public bool Bad => Op == GateOp.Sub || Op == GateOp.Div;
    }

    /// <summary>Ворота с уже посчитанным числом.</summary>
    public struct GateOffer
    {
        public GateDef Def; public int Value; // Mystery: настоящее изменение скрыто за «?»
        public string Label => Def.Op switch { GateOp.Add => "+" + Value, GateOp.Mul => "×" + Value, GateOp.Sub => "–" + Value, GateOp.Div => "÷" + Value, _ => "?" };
        public int Apply(int power) => Def.Op switch
        {
            GateOp.Add => power + Value, GateOp.Mul => power * Value, GateOp.Sub => Math.Max(1, power - Value),
            GateOp.Div => Math.Max(1, (power + Value - 1) / Value), _ => Math.Max(1, power + Value)
        };
    }

    public static class GateCatalog
    {
        static GateDef G(string id, string title, GateOp op, float mag, Mut mut, string say, int min = 1) => new GateDef { Id = id, Title = title, Op = op, Mag = mag, Mut = mut, Say = say, MinLevel = min };

        // Mag: доля от ожидаемой силы для +/−, множитель для ×/÷.
        public static readonly GateDef[] All =
        {
            G("cool", "Крутизна", GateOp.Add, 1.0f, Mut.Glasses, "крутой. ничего не вижу"),
            G("power", "Мощнота", GateOp.Mul, 2, Mut.Buff, "вот это руки!"),
            G("autowin", "Автоматическая победа", GateOp.Mystery, 0.5f, Mut.FakeWin, "всё, я выиграл?"),
            G("junk", "Х*йня", GateOp.Mystery, 0.9f, Mut.Random, "ну я же говорил"),
            G("pie", "Бабушкин пирожок", GateOp.Add, 0.8f, Mut.Belly, "бабушка, я больше не могу"),
            G("confidence", "Уверенность", GateOp.Mul, 2, Mut.Giant, "расступитесь"),
            G("modesty", "Скромность", GateOp.Div, 2, Mut.Tiny, "я тут с краешку"),
            G("brain", "Большой мозг", GateOp.Add, 1.1f, Mut.BigHead, "теперь думаю в два раза дольше"),
            G("hands", "Золотые руки", GateOp.Add, 0.9f, Mut.BigHands, "дай пять. или десять"),
            G("feet", "Размер 47", GateOp.Add, 0.7f, Mut.BigFeet, "шлёп шлёп шлёп"),
            G("neck", "Шея", GateOp.Add, 0.6f, Mut.LongNeck, "зачем столько шеи?"),
            G("crown", "Я царь", GateOp.Mul, 2, Mut.Crown, "кланяйтесь"),
            G("pigeon", "Голубь", GateOp.Add, 0.5f, Mut.Pigeon, "он теперь главный"),
            G("monday", "Понедельник", GateOp.Div, 2, Mut.Tiny, "опять?"),
            G("friday", "Пятница", GateOp.Mul, 2, Mut.Party, "ееее!"),
            G("salary", "Зарплата", GateOp.Mul, 2, Mut.Party, "и сразу нет"),
            G("mortgage", "Ипотека", GateOp.Sub, 0.5f, Mut.Tiny, "на тридцать лет"),
            G("credit", "Кредит", GateOp.Add, 1.8f, Mut.Credit, "вернёшь потом. скоро", 3),
            G("focus", "Внимательность", GateOp.Add, 0.8f, Mut.Ball, "о, шарик", 2),
            G("ad", "Реклама", GateOp.Mystery, 1.2f, Mut.Ad, "да где тут крестик", 2),
            G("more", "Ещё ворота", GateOp.Add, 0.3f, Mut.MoreGates, "и ещё. и ещё"),
            G("lag", "Лаги", GateOp.Sub, 0.3f, Mut.Lag, "у м-м-меня пинг", 2),
            G("kvass", "Квас", GateOp.Add, 0.9f, Mut.Drunk, "что-то штормит", 2),
            G("back", "Задом наперёд", GateOp.Add, 0.9f, Mut.Backwards, "мне так виднее"),
            G("jelly", "Желе", GateOp.Add, 0.7f, Mut.Jelly, "блю-блю-блю"),
            G("nothing", "Ничего", GateOp.Add, 0, Mut.None, "ничего. как и обещали"),
            G("all", "Всё сразу", GateOp.Mul, 2, Mut.Random, "а можно не всё?", 3),
            G("sock_l", "Левый носок", GateOp.Add, 0.4f, Mut.None, "а где второй?"),
            G("sock_r", "Правый носок", GateOp.Add, 0.4f, Mut.None, "а где первый?"),
            G("sleep8", "Сон 8 часов", GateOp.Mul, 3, Mut.Giant, "так не бывает", 2),
            G("sleep3", "Сон 3 часа", GateOp.Sub, 0.3f, Mut.Drunk, "я в норме. в норме я"),
            G("gym", "Спортзал", GateOp.Add, 1.0f, Mut.Buff, "жму от груди"),
            G("gymcard", "Абонемент в спортзал", GateOp.Add, 0, Mut.Belly, "с понедельника точно"),
            G("diet", "Диета", GateOp.Sub, 0.3f, Mut.Tiny, "лист салата съел"),
            G("shaurma", "Шаурма", GateOp.Add, 1.0f, Mut.Belly, "без лука? с луком"),
            G("stuffy", "Душнота", GateOp.Sub, 0.3f, Mut.BigHead, "вообще-то технически…"),
            G("draft", "Сквозняк", GateOp.Sub, 0.3f, Mut.Jelly, "закройте окно!"),
            G("charisma", "Харизма", GateOp.Mul, 2, Mut.Glasses, "привет, как дела"),
            G("zen", "Дзен", GateOp.Mul, 2, Mut.None, "спокойно. спокойно! СПОКОЙНО!"),
            G("anxiety", "Тревога", GateOp.Sub, 0.4f, Mut.Jelly, "я утюг выключил?"),
            G("mom", "Мама звонит", GateOp.Add, 0.6f, Mut.None, "да, мам. шапку надел"),
            G("left", "Налево", GateOp.Add, 0.6f, Mut.None, "ну и что тут"),
            G("right", "Направо", GateOp.Add, 0.6f, Mut.None, "а налево было лучше"),
            G("subscribe", "Подписка", GateOp.Sub, 0.25f, Mut.Ad, "спишут сегодня", 4),
        };
        static readonly Dictionary<string, GateDef> Map = Build();
        static Dictionary<string, GateDef> Build() { var d = new Dictionary<string, GateDef>(); foreach (var g in All) d.Add(g.Id, g); return d; }
        public static GateDef Get(string id) => Map[id];

        /// <summary>Пары, где шутка в самом соседстве (слева, справа, минимальный уровень).</summary>
        public static readonly (string l, string r)[] Pairs =
        {
            ("junk", "autowin"), ("cool", "power"), ("sock_l", "sock_r"), ("friday", "monday"), ("sleep8", "sleep3"), ("gym", "gymcard"),
            ("diet", "shaurma"), ("salary", "mortgage"), ("brain", "hands"), ("confidence", "modesty"), ("stuffy", "draft"), ("credit", "mom"),
            ("left", "right"), ("zen", "anxiety"), ("focus", "back"), ("more", "nothing"), ("neck", "feet"), ("crown", "pigeon"), ("kvass", "pie"),
            ("charisma", "brain"), ("ad", "cool"), ("jelly", "power"), ("lag", "autowin"), ("all", "nothing"), ("subscribe", "ad"), ("pie", "gym"),
            ("junk", "credit"), ("feet", "hands"), ("friday", "sleep3"), ("pigeon", "neck"), ("more", "junk"), ("back", "jelly"),
        };

        public static GateOffer Offer(string id, float par, Rng r)
        {
            var d = Get(id); int v;
            switch (d.Op)
            {
                case GateOp.Mul: case GateOp.Div: v = (int)d.Mag; break;
                case GateOp.Mystery: v = Nice(par * d.Mag * r.Range(0.6f, 1.2f)); if (r.Chance(0.35f)) v = -Math.Max(1, v / 3); break;
                default: v = d.Mag <= 0 ? (d.Id == "gymcard" ? 1 : 0) : Math.Max(1, Nice(par * d.Mag * r.Range(0.75f, 1.25f))); break;
            }
            return new GateOffer { Def = d, Value = v };
        }
        /// <summary>Округление до «рекламных» чисел: 7, 15, 40, 120.</summary>
        public static int Nice(float v) { int i = (int)Math.Round(v); if (i < 12) return i; if (i < 100) return (int)Math.Round(v / 5f) * 5; return (int)Math.Round(v / 10f) * 10; }
    }
}
