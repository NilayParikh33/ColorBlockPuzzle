using System;
using System.Globalization;

namespace PrismBlocks.Core
{
    /// <summary>
    /// Deterministic SplitMix64 generator. Used instead of System.Random because System.Random's
    /// sequence for a given seed differs between Mono, IL2CPP and .NET runtimes — which would break
    /// save/resume and future seeded Daily Puzzles. State is a single ulong, so it is trivial to persist.
    /// </summary>
    public sealed class PrismRandom
    {
        public ulong State { get; set; }

        public PrismRandom(ulong seed)
        {
            State = seed;
        }

        public ulong NextULong()
        {
            ulong z = State += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>Uniform integer in [0, maxExclusive).</summary>
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            // Multiply-shift range reduction on the high 32 bits (bias is negligible for small ranges).
            ulong high = NextULong() >> 32;
            return (int)((high * (ulong)maxExclusive) >> 32);
        }

        public string SerializeState() => State.ToString("X16", CultureInfo.InvariantCulture);

        public static bool TryParseState(string text, out ulong state) =>
            ulong.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out state);
    }
}
