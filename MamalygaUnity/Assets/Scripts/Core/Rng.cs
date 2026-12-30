using System.Collections.Generic;

namespace Mamalyga.Core
{
    /// <summary>Детерминированный генератор: один seed — один и тот же уровень на любом устройстве.</summary>
    public sealed class Rng
    {
        uint _s;
        public Rng(int seed) { _s = (uint)seed * 2654435761u + 0x9E3779B9u; if (_s == 0) _s = 1; Next(); Next(); }
        uint Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s; }
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        /// <summary>Целое из [a, b).</summary>
        public int Int(int a, int b) => b <= a ? a : a + (int)(Next() % (uint)(b - a));
        public bool Chance(float p) => Value < p;
        public int Sign => Chance(0.5f) ? -1 : 1;
        public T Pick<T>(IList<T> list) => list[Int(0, list.Count)];
        public void Shuffle<T>(IList<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = Int(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } }
    }
}
