using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    [Serializable] public sealed class FirstGateRecord { public int round; public string themeA, themeB; }
    [Serializable] public sealed class SeenStamp { public string id; public int tick; }

    /// <summary>Всё, что переживает перезапуск приложения. Только поля и списки — подходит для JsonUtility.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int roundCounter;      // сколько раундов было начато
        public int seenTick;          // монотонный счётчик для LRU
        public int wallet;            // «В кошельке»

        // Скины
        public List<string> ownedSkins = new List<string> { SkinCatalog.DefaultId };
        public string equippedSkin = SkinCatalog.DefaultId;

        // Магазин «Деньги на ветер»
        public List<string> purchasedLots = new List<string>();
        public List<string> disabledLotEffects = new List<string>();
        public List<string> inventoryNotes = new List<string>();

        // Настройки
        public bool autorun = true;
        public bool quietMode;
        public float volume = 0.8f;

        // История ворот
        public List<FirstGateRecord> firstGates = new List<FirstGateRecord>();   // последние 10 раундов
        public List<string> recentPairKeys = new List<string>();                 // последние 60 пар
        public List<string> recentPairThemes = new List<string>();               // темы последних 3 пар (до 6 шт.)
        public List<SeenStamp> themeSeen = new List<SeenStamp>();
        public List<SeenStamp> characterSeen = new List<SeenStamp>();

        // История мира
        public List<string> recentLayouts = new List<string>();   // последние 5 стартов
        public List<string> recentJokes = new List<string>();     // последние 6 увиденных шуток
        public List<string> recentMountains = new List<string>();

        // Начисления: ровно один раз на раунд
        public List<string> committedRounds = new List<string>();
        public int lastPayout, lastCollected, lastMultiplier;
        public string lastResultRound;

        // Стиль игрока (скользящие средние)
        public float styleStop = 0.33f, styleSpeed = 0.33f, styleOffTrack = 0.33f;

        public const int FirstGateRounds = 10, PairMemory = 60, RecentPairsForThemes = 3, LayoutMemory = 5, JokeMemory = 6, CommitMemory = 40;

        public int StampOf(List<SeenStamp> list, string id)
        {
            for (int i = 0; i < list.Count; i++) if (list[i].id == id) return list[i].tick;
            return -1;
        }
        public void Stamp(List<SeenStamp> list, string id)
        {
            seenTick++;
            for (int i = 0; i < list.Count; i++) if (list[i].id == id) { list[i].tick = seenTick; return; }
            list.Add(new SeenStamp { id = id, tick = seenTick });
        }
        public static void PushCapped(List<string> list, string v, int cap)
        {
            list.Add(v);
            while (list.Count > cap) list.RemoveAt(0);
        }
    }
}
