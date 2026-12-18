using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    /// <summary>Тема ворот. Id — каноническая тема: синонимы названия, другое число, сторона или цвет не делают тему новой.</summary>
    public sealed class GateTheme
    {
        public string Id; public string[] Titles; public string[] Pool;
        public GateTheme(string id, string[] titles, params string[] pool) { Id = id; Titles = titles; Pool = pool; }
    }

    public static class GateThemes
    {
        static List<GateTheme> _all;
        public static IReadOnlyList<GateTheme> All { get { Ensure(); return _all; } }
        public static GateTheme Get(string id) { Ensure(); return _all.FirstOrDefault(t => t.Id == id); }

        static GateTheme T(string id, string a, string b, params string[] pool) => new GateTheme(id, new[] { a, b }, pool);

        static void Ensure()
        {
            if (_all != null) return;
            _all = new List<GateTheme>
            {
                T("house_chat", "из домового чата", "из чата подъезда", "chair_intercom", "drill_neighbor", "president_entr", "fan_aunt"),
                T("tax", "из налоговой", "из ФНС двора", "tax_tape", "stamp_clerk", "calc_man"),
                T("district", "с района", "с раёна", "muscle_pigeon", "sparrow_bag", "dice_gambler", "speaker_bro"),
                T("support", "техподдержка", "из поддержки", "router_man", "calc_man", "toaster_dj"),
                T("witnesses", "свидетели", "очевидцы", "witness_cam", "witness_peep", "witness_photo"),
                T("pvz", "с ПВЗ", "из пункта выдачи", "box_courier", "snail_courier", "bag_of_bags"),
                T("exes", "бывшие", "из прошлого", "ex_alarm", "ex_monday", "mannequin_ex"),
                T("spare", "запасной", "запасные", "bubble_spare", "sock_single"),
                T("press", "с пресс-подхода", "с брифинга", "trumplin", "declassified", "president_entr", "tv_anchor"),
                T("archive", "из архива", "из папки «Разное»", "declassified", "stamp_clerk", "wall_clock"),
                T("kitchen", "с кухни", "из кухни", "fridge", "kettle_angry", "microwave_m", "toaster_dj", "pelmen"),
                T("mfc", "из МФЦ", "из окна №4", "mfc_cabinet", "stamp_clerk", "passport_man", "crown_queen"),
                T("queue", "из очереди", "кто последний", "crown_queen", "granny_chair", "passport_man", "wall_clock"),
                T("clinic", "из поликлиники", "из регистратуры", "wall_clock", "fan_aunt", "onion_crier"),
                T("bank", "из банка", "из отделения", "shrimp_mortgage", "capybara_acc", "calc_man"),
                T("roadworks", "с ремонта дороги", "с вечного ремонта", "cone_worker", "brick_man", "traffic_guy"),
                T("yard", "со двора", "из песочницы", "broom_janitor", "bucket_kid", "mitten_lost", "leash_walker"),
                T("pigeons", "из голубиной качалки", "с голубятни", "muscle_pigeon", "pigeon_phone", "sparrow_bag"),
                T("tv", "из телевизора", "из вечернего эфира", "tv_anchor", "trumplin", "selfie_blogger"),
                T("bakery", "из булочной", "из пекарни", "loaf_man", "cutlet_trio", "pelmen"),
                T("lost", "из бюро находок", "из потеряшек", "sock_single", "mitten_lost", "onion_crier"),
                T("market", "с рынка", "с базара", "cabbage_aunt", "bag_of_bags", "fish_angler"),
                T("gym", "из качалки", "с турника", "brick_man", "trophy_judge", "muscle_pigeon"),
                T("night", "с ночной смены", "с ночного дежурства", "lamp_poet", "helmet_guard", "wall_clock"),
                T("delivery", "из доставки", "из экспресса", "snail_courier", "box_courier", "shawarma_intern"),
                T("security", "из охраны", "с проходной", "helmet_guard", "witness_peep", "fan_aunt"),
                T("culture", "из ДК", "из дома культуры", "lamp_poet", "toaster_dj", "crown_queen", "onion_crier"),
                T("school", "с продлёнки", "с перемены", "bucket_kid", "headphones_teen", "sock_single"),
                T("shawarma", "из шаурмичной", "из ларька у метро", "shawarma_intern", "kettle_angry", "dice_gambler"),
                T("rally", "с митинга", "с пикета", "megaphone_activist", "president_entr", "balloon_girl"),
                T("stories", "из сторис", "из рилсов", "selfie_blogger", "headphones_teen", "balloon_girl"),
                T("zhek", "из ЖЭКа", "из управляйки", "plunger_plumber", "broom_janitor", "cone_worker", "drill_neighbor"),
                T("fishing", "с рыбалки", "с пруда", "fish_angler", "leash_walker", "lamp_poet"),
                T("windowsill", "с подоконника", "из горшков", "cactus", "cabbage_aunt", "onion_crier"),
                T("lottery", "из лотереи", "из розыгрыша", "dice_gambler", "calc_man", "crown_queen"),
                T("manual", "из инструкции", "со схемы сборки", "instruction_man", "mannequin_ex", "cone_worker"),
                T("canteen", "из столовой", "с раздачи", "ladle_chef", "cutlet_trio", "pelmen", "kettle_angry"),
                T("post", "с почты", "из отделения связи", "mailbox", "snail_courier", "stamp_clerk"),
                T("elevator", "из лифта", "из застрявшего лифта", "router_man", "mailbox", "speaker_bro"),
                T("corporate", "с корпоратива", "с тимбилдинга", "toaster_dj", "bun_boss", "capybara_acc", "ex_monday"),
                T("openspace", "из опенспейса", "с планёрки", "bun_boss", "calc_man", "capybara_acc", "mfc_cabinet"),
                T("passport", "из паспортного стола", "из визового", "passport_man", "stamp_clerk", "declassified"),
                T("dispatch", "из диспетчерской", "с пульта", "pigeon_phone", "traffic_guy", "router_man"),
                T("weather", "из прогноза погоды", "с метеостанции", "tv_anchor", "balloon_girl", "fan_aunt"),
                T("roofs", "с крыши", "с чердака", "muscle_pigeon", "fish_angler", "lamp_poet"),
                T("fridge_door", "с дверцы холодильника", "с магнитиков", "fridge", "pelmen", "cutlet_trio")
            };
        }
    }
}
