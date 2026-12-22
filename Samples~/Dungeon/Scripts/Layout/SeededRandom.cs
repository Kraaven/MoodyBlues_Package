using System.Collections.Generic;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// A small PCG32 generator. System.Random and UnityEngine.Random do not promise the same numbers
    /// across versions, and a seed must always give the same dungeon.
    /// </summary>
    public sealed class SeededRandom
    {
        private const ulong Multiplier = 6364136223846793005UL;
        private const ulong Increment = 1442695040888963407UL;

        private ulong _state;

        public SeededRandom(uint seed)
        {
            _state = seed + Increment;
            NextUInt();
        }

        public uint NextUInt()
        {
            ulong old = _state;
            _state = unchecked(old * Multiplier + Increment);
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rotation = (int)(old >> 59);
            return (xorShifted >> rotation) | (xorShifted << ((32 - rotation) & 31));
        }

        /// <summary>0 inclusive to 1 exclusive.</summary>
        public float Value() => (NextUInt() >> 8) * (1f / 16777216f);

        /// <summary>min inclusive, max exclusive.</summary>
        public int Range(int min, int max) => max <= min ? min : min + (int)(NextUInt() % (uint)(max - min));

        public float Range(float min, float max) => min + (max - min) * Value();

        public bool Chance(float probability) => Value() < probability;

        public T Pick<T>(IReadOnlyList<T> list) => list[Range(0, list.Count)];

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
