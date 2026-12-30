using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    public enum ItemKind { Gates, Coins, Red, Spinner, Hang, Exit, Cannon }
    public enum GigKind { Pvz, Bus, Kvass }

    public sealed class LevelItem
    {
        public ItemKind Kind; public float Z, X; public int Side;            // Side: −1 слева, +1 справа
        public GateOffer L, R;                                               // Gates
        public int N; public bool Boss;                                      // Red: число; Coins: количество
        public GigKind Gig; public float Len;                                    // Exit: длина съезда; Hang: ширина разрыва
        public float ReturnZ;                                                // Exit: куда герой вернётся
        public bool Used;
    }

    public sealed class LevelPlan
    {
        public int Number, Seed; public float Length; public int Par;        // Par — ожидаемая сила у пушки
        public readonly List<LevelItem> Items = new List<LevelItem>();
        public int CoinTotal { get { int c = 0; foreach (var i in Items) if (i.Kind == ItemKind.Coins) c += i.N; return c; } }
    }

    /// <summary>Уровень 1 повторяет ролик-референс. Дальше — генератор: каждые ~2 секунды происходит что-то новое.</summary>
    public static class LevelGenerator
    {
        public const float HalfWidth = 3.4f, Speed = 10.5f;

        public static int StartPower(int upgrade) => 5 + upgrade * 2;
        /// <summary>Прокачка, которую мы ждём от обычного игрока к этому уровню.</summary>
        public static float ExpectedStart(int level) => 5 + Math.Min(level - 1, 60) * 1.1f;

        public static LevelPlan Make(int level, int seed)
        {
            var r = new Rng(seed * 31 + level * 977);
            var p = new LevelPlan { Number = level, Seed = seed };
            float par = ExpectedStart(level);
            if (level <= 1) First(p, r, ref par); else Regular(p, r, level, ref par);
            p.Par = Math.Max(5, (int)Math.Round(par));
            return p;
        }

        static void AddGates(LevelPlan p, Rng r, float z, string l, string rr, ref float par, bool flip = false)
        {
            if (flip) (l, rr) = (rr, l);
            var it = new LevelItem { Kind = ItemKind.Gates, Z = z, L = GateCatalog.Offer(l, par, r), R = GateCatalog.Offer(rr, par, r) };
            p.Items.Add(it);
            int cur = Math.Max(1, (int)Math.Round(par)); float a = it.L.Apply(cur), b = it.R.Apply(cur);
            par = Math.Max(3, Math.Max(a, b) * 0.62f + Math.Min(a, b) * 0.38f);
        }
        static void AddCoins(LevelPlan p, float z, float x, int n) => p.Items.Add(new LevelItem { Kind = ItemKind.Coins, Z = z, X = x, N = n });
        static void AddRed(LevelPlan p, float z, float x, float n, bool boss = false) => p.Items.Add(new LevelItem { Kind = ItemKind.Red, Z = z, X = x, N = Math.Max(1, (int)Math.Round(n)), Boss = boss });

        static void First(LevelPlan p, Rng r, ref float par)
        {
            AddCoins(p, 13, 0, 5);
            AddGates(p, r, 30, "junk", "autowin", ref par);
            p.Items[p.Items.Count - 1].L.Value = 3; p.Items[p.Items.Count - 1].R.Value = 4;
            AddCoins(p, 40, 1.6f, 5);
            // «два хороших!» — и сразу съезд в ПВЗ перед самыми воротами, как в ролике
            p.Items.Add(new LevelItem { Kind = ItemKind.Exit, Z = 54, Len = 17, Side = -1, Gig = GigKind.Pvz, ReturnZ = 86 });
            AddGates(p, r, 78, "cool", "power", ref par);
            AddRed(p, 96, -1.6f, par * 0.4f); AddRed(p, 100, 1.4f, par * 0.55f);
            AddCoins(p, 106, 0, 6);
            p.Items.Add(new LevelItem { Kind = ItemKind.Hang, Z = 126, Len = 7 });
            AddCoins(p, 142, -1.8f, 5);
            AddGates(p, r, 158, "brain", "pie", ref par);
            AddRed(p, 176, 0, par * 0.7f, true);
            AddCoins(p, 182, 0, 6);
            p.Length = 202; p.Items.Add(new LevelItem { Kind = ItemKind.Cannon, Z = p.Length });
        }

        static void Regular(LevelPlan p, Rng r, int level, ref float par)
        {
            float hard = Math.Min(1f, level / 25f);
            int gates = Math.Min(7, 4 + level / 3);
            var pairs = new List<int>(); for (int i = 0; i < GateCatalog.Pairs.Length; i++) { var q = GateCatalog.Pairs[i]; if (GateCatalog.Get(q.l).MinLevel <= level && GateCatalog.Get(q.r).MinLevel <= level) pairs.Add(i); }
            r.Shuffle(pairs);
            var used = new HashSet<string>(); int pi = 0;
            int exitAfter = r.Int(1, gates - 1), hangAfter = r.Chance(0.75f) ? r.Int(1, gates) : -1; if (hangAfter == exitAfter) hangAfter = exitAfter + 1;
            GigKind gig = level == 2 ? GigKind.Bus : level == 3 ? GigKind.Kvass : (GigKind)((level + r.Int(0, 2)) % 3);
            float z = 14; AddCoins(p, z, r.Range(-1.5f, 1.5f), 5); z = 32;
            for (int g = 0; g < gates; g++)
            {
                (string l, string r) pair;
                do { pair = GateCatalog.Pairs[pairs[pi++ % pairs.Count]]; } while (pi < pairs.Count && (used.Contains(pair.l) || used.Contains(pair.r)));
                used.Add(pair.l); used.Add(pair.r);
                AddGates(p, r, z, pair.l, pair.r, ref par, r.Chance(0.5f));
                z += 13;
                if (g == exitAfter)
                {
                    p.Items.Add(new LevelItem { Kind = ItemKind.Exit, Z = z, Len = 17, Side = r.Sign, Gig = gig, ReturnZ = z + 34 });
                    AddCoins(p, z + 4, -p.Items[p.Items.Count - 1].Side * 1.8f, 5); z += 24;
                    continue; // сразу следующие ворота — их видно в момент прыжка
                }
                if (g == hangAfter) { p.Items.Add(new LevelItem { Kind = ItemKind.Hang, Z = z + 2, Len = 7 }); z += 24; AddCoins(p, z - 8, r.Range(-2f, 2f), 4); continue; }
                Filler(p, r, ref z, par, hard, g);
            }
            AddRed(p, z, 0, par * (0.55f + 0.3f * hard), true); par *= 1.12f; AddCoins(p, z + 7, 0, 6); z += 26;
            p.Length = z; p.Items.Add(new LevelItem { Kind = ItemKind.Cannon, Z = z });
        }

        static void Filler(LevelPlan p, Rng r, ref float z, float par, float hard, int g)
        {
            float side = r.Sign;
            switch (r.Int(0, 4))
            {
                case 0: // двое красных: слабый и сильный, между ними мамалыга
                    AddRed(p, z, side * 1.7f, par * r.Range(0.25f, 0.45f)); AddRed(p, z + 1, -side * 1.7f, par * r.Range(0.75f, 1.0f + 0.6f * hard)); AddCoins(p, z + 5, side * 1.7f, 5); z += 21; break;
                case 1: p.Items.Add(new LevelItem { Kind = ItemKind.Spinner, Z = z + 1, X = side * r.Range(0f, 0.6f) }); AddCoins(p, z + 5, -side * 2f, 5); z += 21; break;
                case 2: for (int i = 0; i < 3; i++) AddRed(p, z + i * 3.2f, r.Range(-2.2f, 2.2f), par * r.Range(0.15f, 0.5f + 0.2f * hard)); z += 23; break;
                default: AddCoins(p, z - 1, side * 2.2f, 5); AddCoins(p, z + 7, -side * 2.2f, 5); if (g > 0) AddRed(p, z + 6, side * 1.6f, par * r.Range(0.6f, 1.0f + 0.3f * hard)); z += 22; break;
            }
        }
    }
}
