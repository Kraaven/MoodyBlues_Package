namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>The numbers of one run.</summary>
    public sealed class RunStats
    {
        public float Seconds;
        public int Coins;
        public int SkeletonsBeaten;

        public static string Clock(float seconds)
        {
            int whole = (int)seconds;
            return $"{whole / 60}:{whole % 60:00}";
        }
    }
}
