using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    public sealed class SkinDef
    {
        public string Id, Name, Archetype, Blurb; public int Price;
        public HeadKind Head; public BodyKind Body; public PropKind Prop; public uint ColorA, ColorB;
        public SkinDef(string id, string name, int price, string archetype, HeadKind h, BodyKind b, PropKind p, uint ca, uint cb, string blurb)
        { Id = id; Name = name; Price = price; Archetype = archetype; Head = h; Body = b; Prop = p; ColorA = ca; ColorB = cb; Blurb = blurb; }
    }

    /// <summary>Скины меняют только внешность. Габариты, скорость и анимации у всех одинаковые.</summary>
    public static class SkinCatalog
    {
        public const string DefaultId = "blue_man";
        static List<SkinDef> _all;
        public static IReadOnlyList<SkinDef> All { get { Ensure(); return _all; } }
        public static SkinDef Get(string id) { Ensure(); return _all.FirstOrDefault(s => s.Id == id) ?? _all[0]; }

        static void Ensure()
        {
            if (_all != null) return;
            _all = new List<SkinDef>
            {
                new SkinDef(DefaultId, "Синий человечек", 0, "blue_man", HeadKind.Bald, BodyKind.Human, PropKind.None, 0x3BB8F0u, 0x2A9AD8u, "Стандартный. Бежит стандартно."),
                new SkinDef("instruction_man", "Мужик из инструкции", 90, "instruction_man", HeadKind.Bald, BodyKind.Human, PropKind.None, 0xF4F4F4u, 0x1A1A1Au, "Двухцветный. Всё делает по шагам."),
                new SkinDef("bag_of_bags", "Пакет с пакетами", 150, "bag_of_bags", HeadKind.BagHead, BodyKind.Wide, PropKind.Bag, 0xF5F5F0u, 0xD03A3Au, "Шуршит при каждом шаге. Молча."),
                new SkinDef("mass_pigeon", "Голубь на массе", 300, "muscle_pigeon", HeadKind.Pigeon, BodyKind.PigeonMuscle, PropKind.None, 0x8C93A6u, 0x5B6275u, "Крылья маленькие. Плечи нет."),
                new SkinDef("shrimp_mortgage", "Креветка в ипотеке", 400, "shrimp_mortgage", HeadKind.Shrimp, BodyKind.Suit, PropKind.Clipboard, 0xF08A6Au, 0x445566u, "Платёж каждый месяц. Бег каждый раунд."),
                new SkinDef("capybara_acc", "Капибара из бухгалтерии", 450, "capybara_acc", HeadKind.Capybara, BodyKind.Human, PropKind.Briefcase, 0x9A6B45u, 0x6A7F8Au, "Спокойна, как сданный квартал."),
                new SkinDef("shawarma_director", "Директор шаурмы", 500, "shawarma_director", HeadKind.Moustache, BodyKind.Wide, PropKind.Shawarma, 0xE0B090u, 0xF4F4F4u, "Руководит лавашом лично."),
                new SkinDef("mannequin_ex", "Бывший манекен", 600, "mannequin_ex", HeadKind.Mannequin, BodyKind.Suit, PropKind.None, 0xE6DCCFu, 0x2F2F2Fu, "Двигается. Иногда."),
                new SkinDef("kettle_tracksuit", "Злой чайник в спортивках", 700, "kettle_angry", HeadKind.Kettle, BodyKind.Tracksuit, PropKind.None, 0xC0C6CCu, 0x1F4FA0u, "Свистит на финише."),
                new SkinDef("three_cutlets", "Три котлеты в плаще", 800, "cutlet_trio", HeadKind.Cutlet, BodyKind.Coat, PropKind.Umbrella, 0x8A4A2Au, 0x5A4A3Au, "Притворяются одним человеком."),
                new SkinDef("next_stop", "Человек «Выйти на следующей»", 900, "next_stop", HeadKind.Bald, BodyKind.Coat, PropKind.Bag, 0xE0B090u, 0x7A2A2Au, "Уже стоит у дверей. Всегда."),
                new SkinDef("two_chairs", "Начальник двух стульев", 1100, "two_chairs", HeadKind.Bun, BodyKind.Suit, PropKind.OfficeChair, 0x5A3A2Au, 0x202030u, "Сидит на обоих. Бежит тоже."),
                new SkinDef("pullup_judge", "Судья по подтягиваниям", 1300, "trophy_judge", HeadKind.Moustache, BodyKind.Tracksuit, PropKind.Trophy, 0xE0B090u, 0xE04040u, "Сам себе не засчитывает.")
            };
        }
    }
}
