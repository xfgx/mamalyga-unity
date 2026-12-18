using System;
using System.Linq;

namespace Mamalyga.Core
{
    public sealed class RoundResult { public string roundId; public int collected, multiplier, payout, walletBefore, walletAfter; public bool alreadyCommitted; }

    public static class Economy
    {
        /// <summary>Итог = собранная за раунд мамалыга × один множитель. Зачисляется ровно один раз на roundId.</summary>
        public static RoundResult Commit(SaveService saves, RunState run, int multiplier)
        {
            var d = saves.Data;
            multiplier = Math.Max(1, Math.Min(5, multiplier));
            if (d.committedRounds.Contains(run.RoundId))
                return new RoundResult { roundId = run.RoundId, collected = d.lastCollected, multiplier = d.lastMultiplier, payout = d.lastPayout, walletBefore = d.wallet - d.lastPayout, walletAfter = d.wallet, alreadyCommitted = true };
            int payout = checked(run.Collected * multiplier);
            var r = new RoundResult { roundId = run.RoundId, collected = run.Collected, multiplier = multiplier, payout = payout, walletBefore = d.wallet };
            d.wallet += payout;
            r.walletAfter = d.wallet;
            SaveData.PushCapped(d.committedRounds, run.RoundId, SaveData.CommitMemory);
            d.lastPayout = payout; d.lastCollected = run.Collected; d.lastMultiplier = multiplier; d.lastResultRound = run.RoundId;
            saves.Save(); // одна атомарная запись: и кошелёк, и отметка о зачислении
            return r;
        }

        public static bool TryBuySkin(SaveService saves, string skinId, out string message)
        {
            var d = saves.Data; var s = SkinCatalog.Get(skinId);
            if (d.ownedSkins.Contains(s.Id)) { d.equippedSkin = s.Id; saves.Save(); message = "Надето: " + s.Name; return true; }
            if (d.wallet < s.Price) { message = "Не хватает " + (s.Price - d.wallet) + " мамалыги"; return false; }
            d.wallet -= s.Price; d.ownedSkins.Add(s.Id); d.equippedSkin = s.Id; saves.Save();
            message = "Куплено и надето: " + s.Name; return true;
        }
    }
}
