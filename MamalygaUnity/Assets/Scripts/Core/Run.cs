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
        public int Bump() { int d = Math.Max(1, Power / 5); Power = Math.Max(1, Power - d); return d; }
        public int Jumps, Dances, Beers, Slices, Fish, Roams, Oops;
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

    /// <summary>Прокачка: пять полезных вещей, каждая понятна одним словом. Всё — только за мамалыгу.</summary>
    public enum Up { Power, Income, Magnet, Jump, Crew }
    public static class Economy
    {
        static readonly int[] Base = { 50, 50, 80, 70, 600 }; static readonly double[] Grow = { 1.22, 1.22, 1.5, 1.45, 3.0 }; public static readonly int[] Max = { 999, 999, 10, 8, 3 };
        public static int UpgradeCost(Up u, int lvl) => (int)(Math.Round(Base[(int)u] * Math.Pow(Grow[(int)u], Math.Min(lvl, 70)) / 5) * 5);
        public static float Income(int lvl) => 1f + 0.12f * lvl;
        public static int Payout(int coins, int mult, int incomeLvl, float bonus = 1) => (int)Math.Round(coins * mult * Income(incomeLvl) * bonus);
        public static float MagnetRadius(int lvl) => lvl <= 0 ? 0 : 1.0f + 0.28f * lvl;
        public static float JumpSpeed(int lvl) => 8.6f + 0.42f * lvl;
    }
}
