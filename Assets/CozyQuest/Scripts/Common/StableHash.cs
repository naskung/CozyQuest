namespace CozyQuest
{
    /// <summary>A number made from a name, the same on every machine and every run (FNV-1a), for anything that must come out
    /// the same each time from an id: a townsfolk's day, which crop a bed grows, a crop's or a lot's look. Never change it:
    /// what is built and what happens on a day would change with it.</summary>
    public static class StableHash
    {
        /// <summary>All 32 bits.</summary>
        public static uint Full(string text)
        {
            unchecked
            {
                uint h = 2166136261;
                if (text != null) foreach (char c in text) h = (h ^ c) * 16777619;
                return h;
            }
        }
        /// <summary>Never negative: safe to take a remainder of.</summary>
        public static int Of(string text) => (int)(Full(text) & 0x7FFFFFFF);
    }
}
