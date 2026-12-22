namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>Sizes shared by the planner, the game and the prefab builder, in metres.</summary>
    public static class DungeonMetrics
    {
        /// <summary>Top surface of the floor tiles, where feet stand.</summary>
        public const float FloorY = 0.05f;

        /// <summary>From a cell edge to the face of the wall standing on it.</summary>
        public const float WallHalfThickness = 0.5f;

        /// <summary>Height of a full kit wall before the palette squashes it.</summary>
        public const float WallModelHeight = 4f;

        public const float CoinHeight = 0.7f;
        public const float RelicHeight = 2.1f;
    }
}
