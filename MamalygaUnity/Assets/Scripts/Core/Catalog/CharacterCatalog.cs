using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    public enum HeadKind
    {
        Bald, Intercom, TapeRoll, Pigeon, Sparrow, Router, Camcorder, Peephole, PhotoCam, AlarmClock,
        CalendarPage, Spring, DocStack, Kettle, Shrimp, Capybara, BagHead, Box, Tv, Microwave,
        TrafficLight, Cone, Brick, Cabbage, Pelmen, Bucket, Mailbox, WallClock, Cactus, Fish,
        Stamp, Loaf, Cutlet, Sock, Calculator, Dice, Speaker, Fan, Lamp, Mannequin, Granny, Moustache,
        Helmet, Crown, Bun, Headphones, Snail, Mitten, Onion, Toaster, None
    }

    public enum BodyKind { Human, Suit, Muscle, PigeonMuscle, Sparrow, Coat, Paper, Bubble, Fridge, Cabinet, Robe, Tracksuit, Wide, Tiny, Passport, Vest }

    public enum PropKind
    {
        None, Gavel, Drill, ReceiptTail, Barsetka, Phone, BigBox, Podium, OfficeChair, Briefcase, Broom, Umbrella,
        Leash, Balloon, Flag, Clipboard, Ladle, Plunger, Megaphone, Bouquet, Stopwatch, Scanner, Tie, Shawarma,
        Paddle, Trophy, Lantern, Selfie, Bag, Rake, Pillow, Accordion, Kebab, Spoon
    }

    /// <summary>Описание мемного персонажа. Archetype — основа образа: два персонажа с одной основой считаются клонами.</summary>
    public sealed class CharacterDef
    {
        public string Id, Name, Archetype, Gag;
        public HeadKind Head; public BodyKind Body; public PropKind Prop;
        public uint ColorA, ColorB;
        public bool Flies;
        /// <summary>Ключ силуэта: голова + тело + предмет. Перекраска его не меняет.</summary>
        public string SilhouetteKey => Head + "/" + Body + "/" + Prop;
        public CharacterDef(string id, string name, HeadKind h, BodyKind b, PropKind p, uint ca, uint cb, string gag, bool flies = false, string archetype = null)
        { Id = id; Name = name; Head = h; Body = b; Prop = p; ColorA = ca; ColorB = cb; Gag = gag; Flies = flies; Archetype = archetype ?? id; }
    }

    public static class CharacterCatalog
    {
        static List<CharacterDef> _all;
        static Dictionary<string, CharacterDef> _byId;

        public static IReadOnlyList<CharacterDef> All { get { Ensure(); return _all; } }
        public static CharacterDef Get(string id) { Ensure(); return _byId.TryGetValue(id, out var c) ? c : null; }

        static void Ensure()
        {
            if (_all != null) return;
            _all = new List<CharacterDef>
            {
                new CharacterDef("chair_intercom", "Председатель-домофон", HeadKind.Intercom, BodyKind.Suit, PropKind.Gavel, 0x6F7C8Au, 0x2B2F3Au, "Пиу-пиу. Кто там? Собрание!"),
                new CharacterDef("drill_neighbor", "Сосед с перфоратором", HeadKind.Bald, BodyKind.Vest, PropKind.Drill, 0xE0B080u, 0x3A6FB0u, "Я на пять минут. До девяти вечера."),
                new CharacterDef("tax_tape", "Человек из кассовой ленты", HeadKind.TapeRoll, BodyKind.Paper, PropKind.ReceiptTail, 0xF4F1E6u, 0x9A9A9Au, "Чек нужен? Чек нужен."),
                new CharacterDef("muscle_pigeon", "Качок-голубь", HeadKind.Pigeon, BodyKind.PigeonMuscle, PropKind.None, 0x8C93A6u, 0x5B6275u, "Курлык. Ноги не пропускаю."),
                new CharacterDef("sparrow_bag", "Воробей в барсетке", HeadKind.Sparrow, BodyKind.Sparrow, PropKind.Barsetka, 0x9B6B43u, 0x2A2A2Au, "Есть чё по крошкам?"),
                new CharacterDef("router_man", "Ходячий роутер", HeadKind.Router, BodyKind.Human, PropKind.Tie, 0x1E1E24u, 0xDDE6F0u, "Вы пробовали выключить и включить?"),
                new CharacterDef("witness_cam", "Свидетель-видеокамера", HeadKind.Camcorder, BodyKind.Coat, PropKind.None, 0x2E2E2Eu, 0x7A6A55u, "Я ничего не видел. Но записал."),
                new CharacterDef("witness_peep", "Свидетель-глазок", HeadKind.Peephole, BodyKind.Coat, PropKind.Umbrella, 0x9C7B4Eu, 0x5E5040u, "Смотрю. Не вмешиваюсь."),
                new CharacterDef("witness_photo", "Свидетель-фотоаппарат", HeadKind.PhotoCam, BodyKind.Coat, PropKind.Clipboard, 0x3A3A3Au, 0x6B5B70u, "Улыбаемся. Вспышки не будет."),
                new CharacterDef("box_courier", "Курьер под коробкой", HeadKind.Bald, BodyKind.Human, PropKind.BigBox, 0xC8955Au, 0xE05A2Au, "Это коробка меня несёт. Я просто рядом."),
                new CharacterDef("ex_alarm", "Бывший будильник", HeadKind.AlarmClock, BodyKind.Human, PropKind.None, 0xD94A3Au, 0xF0D060u, "Дзынь. Ты обещал встать в шесть."),
                new CharacterDef("ex_monday", "Бывший понедельник", HeadKind.CalendarPage, BodyKind.Suit, PropKind.Briefcase, 0xF2F2F2u, 0x2D3A55u, "Давай перенесём забег на завтра."),
                new CharacterDef("bubble_spare", "Запасной в пупырке", HeadKind.Bald, BodyKind.Bubble, PropKind.None, 0xBFE8FFu, 0x7AC4F0u, "Я запасной. На всякий пожарный."),
                new CharacterDef("trumplin", "Дональд Трамплин", HeadKind.Spring, BodyKind.Suit, PropKind.Tie, 0xE8B830u, 0x1D2B5Au, "Это лучшая ступенька. Все так говорят."),
                new CharacterDef("declassified", "Господин Рассекречен", HeadKind.DocStack, BodyKind.Paper, PropKind.None, 0xF3EFE3u, 0x111111u, "Страница 1 из 1. Остальное — ████."),
                new CharacterDef("president_entr", "Президент всех подъездов", HeadKind.Moustache, BodyKind.Suit, PropKind.Podium, 0xE9C29Au, 0x30303Au, "Здравствуй, домофон. Здравствуй, второй домофон."),
                new CharacterDef("fridge", "Работающий холодильник", HeadKind.None, BodyKind.Fridge, PropKind.None, 0xF4F6F8u, 0xA7B4C0u, "Я работаю. Лови меня."),
                new CharacterDef("passport_man", "Мужик в костюме паспорта", HeadKind.Bald, BodyKind.Passport, PropKind.None, 0x8A1C2Bu, 0xE8C860u, "Фото не похоже, но это я."),
                new CharacterDef("pigeon_phone", "Голубь-диспетчер", HeadKind.Pigeon, BodyKind.Tiny, PropKind.Phone, 0x8F96AAu, 0x4A4F60u, "(шёпотом) Ты сейчас где?", true),
                new CharacterDef("mfc_cabinet", "Тумбочка из МФЦ", HeadKind.None, BodyKind.Cabinet, PropKind.None, 0xB58A5Au, 0x6E4E2Eu, "Окно номер четыре закрыто. Навсегда."),
                new CharacterDef("granny_chair", "Бабушка на кресле", HeadKind.Granny, BodyKind.Robe, PropKind.OfficeChair, 0xE7C3A8u, 0x7B3F7Au, "Обгоняю. Пирожки остывают."),
                new CharacterDef("kettle_angry", "Злой чайник", HeadKind.Kettle, BodyKind.Tracksuit, PropKind.None, 0xC0C6CCu, 0x1F4FA0u, "Я закипаю. Это нормально."),
                new CharacterDef("shrimp_mortgage", "Креветка в ипотеке", HeadKind.Shrimp, BodyKind.Suit, PropKind.Clipboard, 0xF08A6Au, 0x445566u, "Осталось двадцать девять лет."),
                new CharacterDef("capybara_acc", "Капибара из бухгалтерии", HeadKind.Capybara, BodyKind.Human, PropKind.Briefcase, 0x9A6B45u, 0x6A7F8Au, "Сдаём квартальный. Спокойно."),
                new CharacterDef("bag_of_bags", "Пакет с пакетами", HeadKind.BagHead, BodyKind.Wide, PropKind.Bag, 0xF5F5F0u, 0xD03A3Au, "Пакет нужен? Пакетов нужен?"),
                new CharacterDef("mannequin_ex", "Бывший манекен", HeadKind.Mannequin, BodyKind.Suit, PropKind.None, 0xE6DCCFu, 0x2F2F2Fu, "Я просто стою. Я всегда так стою."),
                new CharacterDef("tv_anchor", "Телеведущий-телевизор", HeadKind.Tv, BodyKind.Suit, PropKind.Megaphone, 0x2C2C30u, 0x3B4E7Au, "Срочная новость: вы бежите."),
                new CharacterDef("microwave_m", "Микроволновка в кедах", HeadKind.Microwave, BodyKind.Tracksuit, PropKind.None, 0xEAEAEAu, 0x30A060u, "Дзынь. Не подогрелось."),
                new CharacterDef("traffic_guy", "Светофор на пенсии", HeadKind.TrafficLight, BodyKind.Robe, PropKind.Stopwatch, 0x2E3A2Eu, 0x5A6A55u, "Жёлтый. Подумай о жизни."),
                new CharacterDef("cone_worker", "Конус-прораб", HeadKind.Cone, BodyKind.Vest, PropKind.Clipboard, 0xF07020u, 0xF0E040u, "Тут будет ремонт. Всегда."),
                new CharacterDef("brick_man", "Кирпичный мужчина", HeadKind.Brick, BodyKind.Muscle, PropKind.None, 0xB0583Au, 0x8A3A2Au, "Я стена. Я опора."),
                new CharacterDef("cabbage_aunt", "Тётя-капуста", HeadKind.Cabbage, BodyKind.Robe, PropKind.Bag, 0x8CCB5Au, 0xC05A8Au, "Сорок одёжек. Ни одной застёжки."),
                new CharacterDef("pelmen", "Пельмень-экспедитор", HeadKind.Pelmen, BodyKind.Human, PropKind.Spoon, 0xF2E9D5u, 0x8A8A8Au, "Я из морозилки. Мне жарко."),
                new CharacterDef("bucket_kid", "Ведро-первоклассник", HeadKind.Bucket, BodyKind.Tiny, PropKind.Flag, 0x3A7FD0u, 0xF0F0F0u, "А нас отпустят пораньше?"),
                new CharacterDef("mailbox", "Почтовый ящик с одышкой", HeadKind.Mailbox, BodyKind.Human, PropKind.None, 0x2A5AA0u, 0xD0D0D0u, "Вам письмо. Из налоговой. Шучу. Нет."),
                new CharacterDef("wall_clock", "Часы из поликлиники", HeadKind.WallClock, BodyKind.Robe, PropKind.Clipboard, 0xF4F4F4u, 0x6AA0C0u, "Приём до трёх. Сейчас три."),
                new CharacterDef("cactus", "Кактус-обнимашка", HeadKind.Cactus, BodyKind.Human, PropKind.Bouquet, 0x3E9A4Au, 0xC07050u, "Обнимемся?"),
                new CharacterDef("fish_angler", "Рыба-рыбак", HeadKind.Fish, BodyKind.Vest, PropKind.Paddle, 0x5A9AD0u, 0x6A8A4Au, "Клюёт. На меня."),
                new CharacterDef("stamp_clerk", "Печать-делопроизводитель", HeadKind.Stamp, BodyKind.Suit, PropKind.None, 0x5A2A8Au, 0x2A2A2Au, "Хлоп. Утверждено. Хлоп. Отказано."),
                new CharacterDef("loaf_man", "Батон с амбициями", HeadKind.Loaf, BodyKind.Human, PropKind.Briefcase, 0xD9A55Au, 0x5A4030u, "Я нарезной. Но не для всех."),
                new CharacterDef("cutlet_trio", "Котлета-однокурсница", HeadKind.Cutlet, BodyKind.Coat, PropKind.None, 0x8A4A2Au, 0x3A3A55u, "Мы раньше были вместе. В плаще."),
                new CharacterDef("sock_single", "Одинокий носок", HeadKind.Sock, BodyKind.Tiny, PropKind.Balloon, 0xE0E0E0u, 0xD04040u, "Ищу второго. Не тебя."),
                new CharacterDef("calc_man", "Калькулятор-оптимист", HeadKind.Calculator, BodyKind.Suit, PropKind.None, 0x3A3A3Au, 0x9AB0A0u, "Два плюс два — это примерно пять."),
                new CharacterDef("dice_gambler", "Кубик с района", HeadKind.Dice, BodyKind.Tracksuit, PropKind.Kebab, 0xF4F4F4u, 0x202020u, "Шесть. Всегда шесть. Почти."),
                new CharacterDef("speaker_bro", "Колонка с подъезда", HeadKind.Speaker, BodyKind.Tracksuit, PropKind.None, 0x202024u, 0x8030C0u, "Бу-ум. Бу-ум. Это бас."),
                new CharacterDef("fan_aunt", "Вентилятор-вахтёрша", HeadKind.Fan, BodyKind.Robe, PropKind.Broom, 0xE0E8F0u, 0x507060u, "Куда без бахил?!"),
                new CharacterDef("lamp_poet", "Торшер-поэт", HeadKind.Lamp, BodyKind.Coat, PropKind.Bouquet, 0xF0D890u, 0x6A4A3Au, "Я светел. Но грустен."),
                new CharacterDef("helmet_guard", "Охранник круга", HeadKind.Helmet, BodyKind.Muscle, PropKind.Lantern, 0x30303Au, 0x2A4A2Au, "Круг под охраной."),
                new CharacterDef("crown_queen", "Королева очереди", HeadKind.Crown, BodyKind.Robe, PropKind.Umbrella, 0xF0C030u, 0xA03050u, "Я тут с шести утра."),
                new CharacterDef("bun_boss", "Начальник-пучок", HeadKind.Bun, BodyKind.Suit, PropKind.Clipboard, 0x5A3A2Au, 0x2A2A40u, "Это можно было письмом."),
                new CharacterDef("headphones_teen", "Подросток в наушниках", HeadKind.Headphones, BodyKind.Tracksuit, PropKind.Selfie, 0xE0B090u, 0x40A0E0u, "Чё? Не слышу. Чё?"),
                new CharacterDef("snail_courier", "Улитка-экспресс", HeadKind.Snail, BodyKind.Human, PropKind.Bag, 0xC0A070u, 0x8A5A3Au, "Доставка за 15 минут. Моих минут."),
                new CharacterDef("mitten_lost", "Потерянная варежка", HeadKind.Mitten, BodyKind.Tiny, PropKind.None, 0xD04050u, 0xF0F0F0u, "Меня повесили на забор. Я сбежала."),
                new CharacterDef("onion_crier", "Лук-плакальщик", HeadKind.Onion, BodyKind.Robe, PropKind.Pillow, 0xC8A0D8u, 0xE8E0C0u, "Я не плачу. Это ты плачешь."),
                new CharacterDef("toaster_dj", "Тостер-диджей", HeadKind.Toaster, BodyKind.Human, PropKind.Accordion, 0xB0B4B8u, 0xE05030u, "Тост за тост!"),
                new CharacterDef("broom_janitor", "Дворник-метла", HeadKind.Bald, BodyKind.Robe, PropKind.Rake, 0xC09060u, 0xF08020u, "Тут подметено. Теперь там."),
                new CharacterDef("shawarma_intern", "Стажёр из шаурмичной", HeadKind.Bald, BodyKind.Human, PropKind.Shawarma, 0xE0B090u, 0xF0F0F0u, "С сырным или с жизненным?"),
                new CharacterDef("leash_walker", "Мужик с маршрутом на поводке", HeadKind.Bald, BodyKind.Coat, PropKind.Leash, 0xE0B090u, 0x405A40u, "Маршрут, рядом! Рядом!"),
                new CharacterDef("trophy_judge", "Судья по подтягиваниям", HeadKind.Moustache, BodyKind.Tracksuit, PropKind.Trophy, 0xE0B090u, 0xE04040u, "Не засчитано. Подбородок в отпуске."),
                new CharacterDef("balloon_girl", "Девушка-шарик", HeadKind.Bald, BodyKind.Tiny, PropKind.Balloon, 0xF0A0C0u, 0x8040A0u, "Меня держат только обязательства.", true, "balloon_girl"),
                new CharacterDef("selfie_blogger", "Блогер с палкой", HeadKind.Bald, BodyKind.Suit, PropKind.Selfie, 0xE0B090u, 0xF0F030u, "Ставьте лайк забегу."),
                new CharacterDef("plunger_plumber", "Сантехник-вантуз", HeadKind.Helmet, BodyKind.Vest, PropKind.Plunger, 0xE0B090u, 0x2050A0u, "Засор в сюжете. Сейчас пробьём."),
                new CharacterDef("ladle_chef", "Повар с поварёшкой", HeadKind.Bun, BodyKind.Robe, PropKind.Ladle, 0xF4F4F4u, 0xE0E0E0u, "Мамалыга — не валюта. Это ужин."),
                new CharacterDef("megaphone_activist", "Активистка с мегафоном", HeadKind.Bald, BodyKind.Wide, PropKind.Megaphone, 0xE0B090u, 0x30A0A0u, "Мы против! (чего — уточним)"),
                new CharacterDef("instruction_man", "Мужик из инструкции", HeadKind.Bald, BodyKind.Human, PropKind.None, 0xF4F4F4u, 0x1A1A1Au, "Шаг 3: не делайте так.")
            };
            _byId = _all.ToDictionary(c => c.Id);
        }
    }
}
