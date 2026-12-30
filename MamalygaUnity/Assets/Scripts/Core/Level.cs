using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    public enum ItemKind { Gates, Coins, Red, Spinner, Hang, Exit, Cannon, Pendulum, Cross, Pad, Bridge, Quiz, Boulder, Scooter, Puddle, Disco, Wall, Ball, Traffic, Watch, Fly, Beam, Belt, Drop, Chief }
    public enum GigKind { Pvz, Bus, Kvass, Baba, Fish, Beer, Crane, Race, Penalty, Shells, Range, Bounce, Club, Rocket }
    /// <summary>Район: палитра, дома, живность, музыка.</summary>
    public enum District { Blocks, Village, Site, Park, Market, Night, Space }
    /// <summary>Закон уровня — одно правило, которое меняет весь забег.</summary>
    public enum Law { None, BigHeads, Moon, Pigeons, Snake, MamaRain, Tiny, Late, Disco, Ice, Walkers, Gold, Giants, Springs, Rush, Hungry }
    /// <summary>Скелет уровня: из чего он в основном состоит.</summary>
    public enum Layout { Classic, Gates, Crowd, Parkour, Walk, Chase, Race }
    public enum Finale { Cannon, Kick }
    public enum CoinPat { Line, Arc, Wave, Diag }

    public sealed class LevelItem
    {
        public ItemKind Kind; public float Z, X; public int Side;            // Side: −1 слева, +1 справа
        public GateOffer L, R;                                               // Gates
        public int N; public bool Boss;                                      // Red: число; Coins: количество; Cross/Pendulum/Scooter/Chief: облик; Quiz: номер вопроса; Wall: рядов; Belt: раскладка лент
        public GigKind Gig; public float Len;                                // Exit: длина съезда; Hang/Bridge: ширина разрыва; Boulder/Disco: длина участка
        public float Phase, Amp; public CoinPat Pat; public bool Used;
    }

    public sealed class LevelPlan
    {
        public int Number, Seed; public float Length; public int Par;        // Par — ожидаемая сила у пушки
        public District District; public Law Law; public Layout Layout; public Finale Finale; public float BendX, BendY, BendFreq; // изгиб мира
        public readonly List<LevelItem> Items = new List<LevelItem>(); public readonly List<string> Segments = new List<string>();
        public int CoinTotal { get { int c = 0; foreach (var i in Items) if (i.Kind == ItemKind.Coins) c += i.N; return c; } }
        public float Gravity => Law == Law.Moon ? 13f : District == District.Space ? 19f : 27f;
        public static bool IsGap(LevelItem i) => i.Kind == ItemKind.Hang || i.Kind == ItemKind.Bridge;
        public bool InGap(float z, float pad) { foreach (var i in Items) if (IsGap(i) && z > i.Z - pad && z < i.Z + i.Len + pad) return true; return false; }
        /// <summary>Ближайшая точка впереди, где можно приземлиться на дорогу: не в разрыв, не в ворота и не на пушку.</summary>
        public float SafeReturn(float z)
        {
            z = Math.Max(4, Math.Min(z, Length - 14)); for (int k = 0; k < 60; k++) { if (Ok(z)) return z; z += 1; if (z > Length - 14) break; }
            for (z = Length - 14; z > 4; z -= 1) if (Ok(z)) return z; return 4;
        }
        bool Ok(float z) { if (InGap(z, 4)) return false; foreach (var i in Items) if ((i.Kind == ItemKind.Gates || i.Kind == ItemKind.Quiz || i.Kind == ItemKind.Wall || i.Kind == ItemKind.Spinner || i.Kind == ItemKind.Pendulum) && z > i.Z - 3.6f && z < i.Z + 3 || (i.Kind == ItemKind.Chief || i.Kind == ItemKind.Watch || i.Kind == ItemKind.Traffic) && z > i.Z && z < i.Z + i.Len) return false; return true; }
    }

    /// <summary>Уровень 1 повторяет ролик-референс. Дальше — генератор: район × закон × скелет × колода сегментов.
    /// Соседние уровни всегда различаются районом, законом и скелетом, а сегмент внутри уровня не повторяется, пока не кончилась колода.</summary>
    public static class LevelGenerator
    {
        public const float Speed = 10.5f, PadAir = 1.15f, FlySpeed = 9.5f; public const int ChiefEvery = 5; /// <summary>Каждый пятый уровень кончается начальником.</summary>
        public static bool HasChief(int level) => level % ChiefEvery == 0;

        public static int StartPower(int upgrade) => 5 + upgrade * 2;
        /// <summary>Прокачка, которую мы ждём от обычного игрока к этому уровню.</summary>
        public static float ExpectedStart(int level) => 5 + Math.Min(level - 1, 60) * 1.1f;

        /// <summary>Перетасованная колода 0..n−1: повтор возможен только через круг, на стыке кругов — никогда подряд.</summary>
        public static int Deck(int seed, int salt, int n, int index)
        {
            int cyc = index / n; var a = Perm(seed, salt, n, cyc); if (cyc > 0 && n > 1) { var b = Perm(seed, salt, n, cyc - 1); if (a[0] == b[n - 1]) (a[0], a[1]) = (a[1], a[0]); } return a[index % n];
        }
        public const int Places = 14, Old = 6;
        /// <summary>Место номер index по счёту: первый круг ведут новинки, дальше — перетасованные колоды; на стыке кругов последние места не повторяются.</summary>
        public static GigKind Place(int seed, int index)
        {
            int cyc = index / Places, k = index % Places; if (cyc > 0) { var d = Perm(seed, 4, Places, cyc); { var q = Perm(seed, 4, Places, cyc - 1); if (cyc == 1) for (int i = Places - 3; i < Places; i++) q[i] = (int)Place(seed, i); for (int i = 0; i < 3; i++) for (int j = Places - 3; j < Places; j++) if (d[i] == q[j]) for (int t = 5; t < Places - 3; t++) { bool near = false; for (int u = Places - 3; u < Places; u++) near |= d[t] == q[u]; if (!near) { (d[i], d[t]) = (d[t], d[i]); break; } } } return (GigKind)d[k]; }
            var fresh = Perm(seed, 5, Places - Old, 0); var old = Perm(seed, 6, Old, 0); const string order = "NNNONONNONONOO"; int a = 0, b = 0; for (int i = 0; i < k; i++) if (order[i] == 'N') a++; else b++; return order[k] == 'N' ? (GigKind)(Old + fresh[a]) : (GigKind)old[b];
        }
        static int[] Perm(int seed, int salt, int n, int cyc) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = i; new Rng(seed * 131 + salt * 7919 + cyc * 104729).Shuffle(a); return a; }

        public static LevelPlan Make(int level, int seed)
        {
            var r = new Rng(seed * 31 + level * 977); var p = new LevelPlan { Number = level, Seed = seed }; float par = ExpectedStart(level);
            if (level <= 1) First(p, r, ref par); else Regular(p, r, level, seed, ref par);
            p.Par = Math.Max(5, (int)Math.Round(par)); return p;
        }

        static void AddGates(LevelPlan p, Rng r, float z, string l, string rr, ref float par, bool flip = false)
        {
            if (flip) (l, rr) = (rr, l);
            var it = new LevelItem { Kind = ItemKind.Gates, Z = z, L = GateCatalog.Offer(l, par, r), R = GateCatalog.Offer(rr, par, r) };
            p.Items.Add(it);
            int cur = Math.Max(1, (int)Math.Round(par)); float a = it.L.Apply(cur), b = it.R.Apply(cur);
            par = Math.Max(3, Math.Max(a, b) * 0.62f + Math.Min(a, b) * 0.38f);
        }
        static LevelItem Coins(LevelPlan p, float z, float x, int n, CoinPat pat = CoinPat.Line, float amp = 0) { var i = new LevelItem { Kind = ItemKind.Coins, Z = z, X = x, N = n, Pat = pat, Amp = amp }; p.Items.Add(i); return i; }
        static void Red(LevelPlan p, float z, float x, float n, bool boss = false) => p.Items.Add(new LevelItem { Kind = ItemKind.Red, Z = z, X = x, N = Math.Max(1, (int)Math.Round(n)), Boss = boss });
        static LevelItem Put(LevelPlan p, ItemKind k, float z, float x = 0, float len = 0, int n = 0) { var i = new LevelItem { Kind = k, Z = z, X = x, Len = len, N = n }; p.Items.Add(i); return i; }

        static void First(LevelPlan p, Rng r, ref float par)
        {
            p.District = District.Blocks; p.Layout = Layout.Classic; p.BendY = -0.0009f; p.BendFreq = 0.02f;
            Coins(p, 13, 0, 5); AddGates(p, r, 30, "sack", "autowin", ref par); p.Items[p.Items.Count - 1].L.Value = 3; p.Items[p.Items.Count - 1].R.Value = 4;
            Coins(p, 40, 1.6f, 5);
            // съезд в ПВЗ перед самыми воротами: можно и мимо пробежать
            p.Items.Add(new LevelItem { Kind = ItemKind.Exit, Z = 54, Len = 17, Side = -1, Gig = GigKind.Pvz });
            AddGates(p, r, 78, "cool", "power", ref par); Red(p, 96, -1.6f, par * 0.4f); Red(p, 100, 1.4f, par * 0.55f); Coins(p, 106, 0, 6);
            Put(p, ItemKind.Hang, 126, 0, 7); Coins(p, 142, -1.8f, 5); AddGates(p, r, 158, "brain", "pie", ref par);
            Put(p, ItemKind.Disco, 168, 0, 10); Red(p, 192, 0, par * 0.7f, true); Coins(p, 198, 0, 6); p.Length = 218; Put(p, ItemKind.Cannon, p.Length);
        }

        // ================================================================= сегменты
        sealed class Ctx { public LevelPlan P; public Rng R; public float Z, Par, Hard; public int Level; }
        sealed class Seg { public string Id; public int Min; public Action<Ctx> Go; public Func<Ctx, float> W; }
        static Seg S(string id, int min, Func<Ctx, float> w, Action<Ctx> go) => new Seg { Id = id, Min = min, W = w, Go = go };
        static float On(bool c, float a, float b = 1) => c ? a : b;

        static readonly Seg[] Segs =
        {
            S("pair", 1, c => On(c.P.Layout == Layout.Crowd, 2), c => { float s = c.R.Sign; Red(c.P, c.Z, s * 1.7f, c.Par * c.R.Range(0.25f, 0.45f)); Red(c.P, c.Z + 1, -s * 1.7f, c.Par * c.R.Range(0.75f, 1.0f + 0.6f * c.Hard)); Coins(c.P, c.Z + 5, s * 1.7f, 5); c.Z += 20; }),
            S("spinner", 1, c => On(c.P.District == District.Park, 2), c => { float s = c.R.Sign; Put(c.P, ItemKind.Spinner, c.Z + 1, s * c.R.Range(0f, 0.6f)); Coins(c.P, c.Z + 5, -s * 2f, 5); c.Z += 20; }),
            S("trio", 1, c => On(c.P.Layout == Layout.Crowd, 2.5f), c => { for (int i = 0; i < 3; i++) Red(c.P, c.Z + i * 3.2f, c.R.Range(-2.2f, 2.2f), c.Par * c.R.Range(0.15f, 0.5f + 0.2f * c.Hard)); c.Z += 22; }),
            S("slalom", 1, c => 1, c => { Coins(c.P, c.Z - 1, 0, 11, CoinPat.Wave, 2.2f); Red(c.P, c.Z + 9, c.R.Sign * 2.4f, c.Par * c.R.Range(0.5f, 1.0f + 0.3f * c.Hard)); c.Z += 25; }),
            S("queue", 2, c => On(c.P.Layout == Layout.Crowd, 3, On(c.P.District == District.Market, 2)), c => { float x = c.R.Range(-2f, 2f); for (int i = 0; i < 7; i++) Red(c.P, c.Z + i * 1.5f, x + 0.25f * (float)Math.Sin(i * 2.1f), Math.Max(1, c.Par * 0.04f * (1 + i))); Coins(c.P, c.Z + 14, x, 4); c.Z += 26; }),
            S("pendulum", 2, c => On(c.P.Layout == Layout.Parkour, 2), c => { int k = c.R.Int(0, 3); for (int i = 0; i < 3; i++) { var q = Put(c.P, ItemKind.Pendulum, c.Z + 2 + i * 6, 0, 0, k); q.Phase = i * 2.1f; } Coins(c.P, c.Z + 3, c.R.Range(-1.5f, 1.5f), 8); c.Z += 24; }),
            S("cross", 2, c => On(c.P.Law == Law.Walkers, 5, On(c.P.District == District.Village, 2.5f)), c => { for (int i = 0; i < 3; i++) { var q = Put(c.P, ItemKind.Cross, c.Z + 1 + i * 6.5f, 0, 0, c.R.Int(0, 8)); q.Phase = c.R.Range(0, 6); q.Amp = c.R.Range(0.7f, 1.15f); } Coins(c.P, c.Z + 3, c.R.Range(-2f, 2f), 7); c.Z += 25; }),
            S("pads", 2, c => On(c.P.Layout == Layout.Parkour, 3), c => { float x = c.R.Range(-1.6f, 1.6f); Put(c.P, ItemKind.Pad, c.Z + 1, x); Coins(c.P, c.Z + 1.6f, x, 7, CoinPat.Arc); for (int i = 0; i < 3; i++) Red(c.P, c.Z + 5.2f + i, -2 + i * 2, c.Par * c.R.Range(1.0f, 1.5f)); c.Z += 24; }),
            S("pads2", 4, c => On(c.P.Layout == Layout.Parkour, 3), c => { float x = -1.6f * c.R.Sign; for (int k = 0; k < 2; k++) { Put(c.P, ItemKind.Pad, c.Z + 1 + k * 15, x); Coins(c.P, c.Z + 1.6f + k * 15, x, 7, CoinPat.Arc); x = -x; } c.Z += 34; }),
            S("bridge", 2, c => On(c.P.Layout == Layout.Parkour, 3), c => { float x = c.R.Range(-2f, 2f); Coins(c.P, c.Z - 3, x, 3); var q = Put(c.P, ItemKind.Bridge, c.Z + 3, x, 13); if (c.R.Chance(0.5f)) { q.N = 2; q.X = 1.9f * c.R.Sign; Coins(c.P, c.Z + 5, -q.X, 5); } else { q.N = 1; Coins(c.P, c.Z + 5, x, 5); } c.Z += 24; }),
            S("hang", 1, c => On(c.P.Layout == Layout.Parkour, 2), c => { Put(c.P, ItemKind.Hang, c.Z + 2, 0, 7); Coins(c.P, c.Z + 15, c.R.Range(-2f, 2f), 4); c.Z += 24; }),
            S("quiz", 2, c => 1.3f, c => { var q = Put(c.P, ItemKind.Quiz, c.Z + 6, 0, 0, c.R.Int(0, Quiz.All.Length)); q.Phase = c.R.Int(0, 3); Coins(c.P, c.Z - 2, 0, 4); c.Par *= 1.12f; c.Z += 19; }),
            S("boulder", 3, c => On(c.P.Layout == Layout.Chase, 4), c => { Put(c.P, ItemKind.Boulder, c.Z, 0, 34); Coins(c.P, c.Z + 5, 0, 13, CoinPat.Wave, 1.9f); Put(c.P, ItemKind.Puddle, c.Z + 14, c.R.Range(-2f, 2f)); c.Z += 40; }),
            S("scooter", 2, c => On(c.P.Layout == Layout.Race, 4), c => { Put(c.P, ItemKind.Scooter, c.Z, c.R.Range(-1f, 1f)); for (int i = 0; i < 8; i++) Red(c.P, c.Z + 12 + i * 5, c.R.Range(-2.4f, 2.4f), Math.Max(1, c.Par * c.R.Range(0.2f, 1.6f))); Coins(c.P, c.Z + 14, 0, 12, CoinPat.Wave, 1.6f); c.Z += 60; }),
            S("puddles", 2, c => On(c.P.Law == Law.Ice, 0.3f), c => { float s = c.R.Sign; for (int i = 0; i < 3; i++) Put(c.P, ItemKind.Puddle, c.Z + 1 + i * 5, (i % 2 == 0 ? s : -s) * c.R.Range(0.6f, 2.0f)); Coins(c.P, c.Z, 0, 9, CoinPat.Wave, 2.4f); c.Z += 21; }),
            S("disco", 1, c => On(c.P.Law == Law.Disco, 4), c => { Put(c.P, ItemKind.Disco, c.Z, 0, 10); Red(c.P, c.Z + 16, -1.8f, c.Par * 0.5f); Red(c.P, c.Z + 18, 1.8f, c.Par * 0.6f); c.Z += 29; }),
            S("wall", 1, c => On(c.P.Layout == Layout.Race, 2, 1.2f), c => { Put(c.P, ItemKind.Wall, c.Z + 5, 0, 0, 1); Coins(c.P, c.Z + 7, c.R.Range(-1f, 1f), 4); if (c.Level > 4) { Put(c.P, ItemKind.Wall, c.Z + 14, 0, 0, 2); c.Z += 9; } c.Z += 18; }),
            S("ball", 3, c => On(c.P.District == District.Park || c.P.District == District.Blocks, 2), c => { Put(c.P, ItemKind.Ball, c.Z + 2, 0); for (int i = 0; i < 6; i++) Red(c.P, c.Z + 11 + i / 3 * 2.4f, -2 + i % 3 * 2, c.Par * c.R.Range(0.5f, 1.2f)); Coins(c.P, c.Z + 18, 0, 5); c.Z += 31; }),
            S("traffic", 3, c => On(c.P.Law == Law.Rush, 6, On(c.P.District == District.Night || c.P.District == District.Blocks, 2)), c => { Put(c.P, ItemKind.Traffic, c.Z, 0, 46); Coins(c.P, c.Z + 6, 0, 9, CoinPat.Wave, 2.2f); c.Z += 52; }),
            S("watch", 3, c => On(c.P.Law == Law.Pigeons, 4, 1.4f), c => { Put(c.P, ItemKind.Watch, c.Z, 0, 34, c.R.Int(0, 3)); Coins(c.P, c.Z + 6, c.R.Range(-2f, 2f), 6); Coins(c.P, c.Z + 20, c.R.Range(-2f, 2f), 5); c.Z += 44; }),
            S("fly", 2, c => On(c.P.Law == Law.Moon, 3, 1.5f), c => { Put(c.P, ItemKind.Fly, c.Z, 0, 46); c.Z += 60; }),
            S("beam", 4, c => On(c.P.District == District.Space, 4), c => { Put(c.P, ItemKind.Beam, c.Z + 2, c.R.Range(-1.6f, 1.6f), 34); Coins(c.P, c.Z + 8, c.R.Range(-2f, 2f), 7); Red(c.P, c.Z + 26, -1.6f, c.Par * 0.8f); Red(c.P, c.Z + 28, 1.6f, c.Par * 0.6f); c.Z += 42; }),
            S("belt", 2, c => On(c.P.District == District.Site || c.P.District == District.Market, 2), c => { Put(c.P, ItemKind.Belt, c.Z, 0, 24, c.R.Int(0, 6)); c.Z += 34; }),
            S("drop", 3, c => On(c.P.District == District.Site, 3, On(c.P.Law == Law.Late, 2)), c => { Put(c.P, ItemKind.Drop, c.Z, 0, 36, c.R.Int(0, 4)); Coins(c.P, c.Z + 5, 0, 12, CoinPat.Wave, 2.3f); c.Z += 43; }),
            S("ride", 3, c => On(c.P.District == District.Village, 3), c => { Put(c.P, ItemKind.Scooter, c.Z, c.R.Range(-1f, 1f), 0, 1 + c.R.Int(0, 4)); for (int i = 0; i < 3; i++) { Red(c.P, c.Z + 12 + i * 8, -1.9f, c.Par * c.R.Range(0.3f, 1.7f)); Red(c.P, c.Z + 13 + i * 8, 1.9f, c.Par * c.R.Range(0.3f, 1.7f)); } Coins(c.P, c.Z + 12, 0, 14); c.Z += 56; }),
            S("diag", 1, c => 1, c => { float s = c.R.Sign; Coins(c.P, c.Z, -2.4f * s, 9, CoinPat.Diag, 4.8f * s); var q = Put(c.P, ItemKind.Cross, c.Z + 8, 0, 0, c.R.Int(0, 8)); q.Phase = c.R.Range(0, 6); q.Amp = 0.8f; c.Z += 22; }),
        };
        public static int SegmentKinds => Segs.Length;

        /// <summary>Значение колоды для уровня; первый и второй уровень можно закрепить, соседи всё равно не совпадут.</summary>
        static int Theme(int seed, int salt, int n, int level, int first, int second)
        {
            if (level <= 1) return first; if (level == 2 && second >= 0) return second; int v = Deck(seed, salt, n, level - 2); if (level > 3) return v; int prev = Theme(seed, salt, n, level - 1, first, second), next = Deck(seed, salt, n, level - 1); while (v == prev || v == next) v = (v + 1) % n; return v;
        }

        static void Regular(LevelPlan p, Rng r, int level, int seed, ref float par0)
        {
            var c = new Ctx { P = p, R = r, Par = par0, Level = level, Hard = Math.Min(1f, level / 25f) }; int ix = level - 2;
            p.District = (District)Theme(seed, 1, 7, level, 0, -1); p.Layout = (Layout)Theme(seed, 2, 7, level, 0, (int)Layout.Walk); p.Law = (Law)Theme(seed, 3, 16, level, 0, (int)Law.MamaRain); p.Finale = (Finale)((level + 1) % 2);
            bool snake = p.Law == Law.Snake; float bend = snake ? 0.0042f : r.Range(0.0006f, 0.0021f); p.BendX = bend * r.Sign; p.BendY = r.Chance(0.72f) ? -r.Range(0.0005f, 0.0024f) : r.Range(0.0003f, 0.0010f); p.BendFreq = r.Range(0.014f, snake ? 0.034f : 0.026f);

            int gates = p.Layout switch { Layout.Gates => 7, Layout.Walk => 3, Layout.Crowd => 4, Layout.Classic => 5, _ => 4 }; int per = p.Layout == Layout.Gates ? 0 : p.Layout == Layout.Walk || p.Layout == Layout.Parkour || p.Layout == Layout.Crowd ? 2 : 1;
            var pairs = new List<int>(); for (int i = 0; i < GateCatalog.Pairs.Length; i++) { var q = GateCatalog.Pairs[i]; if (GateCatalog.Get(q.l).MinLevel <= level && GateCatalog.Get(q.r).MinLevel <= level) pairs.Add(i); }
            r.Shuffle(pairs); var used = new HashSet<string>(); int pi = 0;
            var deck = new List<Seg>(); int exits = p.Layout == Layout.Walk ? 3 : 2; int ex = 0, side = r.Sign; float lastExit = -99; GigKind g1 = level == 2 ? GigKind.Baba : Place(seed, ix * 2 - 2), g2 = level == 2 ? GigKind.Pvz : Place(seed, ix * 2 - 1), g3 = level == 2 ? GigKind.Beer : Place(seed, ix * 2 + 5); for (int k = 6; g3 == g1 || g3 == g2; k++) g3 = Place(seed, ix * 2 + k); // третье место — из тех, что ещё впереди
            Coins(p, 14, r.Range(-1.5f, 1.5f), 5); c.Z = 30;
            for (int g = 0; g < gates; g++)
            {
                (string l, string r) pair; do { pair = GateCatalog.Pairs[pairs[pi++ % pairs.Count]]; } while (pi < pairs.Count && (used.Contains(pair.l) || used.Contains(pair.r)));
                used.Add(pair.l); used.Add(pair.r); AddGates(p, r, c.Z, pair.l, pair.r, ref c.Par, r.Chance(0.5f)); c.Z += p.Layout == Layout.Gates ? 15 : 12;
                if (ex < exits && c.Z - lastExit > 46 && (g >= 1 || p.Layout == Layout.Walk)) // съезд: дорога рядом свободна, чтобы спокойно свернуть
                {
                    p.Items.Add(new LevelItem { Kind = ItemKind.Exit, Z = c.Z, Len = 15, Side = side, Gig = ex == 0 ? g1 : ex == 1 ? g2 : g3 });
                    lastExit = c.Z; Coins(p, c.Z + 3, -side * 1.8f, 5); side = -side; ex++; c.Z += 18;
                }
                for (int k = 0; k < per + (p.Layout == Layout.Gates && g % 3 == 2 ? 1 : 0); k++) Draw(deck, c);
            }
            if (p.Layout == Layout.Race || p.Layout == Layout.Chase || p.Layout == Layout.Classic) Draw(deck, c);
            while (c.Z < 190) Draw(deck, c);
            if (HasChief(level)) { Put(p, ItemKind.Chief, c.Z, 0, 112, (level / ChiefEvery - 1) % 4); Coins(p, c.Z + 8, 0, 6, CoinPat.Wave, 1.8f); c.Z += 124; c.Par *= 1.2f; } else { Red(p, c.Z, 0, c.Par * (0.55f + 0.3f * c.Hard), true); c.Par *= 1.12f; Coins(p, c.Z + 7, 0, 6); c.Z += 26; } float end = c.Z; foreach (var i in p.Items) if (i.Kind == ItemKind.Exit) end = Math.Max(end, i.Z + 47); // дом у съезда не попадает под пушку
            p.Length = end; Put(p, ItemKind.Cannon, end); par0 = c.Par;
        }

        static void Draw(List<Seg> used, Ctx c)
        {
            if (used.Count >= 20) used.RemoveRange(0, 8); float sum = 0; var fit = new List<(Seg s, float w)>(); foreach (var s in Segs) if (s.Min <= c.Level && !used.Contains(s)) { float w = Math.Max(0.01f, s.W(c)); if (c.Level < 6 && s.Min == c.Level) w *= 4; sum += w; fit.Add((s, w)); } // новинка уровня почти наверняка попадётся
            float k = c.R.Value * sum; var pick = fit[fit.Count - 1].s; foreach (var (s, w) in fit) { if ((k -= w) <= 0) { pick = s; break; } } used.Add(pick); c.P.Segments.Add(pick.Id); pick.Go(c);
        }

        // ================================================================= названия
        static readonly Tx[] DistrictNames = { new Tx("Спальный район", "The Blocks"), new Tx("Деревня", "The Village"), new Tx("Стройка", "Construction Site"), new Tx("Парк аттракционов", "Fun Park"), new Tx("Рынок", "The Market"), new Tx("Ночной город", "Night City"), new Tx("Луна (почему-то)", "The Moon (somehow)") };
        static readonly Tx[] LawNames =
        {
            new Tx("закона нет. бегай", "no law. just run"), new Tx("у всех большая голова", "everyone has a big head"), new Tx("гравитацию отключили за долги", "gravity was cut off. unpaid bills"), new Tx("голуби захватили район", "pigeons run this place"), new Tx("дорогу строил Серёга", "road built by Serge"),
            new Tx("местами дождь из мамалыги", "partly cloudy with mamalyga"), new Tx("клиенты сели при стирке", "customers shrank in the wash"), new Tx("мы опаздываем", "we are late"), new Tx("танцуют все", "everybody dances"), new Tx("пол помыли", "wet floor"), new Tx("перебегают где хотят", "jaywalking is a sport"), new Tx("золотая мамалыга, всё ×2", "golden mamalyga, all ×2"), new Tx("приехали большие люди", "the big guys are here"), new Tx("дорогу перетянули батутом", "the road is a trampoline"), new Tx("понедельник. все на работу", "it is Monday. rush hour"), new Tx("никто не завтракал", "nobody had breakfast"),
        };
        public static string Name(District d) => DistrictNames[(int)d]; public static string Name(Law l) => LawNames[(int)l];
    }

    /// <summary>Викторина на бегу: правильны все ответы, но комментатор этого не скажет.</summary>
    public static class Quiz
    {
        public sealed class Q { public Tx Ask; public Tx[] A; }
        static Q M(string ru, string en, string aRu, string aEn) { var r = aRu.Split('|'); var e = aEn.Split('|'); return new Q { Ask = new Tx(ru, en), A = new[] { new Tx(r[0], e[0]), new Tx(r[1], e[1]), new Tx(r[2], e[2]) } }; }
        public static readonly Q[] All =
        {
            M("Сколько будет 2+2?", "What is 2+2?", "4|рыба|ну где-то 5", "4|fish|like, 5-ish"), M("Кто ты?", "Who are you?", "курьер|синий|кто спрашивает?", "a courier|blue|who's asking?"),
            M("Что такое мамалыга?", "What is mamalyga?", "каша|хлеб|смысл жизни", "porridge|bread|meaning of life"), M("Где вторая посылка?", "Where's the other parcel?", "у соседа|какая вторая|съел", "neighbour has it|what other one|ate it"),
            M("Какой сегодня день?", "What day is it?", "понедельник|опять|четвергица", "Monday|again|Thurnesday"), M("Голуби — это…", "Pigeons are...", "птицы|начальство|дроны", "birds|management|drones"),
            M("Чем режут мамалыгу?", "What cuts mamalyga?", "ниткой|взглядом|налогами", "a thread|a stare|taxes"), M("Ты закрыл дверь?", "Did you lock the door?", "да|нет|какую дверь", "yes|no|what door"),
            M("Почему небо?", "Why is the sky?", "потому что|синее|да", "because|blue|yes"), M("Сколько вешать?", "How much to weigh?", "полкило|всё|меня не надо", "half a kilo|all of it|not me"),
            M("Кто съел пирожок?", "Who ate the pie?", "не я|дед|пирожок сам", "not me|grandpa|the pie did"), M("Пароль от вайфая?", "The wifi password?", "12345678|спроси у бати|на холодильнике", "12345678|ask dad|on the fridge"),
        };
    }
}
