using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    public enum PvzQuirk { Phone, Forehead, Shaky, Tiny }

    public sealed class PvzOrder { public int Number; public int[] Boxes; public int Right; public PvzQuirk Quirk; public string Hello, Bye; }

    /// <summary>Смена в ПВЗ: пикнуть код в нужный момент → взять коробку с нужным номером → отдать.</summary>
    public sealed class PvzShift
    {
        public readonly List<PvzOrder> Orders = new List<PvzOrder>(); public int Index, Mistakes, Perfect;
        public PvzOrder Current => Index < Orders.Count ? Orders[Index] : null;
        public bool Done => Index >= Orders.Count;

        static string[] Hellos => Loc.A("скажи, пожалуйста…|мне только спросить|я без очереди|у меня там заказ|я на пять минут|паспорт дома|а у вас примерочная есть?|мне за соседа|код в телефоне, телефон дома", "tell me, please...|I only have a question|I'm skipping the line|I have an order here|just five minutes|my ID is at home|do you have a fitting room?|picking up for a neighbour|the code's on my phone, phone's at home");
        static string[] Byes => Loc.A("пакет не надо. хотя надо|это вообще не я заказывал|всё, я побежал|оставлю пять звёзд. потом|а возврат тут же?|о, пузырёчки!|тяжёлая. это точно носки?", "no bag. actually, yes bag|I didn't even order this|okay, gotta run|I'll leave five stars. later|can I return it right here?|ooh, bubble wrap!|heavy. are these really socks?");

        public PvzShift(int level, Rng r)
        {
            int n = level < 9 ? 2 : 3;
            for (int i = 0; i < n; i++)
            {
                int num = r.Int(12, 98); var o = new PvzOrder { Number = num, Right = r.Int(0, 3), Boxes = new int[3], Quirk = i == 0 ? PvzQuirk.Phone : (PvzQuirk)r.Int(0, 4) };
                int swap = num % 10 * 10 + num / 10; if (swap < 10 || swap == num) swap = num + 10 > 99 ? num - 10 : num + 10;
                int near = num + (r.Chance(0.5f) ? 1 : -1); if (near == swap) near = num + (near > num ? -1 : 1);
                int[] wrong = { swap, near }; int w = 0;
                for (int b = 0; b < 3; b++) o.Boxes[b] = b == o.Right ? num : wrong[w++];
                o.Hello = i == 0 ? Hellos[0] : Hellos[r.Int(1, Hellos.Length)]; o.Bye = r.Pick(Byes);
                Orders.Add(o);
            }
        }
        /// <summary>Скан засчитывается, когда луч на коде (центр 0, полуширина 1). Чем ближе к центру, тем лучше.</summary>
        public static bool Scan(float offset, out bool perfect) { float a = Math.Abs(offset); perfect = a < 0.35f; return a <= 1.05f; }
        public bool Give(int box) { var o = Current; if (o == null) return false; if (box != o.Right) { Mistakes++; return false; } Index++; return true; }
        public int CoinReward(bool perfect) => perfect ? 8 : 5;
    }
}
