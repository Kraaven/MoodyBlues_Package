using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Everything the dungeon can spawn. The palette holds one prefab per entry, named after it, so
    /// new entries go at the end and the builder has to run again.
    /// </summary>
    public enum PieceKind
    {
        FloorTile, FloorRocks, FloorDirt, FloorDirtRocky, FloorSpikes,
        Wall, WallCracked, WallArched, WallGated, Doorway, Pillar, Torch,
        BannerRed, BannerPattern, BannerTriple, BannerShield, BannerThin,
        BarrelSmall, BarrelLarge, BarrelStack, Keg, BoxSmall, BoxLarge, CratesStacked,
        TableLong, TableMedium, TableDecorated, Chair, Stool,
        BottleBrown, BottleGreen, CandleTriple, Candle, Trunk, ShelfCandles, Rubble, PlateFood,
        Coin, CoinChest, RelicChest, Relic,
        SkeletonMinion, SkeletonRogue, SkeletonWarrior, SkeletonGuard,
    }

    /// <summary>One thing to spawn: what, where, when, and which cells it stands on.</summary>
    public struct SpawnItem
    {
        public PieceKind Kind;
        public Vector3 Position;

        /// <summary>Degrees around Y.</summary>
        public float Yaw;

        /// <summary>Distance from the platform centre in cells. Ring n starts rising after ring n-1.</summary>
        public int Ring;

        /// <summary>Extra seconds inside the ring: floors land first, decoration last.</summary>
        public float Delay;

        /// <summary>
        /// The cells that hold this up. In the collapse it drops once both are gone. The second is -1
        /// for things that stand in a single cell.
        /// </summary>
        public int OwnerA, OwnerB;

        public bool IsSkeleton => Kind >= PieceKind.SkeletonMinion;
        public bool IsFloor => Kind <= PieceKind.FloorSpikes;

        /// <summary>Tall enough to hide the player from the camera.</summary>
        public bool IsScenery => Kind >= PieceKind.Wall && Kind <= PieceKind.BannerThin;
    }
}
