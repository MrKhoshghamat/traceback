using System;
using System.Collections.Generic;

namespace Traceback.Core
{
    public sealed class DeterministicRng
    {
        private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;

        public DeterministicRng(ulong seed)
        {
            State = seed;
        }

        public ulong State { get; set; }

        public ulong NextULong()
        {
            unchecked
            {
                State += GoldenGamma;
                ulong z = State;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException("maxExclusive", maxExclusive, "maxExclusive must be positive.");
            }

            ulong n = (ulong)maxExclusive;
            ulong limit = ulong.MaxValue - (ulong.MaxValue % n);
            ulong r;
            do
            {
                r = NextULong();
            }
            while (r >= limit);

            return (int)(r % n);
        }

        public void Shuffle<T>(IList<T> list)
        {
            if (list == null)
            {
                throw new ArgumentNullException("list");
            }

            for (int i = list.Count - 1; i >= 1; i--)
            {
                int j = NextInt(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
