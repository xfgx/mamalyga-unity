using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    public enum GateOp { Add, Mul, Sub, Div, Mystery }

    /// <summary>Что ворота делают с героем (кроме числа). Каждое изменение сразу видно на экране.</summary>
    public enum Mut
    {
        None, Glasses, Buff, Belly, BigHead, BigHands, BigFeet, LongNeck, Giant, Tiny, Crown, Pigeon, Drunk, Lag, Backwards, Jelly,
        FakeWin, Ad, MoreGates, Ball, Party, Random, Credit, Dance, Flock, Ghost, Crew, Moon, Chat, Errors, Flips, Feet
    }

    public sealed class GateDef
    {
        public string Id; public Tx Title, Say; public GateOp Op; public float Mag; public Mut Mut; public int MinLevel;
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
        static GateDef G(string id, string ru, string en, GateOp op, float mag, Mut mut, string sayRu, string sayEn, int min = 1) => new GateDef { Id = id, Title = new Tx(ru, en), Op = op, Mag = mag, Mut = mut, Say = new Tx(sayRu, sayEn), MinLevel = min };

        // Mag: доля от ожидаемой силы для +/−, множитель для ×/÷.
        public static readonly GateDef[] All =
        {
            G("cool", "Тёмные очки", "Shades", GateOp.Add, 1.0f, Mut.Glasses, "крутой. ничего не вижу", "so cool. can't see a thing"),
            G("power", "Бицепс", "Biceps", GateOp.Mul, 2, Mut.Buff, "вот это руки!", "now THESE are arms!"),
            G("autowin", "Автоматическая победа", "Automatic victory", GateOp.Mystery, 0.5f, Mut.FakeWin, "всё, я выиграл?", "so... did I win?"),
            G("sack", "Кот в мешке", "Pig in a poke", GateOp.Mystery, 0.9f, Mut.Random, "а кот где?", "so where's the pig?"),
            G("pie", "Бабушкин пирожок", "Grandma's pie", GateOp.Add, 0.8f, Mut.Belly, "бабушка, я больше не могу", "grandma, I'm full, please"),
            G("confidence", "Уверенность", "Confidence", GateOp.Mul, 2, Mut.Giant, "расступитесь", "make way"),
            G("modesty", "Скромность", "Modesty", GateOp.Div, 2, Mut.Tiny, "я тут с краешку", "I'll just stand here"),
            G("brain", "Большой мозг", "Big brain", GateOp.Add, 1.1f, Mut.BigHead, "теперь думаю в два раза дольше", "now I think twice as long"),
            G("hands", "Золотые руки", "Golden hands", GateOp.Add, 0.9f, Mut.BigHands, "дай пять. или десять", "high five. or high ten"),
            G("feet", "Размер 47", "Size 47 shoes", GateOp.Add, 0.7f, Mut.BigFeet, "шлёп шлёп шлёп", "flop flop flop"),
            G("neck", "Шея", "Neck", GateOp.Add, 0.6f, Mut.LongNeck, "зачем столько шеи?", "why so much neck?"),
            G("crown", "Я царь", "I am the king", GateOp.Mul, 2, Mut.Crown, "кланяйтесь", "bow before me"),
            G("pigeon", "Голубь", "Pigeon", GateOp.Add, 0.5f, Mut.Pigeon, "он теперь главный", "he's in charge now"),
            G("monday", "Понедельник", "Monday", GateOp.Div, 2, Mut.Tiny, "опять?", "again?"),
            G("friday", "Пятница", "Friday", GateOp.Mul, 2, Mut.Party, "ееее!", "woohoo!"),
            G("salary", "Зарплата", "Payday", GateOp.Mul, 2, Mut.Party, "и сразу нет", "aaand it's gone"),
            G("mortgage", "Ипотека", "Mortgage", GateOp.Sub, 0.5f, Mut.Tiny, "на тридцать лет", "for thirty years"),
            G("credit", "Кредит", "Loan", GateOp.Add, 1.8f, Mut.Credit, "вернёшь потом. скоро", "pay later. very soon", 3),
            G("focus", "Внимательность", "Focus", GateOp.Add, 0.8f, Mut.Ball, "о, шарик", "ooh, a ball", 2),
            G("ad", "Реклама", "Advertisement", GateOp.Mystery, 1.2f, Mut.Ad, "да где тут крестик", "where is the X button", 2),
            G("more", "Ещё ворота", "More gates", GateOp.Add, 0.3f, Mut.MoreGates, "и ещё. и ещё", "and more. and more"),
            G("lag", "Лаги", "Lag", GateOp.Sub, 0.3f, Mut.Lag, "у м-м-меня пинг", "m-m-my ping", 2),
            G("kvass", "Квас", "Kvass", GateOp.Add, 0.9f, Mut.Drunk, "что-то штормит", "the ground is moving", 2),
            G("back", "Задом наперёд", "Backwards", GateOp.Add, 0.9f, Mut.Backwards, "мне так виднее", "better view this way"),
            G("jelly", "Желе", "Jelly", GateOp.Add, 0.7f, Mut.Jelly, "блю-блю-блю", "blub-blub-blub"),
            G("nothing", "Ничего", "Nothing", GateOp.Add, 0, Mut.None, "ничего. как и обещали", "nothing. as promised"),
            G("all", "Всё сразу", "Everything at once", GateOp.Mul, 2, Mut.Random, "а можно не всё?", "can I have less?", 3),
            G("sock_l", "Левый носок", "Left sock", GateOp.Add, 0.4f, Mut.None, "а где второй?", "where's the other one?"),
            G("sock_r", "Правый носок", "Right sock", GateOp.Add, 0.4f, Mut.None, "а где первый?", "where's the first one?"),
            G("sleep8", "Сон 8 часов", "8 hours of sleep", GateOp.Mul, 3, Mut.Giant, "так не бывает", "that's not a real thing", 2),
            G("sleep3", "Сон 3 часа", "3 hours of sleep", GateOp.Sub, 0.3f, Mut.Drunk, "я в норме. в норме я", "I'm fine. fine I am"),
            G("gym", "Спортзал", "The gym", GateOp.Add, 1.0f, Mut.Buff, "жму от груди", "do you even lift"),
            G("gymcard", "Абонемент в спортзал", "Gym membership", GateOp.Add, 0, Mut.Belly, "с понедельника точно", "starting Monday, I swear"),
            G("diet", "Диета", "Diet", GateOp.Sub, 0.3f, Mut.Tiny, "лист салата съел", "had a lettuce leaf"),
            G("shaurma", "Шаурма", "Shawarma", GateOp.Add, 1.0f, Mut.Belly, "без лука? с луком", "no onions? with onions"),
            G("stuffy", "Душнота", "Well, actually", GateOp.Sub, 0.3f, Mut.BigHead, "вообще-то технически…", "well, technically..."),
            G("draft", "Сквозняк", "Cold draft", GateOp.Sub, 0.3f, Mut.Jelly, "закройте окно!", "close the window!"),
            G("charisma", "Харизма", "Charisma", GateOp.Mul, 2, Mut.Glasses, "привет, как дела", "hey, how you doin'"),
            G("zen", "Дзен", "Zen", GateOp.Mul, 2, Mut.None, "спокойно. спокойно! СПОКОЙНО!", "calm. calm! CALM!!"),
            G("anxiety", "Тревога", "Anxiety", GateOp.Sub, 0.4f, Mut.Jelly, "я утюг выключил?", "did I turn off the iron?"),
            G("mom", "Мама звонит", "Mom is calling", GateOp.Add, 0.6f, Mut.None, "да, мам. шапку надел", "yes mom. wearing a hat"),
            G("left", "Налево", "Left", GateOp.Add, 0.6f, Mut.None, "ну и что тут", "well, what's here"),
            G("right", "Направо", "Right", GateOp.Add, 0.6f, Mut.None, "а налево было лучше", "left was better"),
            G("subscribe", "Подписка", "Subscription", GateOp.Sub, 0.25f, Mut.Ad, "спишут сегодня", "charged today", 4),
            G("mama", "Мамалыга", "Mamalyga", GateOp.Mul, 2, Mut.Belly, "вкусно. а что это?", "tasty. what is it?"),
            G("dance", "Танцы", "Dancing", GateOp.Add, 0.7f, Mut.Dance, "тело само. я ни при чём", "it's not me, it's my legs"),
            G("peace", "Тишина и покой", "Peace and quiet", GateOp.Add, 0.4f, Mut.Flock, "какой ещё покой", "so much for quiet"),
            G("invisible", "Невидимость", "Invisibility", GateOp.Add, 0.8f, Mut.Ghost, "меня не видно? а кеды?", "can you see me? my shoes?", 2),
            G("lads", "Пацаны", "The lads", GateOp.Add, 0.8f, Mut.Crew, "пацаны! сюда!", "lads! over here!", 2),
            G("gravity", "Гравитация выкл", "Gravity: off", GateOp.Add, 0.6f, Mut.Moon, "ой, а как вниз?", "uh, how do I land?", 2),
            G("fame", "Слава", "Fame", GateOp.Mul, 2, Mut.Chat, "мам, меня трое смотрят", "mom, three people watch me", 2),
            G("update", "Обновление", "Update", GateOp.Mystery, 0.9f, Mut.Errors, "не выключайте человека", "do not turn off your human", 2),
            G("parkour", "Паркур", "Parkour", GateOp.Add, 0.9f, Mut.Flips, "зачем? затем", "why? because"),
            G("donate", "Донат", "Donation", GateOp.Add, 0, Mut.None, "спасибо. вам за это ничего", "thanks. you get nothing"),
            G("freebie", "Халява", "Free stuff", GateOp.Add, 1.2f, Mut.Party, "а пакет дадут?", "do I get a bag too?"),
            G("adult", "Взрослая жизнь", "Adulting", GateOp.Div, 2, Mut.Errors, "а можно отписаться?", "how do I unsubscribe?", 3),
            G("slippers", "Тапки бати", "Dad's slippers", GateOp.Add, 0.7f, Mut.Feet, "батя, верну. потом", "dad, I'll return them. later"),
        };
        static readonly Dictionary<string, GateDef> Map = Build();
        static Dictionary<string, GateDef> Build() { var d = new Dictionary<string, GateDef>(); foreach (var g in All) d.Add(g.Id, g); return d; }
        public static GateDef Get(string id) => Map[id];

        /// <summary>Пары, где шутка в самом соседстве (слева, справа, минимальный уровень).</summary>
        public static readonly (string l, string r)[] Pairs =
        {
            ("sack", "autowin"), ("cool", "power"), ("sock_l", "sock_r"), ("friday", "monday"), ("sleep8", "sleep3"), ("gym", "gymcard"),
            ("diet", "shaurma"), ("salary", "mortgage"), ("brain", "hands"), ("confidence", "modesty"), ("stuffy", "draft"), ("credit", "mom"),
            ("left", "right"), ("zen", "anxiety"), ("focus", "back"), ("more", "nothing"), ("neck", "feet"), ("crown", "pigeon"), ("kvass", "pie"),
            ("charisma", "brain"), ("ad", "cool"), ("jelly", "power"), ("lag", "autowin"), ("all", "nothing"), ("subscribe", "ad"), ("pie", "gym"),
            ("sack", "credit"), ("feet", "hands"), ("friday", "sleep3"), ("pigeon", "neck"), ("more", "sack"), ("back", "jelly"),
            ("mama", "diet"), ("dance", "peace"), ("invisible", "fame"), ("lads", "mom"), ("gravity", "draft"), ("update", "lag"), ("parkour", "gymcard"), ("donate", "freebie"),
            ("adult", "parkour"), ("slippers", "sock_l"), ("mama", "shaurma"), ("dance", "zen"), ("lads", "invisible"), ("freebie", "autowin"), ("peace", "anxiety"), ("fame", "modesty"),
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
