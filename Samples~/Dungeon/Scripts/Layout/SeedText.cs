namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>Seeds as people see them: short readable words that hash to the same number everywhere.</summary>
    public static class SeedText
    {
        public const string Default = "OAK-7";

        private static readonly string[] Words =
        {
            "OAK", "ELM", "ASH", "FOX", "OWL", "RAVEN", "MOSS", "FERN", "IRON", "SALT", "EMBER", "FROST",
            "THORN", "WOLF", "CROW", "PINE", "RUNE", "BONE", "MIRE", "DUSK", "STAG", "PIKE", "CLAY", "VALE",
        };

        /// <summary>Upper-cased and trimmed, so "oak-7" and "OAK-7 " are the same dungeon.</summary>
        public static string Normalize(string text) =>
            string.IsNullOrWhiteSpace(text) ? Default : text.Trim().ToUpperInvariant();

        /// <summary>A new readable seed. Any number will do as entropy.</summary>
        public static string Random(int entropy)
        {
            var random = new SeededRandom(unchecked((uint)entropy));
            return random.Pick(Words) + "-" + random.Range(1, 100);
        }

        /// <summary>FNV-1a, chosen because it is tiny and stable across platforms and versions.</summary>
        public static uint Hash(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text) hash = unchecked((hash ^ c) * 16777619);
            return hash;
        }

        /// <summary>The generator seed of one attempt at a layout.</summary>
        public static uint Hash(uint seed, int attempt) => unchecked((seed ^ (uint)attempt) * 16777619 + 0x9E3779B9u * (uint)attempt);
    }
}
