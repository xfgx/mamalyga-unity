using System;

namespace Mamalyga.Core
{
    /// <summary>Донат, которого как бы нет: настоящих платежей в игре не существует, цена — часть шутки, товары не дают ничего полезного.
    /// Всё, что влияет на игру (скины, прокачка), покупается только за мамалыгу.</summary>
    public sealed class DonateItem { public string Id, Icon; public Tx Name, About, Price, Done; public int Color; }
    public static class DonateShop
    {
        static DonateItem D(string id, string icon, int color, string ru, string en, string aRu, string aEn, string pRu, string pEn, string dRu, string dEn) => new DonateItem { Id = id, Icon = icon, Color = color, Name = new Tx(ru, en), About = new Tx(aRu, aEn), Price = new Tx(pRu, pEn), Done = new Tx(dRu, dEn) };
        public static readonly DonateItem[] All =
        {
            D("nothing", "🫧", 0x19B4FF, "Ничего", "Nothing", "1 шт. свежее", "1 pc. fresh", "0 ₽", "$0", "Вы получили ничего. Берегите его", "You received nothing. Take care of it"),
            D("premium", "💎", 0x9B5CFF, "Ничего PREMIUM", "Nothing PREMIUM", "то же самое, но дороже", "same thing, but pricier", "0 000 ₽", "$0,000", "Премиальное ничего доставлено. Чувствуете разницу?", "Premium nothing delivered. Feel the difference?"),
            D("air", "🎈", 0x35C977, "Воздух, 0,5 л", "Air, 0.5 L", "с ароматом воздуха", "air-flavoured", "вдох", "one breath", "Вдохните. Готово. Упаковку верните", "Breathe in. Done. Please return the bottle"),
            D("vip", "👑", 0xE59A1C, "VIP-статус", "VIP Status", "на пять секунд", "for five seconds", "кивок", "a nod", "Вы VIP. Наслаждайтесь. Всё, хватит", "You are a VIP. Enjoy. Okay, that's enough"),
            D("sale", "🔥", 0xE93B4E, "Набор «Выгодно»", "MEGA Value Pack", "скидка 100% от 0", "100% off of zero", "–0 ₽", "–$0", "Вы сэкономили 0. Поздравляем", "You saved 0. Congratulations"),
            D("fast", "⏳", 0x2F7BF2, "Ускорить ожидание", "Skip the Wait", "ждать меньше, но дольше", "wait less, but longer", "10 секунд", "10 seconds", "Ожидание ускорено. Вы ждали на одно ожидание больше", "Wait skipped. You waited one extra wait"),
            D("thanks", "🙏", 0xFF6FA4, "«Спасибо»", "A \"Thank You\"", "лично от разработчика", "from the developer in person", "пожалуйста", "you're welcome", "Спасибо", "Thank you"),
            D("ads", "📺", 0x6C7A99, "Отключить рекламу", "Remove Ads", "её тут нет, но мало ли", "there are none, but still", "0 ₽ в месяц", "$0 a month", "Реклама отключена. Вот реклама об этом", "Ads removed. Here is an ad about it"),
            D("button", "👆", 0x16A79A, "Эта кнопка", "This Button", "вы её всё равно нажмёте", "you'll press it anyway", "нажать", "press", "Кнопка ваша. Нажимать можно, забрать нельзя", "The button is yours. Press it, but it stays here"),
            D("wind", "🌀", 0x5B6CFF, "Кот в мешке", "Mystery Box", "внутри мешок. кота нет", "there's a box in the box", "мяу", "meow", "Внутри был мешок поменьше", "Inside was a smaller box"),
        };
    }
}
