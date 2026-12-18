using System;
using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    public sealed class LotDef
    {
        public string Id, Title, Promise, Duration;
        public LotDef(string id, string title, string promise, string duration) { Id = id; Title = title; Promise = promise; Duration = duration; }
    }

    public sealed class StoreProduct { public string id; public bool available; public string localizedPrice; public long priceMicros; public string currency; }

    /// <summary>Абстракция магазина платформы. Реальная реализация — Google Play через Unity IAP; до подключения — тестовая витрина.</summary>
    public interface IStorefront
    {
        bool IsTest { get; }
        IReadOnlyList<StoreProduct> Products { get; }
        void Purchase(string id, Action<bool, string> done);
        void Restore(Action<IEnumerable<string>> done);
    }

    /// <summary>Тестовая витрина: явно помечена, ничего не списывает.</summary>
    public sealed class TestStorefront : IStorefront
    {
        readonly List<StoreProduct> _p;
        public bool IsTest => true;
        public IReadOnlyList<StoreProduct> Products => _p;
        readonly Func<IEnumerable<string>> _owned;
        public TestStorefront(Func<IEnumerable<string>> owned)
        {
            _owned = owned;
            _p = WasteShop.Lots.Select(l => new StoreProduct { id = l.Id, available = true, localizedPrice = "0,05 $ (тест, без списаний)", priceMicros = 50000, currency = "USD" }).ToList();
        }
        public void Purchase(string id, Action<bool, string> done) => done(true, "Тестовая покупка: деньги не списаны.");
        public void Restore(Action<IEnumerable<string>> done) => done(_owned());
    }

    /// <summary>Платные шутки. Только комедийный эффект: никаких преимуществ, мамалыги, скинов и множителей.</summary>
    public static class WasteShop
    {
        public const long MaxPriceMicrosUsd = 90000; // 9 центов

        public static readonly LotDef[] Lots =
        {
            new LotDef("free_button", "Платная бесплатная кнопка", "В меню появится вторая кнопка «Бесплатно». Нажатие сообщает «Сэкономлено 0».", "навсегда"),
            new LotDef("pixel_estate", "Один пиксель недвижимости", "На экране итогов появится точка. Тап открывает свидетельство и план однокомнатной точки.", "навсегда"),
            new LotDef("pigeon_rent", "Аренда голубя на 0,7 секунды", "Голубь в галстуке молча смотрит на вас ровно 0,7 с. Пересматривать можно бесплатно.", "0,7 секунды, повтор бесплатно"),
            new LotDef("vip_air", "VIP-воздух", "Вам вручат прозрачный пакет. Ветер его унесёт. В инвентаре останется «Был воздух».", "пока дует ветер"),
            new LotDef("more_money", "Больше денег", "В магазине цифры баланса станут на 3% крупнее. Сумма останется прежней.", "навсегда, можно выключить"),
            new LotDef("second_boom", "Второй звук выстрела", "После выстрела издалека доносится тихое человеческое «пум».", "навсегда, можно выключить"),
            new LotDef("gold_pea", "Позолотить одну горошину", "В профиле появится золотая горошина «Это вообще не мамалыга».", "навсегда"),
            new LotDef("nothing_receipt", "Ничего, но с чеком", "Торжественный чек «Ничего — 1 шт. Комплектация полная». Подпись — человек из налоговой.", "навсегда")
        };
        public static LotDef Get(string id) => Lots.FirstOrDefault(l => l.Id == id);

        public enum Offer { Buy, Owned, FreeJoke, Disabled }

        /// <summary>Политика цены: показываем ровно цену магазина. Если товара нет в регионе или цена выше 9 центов (когда это можно проверить) — лот становится бесплатной шуткой, цену не поднимаем.</summary>
        public static Offer OfferFor(SaveData d, IStorefront store, string lotId, out string priceText)
        {
            priceText = "";
            if (d.purchasedLots.Contains(lotId)) return Offer.Owned;
            if (store == null) { priceText = "оплата отключена"; return Offer.Disabled; }
            var p = store.Products.FirstOrDefault(x => x.id == lotId);
            if (p == null || !p.available) { priceText = "в вашем регионе — бесплатно"; return Offer.FreeJoke; }
            if (p.currency == "USD" && p.priceMicros > MaxPriceMicrosUsd) { priceText = "бесплатно (дороже 9 центов не продаём)"; return Offer.FreeJoke; }
            priceText = p.localizedPrice; return Offer.Buy;
        }

        public static void Grant(SaveService s, string lotId)
        {
            var d = s.Data;
            if (!d.purchasedLots.Contains(lotId)) d.purchasedLots.Add(lotId);
            if (lotId == "vip_air" && !d.inventoryNotes.Contains("Был воздух")) d.inventoryNotes.Add("Был воздух");
            s.Save();
        }

        public static bool EffectOn(SaveData d, string lotId) => d.purchasedLots.Contains(lotId) && !d.disabledLotEffects.Contains(lotId);
        public static void Toggle(SaveService s, string lotId)
        {
            var d = s.Data;
            if (d.disabledLotEffects.Contains(lotId)) d.disabledLotEffects.Remove(lotId); else d.disabledLotEffects.Add(lotId);
            s.Save();
        }
    }
}
