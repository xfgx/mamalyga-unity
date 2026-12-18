using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    /// <summary>Детерминированный ГПСЧ (xorshift64*), одинаково работает в Unity и в тестах.</summary>
    public sealed class Rng
    {
        ulong _s;
        public Rng(ulong seed) { _s = seed == 0 ? 0x9E3779B97F4A7C15UL : seed; Next(); }
        public ulong Next()
        {
            _s ^= _s >> 12; _s ^= _s << 25; _s ^= _s >> 27;
            return _s * 0x2545F4914F6CDD1DUL;
        }
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + (int)(Next() % (ulong)(maxExclusive - minInclusive));
        }
        public float Value() => (Next() >> 40) / (float)(1UL << 24);
        public float Range(float a, float b) => a + (b - a) * Value();
        public bool Chance(float p) => Value() < p;
        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];
        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = Range(0, i + 1); (list[i], list[j]) = (list[j], list[i]); }
        }
        public static ulong Mix(ulong a, ulong b)
        {
            ulong z = a + 0x9E3779B97F4A7C15UL * (b + 1);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
