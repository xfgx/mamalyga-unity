using System;

namespace Mamalyga.Core
{
    public enum HitResult { Won, Hurt, Dead }

    /// <summary>Одно число — сила над головой. Меньше единицы — забег окончен.</summary>
    public sealed class RunState
    {
        public int Power, Coins, Served, Knocked, Missions; public bool Dead;
        public int Debt; public float DebtZ;
        public RunState(int startPower) { Power = startPower; }

        public int ApplyGate(GateOffer o, float z)
        {
            int before = Power; Power = o.Apply(Power);
            if (o.Def.Mut == Mut.Credit) { Debt = (int)Math.Ceiling(o.Value * 0.8f); DebtZ = z + 42; }
            return Power - before;
        }
        /// <summary>Коллекторы приходят один раз; убить кредитом нельзя.</summary>
        public int CollectDebt(float z) { if (Debt <= 0 || z < DebtZ) return 0; int d = Math.Min(Debt, Power - 1); Power -= d; Debt = 0; return d; }

        public HitResult HitRed(int n)
        {
            if (Power >= n) { Power += Math.Max(1, (n + 3) / 4); Knocked++; return HitResult.Won; }
            Power -= Math.Max(1, (n + 1) / 2);
            if (Power <= 0) { Power = 0; Dead = true; return HitResult.Dead; }
            return HitResult.Hurt;
        }
        public int HitSpinner() { int d = Math.Max(1, Power / 5); Power = Math.Max(1, Power - d); return d; }
        public int AddPower(float fraction, int min) { int d = Math.Max(min, (int)Math.Round(Power * fraction)); Power += d; return d; }
    }

    /// <summary>Пушка: одно попадание в шкалу и сальто тапами.</summary>
    public static class Finish
    {
        public const int Zones = 10; public const float ZoneLen = 6f, FirstZone = 14f;
        /// <summary>accuracy 0..1 — насколько близко к центру шкалы выстрелили.</summary>
        public static float Raw(int power, int par, float accuracy, int flips)
        {
            float k = (float)Math.Sqrt(Math.Min(power / (float)Math.Max(1, par), 2.4f));
            return 1f + 4.6f * k * (0.4f + 0.6f * Math.Max(0, Math.Min(1, accuracy))) + 0.5f * Math.Min(flips, 6);
        }
        public static int Multiplier(int power, int par, float accuracy, int flips) => Math.Max(1, Math.Min(Zones, (int)Raw(power, par, accuracy, flips)));
        public static float Distance(float raw) => FirstZone + (Math.Max(1f, Math.Min(Zones + 0.6f, raw)) - 1f) * ZoneLen;
        /// <summary>Шкала: стрелка ходит туда-сюда, 1 — центр.</summary>
        public static float Accuracy(float needle01) { float d = Math.Abs(needle01 - 0.5f) * 2f; return d < 0.12f ? 1f : Math.Max(0f, 1f - (d - 0.12f) / 0.88f); }
    }

    public static class Economy
    {
        public static int UpgradeCost(int lvl) => (int)(Math.Round(50 * Math.Pow(1.22, lvl) / 5) * 5);
        public static int SkinCost(int owned) => 200 + 150 * Math.Max(0, owned - 1);
        public static float Income(int lvl) => 1f + 0.12f * lvl;
        public static int Payout(int coins, int mult, int incomeLvl) => (int)Math.Round(coins * mult * Income(incomeLvl));
    }
}
