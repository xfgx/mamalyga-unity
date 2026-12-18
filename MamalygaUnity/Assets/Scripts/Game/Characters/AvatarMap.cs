using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Какой аватар 100 Avatars R2 (Polygonal Mind, CC BY 4.0) играет какого персонажа. У каждого персонажа каталога свой аватар,
    /// поэтому «клонов» в шлейфе не бывает и визуально. Массовка без роли получает аватар по цвету.</summary>
    public static class AvatarMap
    {
        static readonly Dictionary<string, string> ByChar = new Dictionary<string, string>
        {
            { "chair_intercom", "102_BizDude" },
            { "drill_neighbor", "178_DOPEScrewdriver" },
            { "tax_tape", "164_PencilBeing" },
            { "muscle_pigeon", "160_ChillPenguin" },
            { "sparrow_bag", "130_FalconDude" },
            { "router_man", "115_LaloBOT" },
            { "witness_cam", "113_EyeWizard" },
            { "witness_peep", "168_EYEFighter" },
            { "witness_photo", "148_EYECleric" },
            { "box_courier", "154_CoolMail" },
            { "ex_alarm", "197_CoolBell" },
            { "ex_monday", "181_HourglassPerson" },
            { "bubble_spare", "140_BubbleBoi" },
            { "trumplin", "167_Mister_Contract" },
            { "declassified", "125_HodlerKing" },
            { "president_entr", "199_CoolMoenyBag" },
            { "fridge", "196_Cool_Fridge" },
            { "passport_man", "171_CoolDoor" },
            { "pigeon_phone", "121_Ballony" },
            { "mfc_cabinet", "183_CoolBed" },
            { "granny_chair", "104_SunFlowerPerson" },
            { "kettle_angry", "135_CoffeeMaker" },
            { "shrimp_mortgage", "120_SharkPerson" },
            { "capybara_acc", "179_CoolBunny" },
            { "bag_of_bags", "146_CoolTrash" },
            { "mannequin_ex", "111_SquareCosmonaut" },
            { "tv_anchor", "163_face" },
            { "microwave_m", "192_CoolWashingMachine" },
            { "traffic_guy", "169_CoolCone" },
            { "cone_worker", "172_ConeheadBeing" },
            { "brick_man", "152_COOLTNT" },
            { "cabbage_aunt", "150_COOLAspraragoose" },
            { "pelmen", "101_EggBoy" },
            { "bucket_kid", "153_CoolBarrel" },
            { "mailbox", "126_CoolBattery" },
            { "wall_clock", "173_CircleBoi" },
            { "cactus", "108_ChillPalm" },
            { "fish_angler", "105_GoldfishBagPerson" },
            { "stamp_clerk", "174_CylinderHead" },
            { "loaf_man", "133_CoolBaguette" },
            { "cutlet_trio", "191_CoolSteak" },
            { "sock_single", "136_SlugPerson" },
            { "calc_man", "156_COOLPIN" },
            { "dice_gambler", "187_CoolPeanut" },
            { "speaker_bro", "143_CoolGuitar" },
            { "fan_aunt", "166_CoolBroom" },
            { "lamp_poet", "165_CoolCandle" },
            { "helmet_guard", "186_CoolSword" },
            { "crown_queen", "177_MoonGirl" },
            { "bun_boss", "144_RealCake" },
            { "headphones_teen", "117_SlimRingo" },
            { "snail_courier", "182_CoolTurtle" },
            { "mitten_lost", "158_SuperICEPOP" },
            { "onion_crier", "157_AwesomeLemon" },
            { "toaster_dj", "161_CoolPancake" },
            { "broom_janitor", "131_CoolShovel" },
            { "shawarma_intern", "162_CoolTaco" },
            { "leash_walker", "118_COOLFRIES" },
            { "trophy_judge", "195_CoolShield" },
            { "balloon_girl", "110_UniconPerson" },
            { "selfie_blogger", "129_CosmicPerson" },
            { "plunger_plumber", "155_CoolPlunger" },
            { "ladle_chef", "138_CoolRamen" },
            { "megaphone_activist", "193_CoolCola" },
            { "instruction_man", "198_CoolStickman" },
        };
        static readonly (string id, Color c)[] Crowd =
        {
            ("176_CoolPoo", new Color(0.40f, 0.20f, 0.08f)),
            ("188_CoolPotato", new Color(0.89f, 0.70f, 0.43f)),
            ("189_CoolEgg", new Color(0.96f, 0.73f, 0.40f)),
            ("190_CoolCow", new Color(0.94f, 0.94f, 0.94f)),
            ("184_CoolCoconut", new Color(0.41f, 0.28f, 0.10f)),
            ("175_CoolOrange", new Color(0.97f, 0.62f, 0.07f)),
            ("147_Wonkerls", new Color(0.35f, 0.16f, 0.35f)),
            ("116_MrZurbZurb", new Color(0.43f, 0.75f, 0.43f)),
            ("122_Mowchok", new Color(0.33f, 0.58f, 0.57f)),
            ("142_CoolPan", new Color(0.15f, 0.14f, 0.14f)),
            ("139_CoolHydrant", new Color(0.71f, 0.18f, 0.11f)),
            ("134_CoolKetchup", new Color(0.78f, 0.16f, 0.16f)),
            ("185_TastySandwich", new Color(0.90f, 0.73f, 0.35f)),
            ("159_CoolDrink", new Color(0.59f, 0.90f, 0.94f)),
            ("137_CoolCan", new Color(0.66f, 0.87f, 0.11f)),
            ("141_CoolDrumstick", new Color(0.91f, 0.61f, 0.31f)),
        };
        public static bool ForCharacter(string id, out string avatar)
        {
            avatar = null;
            if (id == null) return false;
            if (id.StartsWith("av:")) { avatar = id.Substring(3); return true; }
            return ByChar.TryGetValue(id, out avatar);
        }
        public static string ForColor(Color c)
        {
            string best = Crowd[0].id; float bd = float.MaxValue;
            foreach (var e in Crowd) { float d = (e.c.r - c.r) * (e.c.r - c.r) + (e.c.g - c.g) * (e.c.g - c.g) + (e.c.b - c.b) * (e.c.b - c.b); if (d < bd) { bd = d; best = e.id; } }
            return best;
        }
    }
}
