using System.Collections.Generic;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>What one side of a cell looks like. Two neighbours fit when their shared sides match.</summary>
    public enum Edge : byte { Wall, Open, Corridor, Door }

    /// <summary>One rotation of a tile: what each side shows and how often the solver should pick it.</summary>
    public readonly struct TileDef
    {
        public readonly string Name;
        public readonly float Weight;
        private readonly Edge _north, _east, _south, _west;

        public TileDef(string name, Edge north, Edge east, Edge south, Edge west, float weight)
        {
            Name = name;
            _north = north;
            _east = east;
            _south = south;
            _west = west;
            Weight = weight;
        }

        /// <summary>Side 0 is north (+z), then clockwise: east (+x), south, west.</summary>
        public Edge this[int side] => side == 0 ? _north : side == 1 ? _east : side == 2 ? _south : _west;

        public bool IsRoom => Name == "room" || Name == "edge" || Name == "corner" || Name == "edgeDoor";
        public bool IsStraightCorridor => Name == "straight";
        public bool IsDeadEnd => Name == "dead";
    }

    /// <summary>
    /// The tile alphabet of the wave function collapse. There is no tile with a single open side,
    /// which is why a room is always at least two cells wide.
    /// </summary>
    public static class TileSet
    {
        /// <summary>Grid step of each side: north, east, south, west.</summary>
        public static readonly int[] StepX = { 0, 1, 0, -1 };
        public static readonly int[] StepY = { 1, 0, -1, 0 };

        /// <summary>Every distinct rotation of every tile. At most 64, so a set of them fits a ulong.</summary>
        public static readonly TileDef[] All = Build();

        public static int Opposite(int side) => (side + 2) & 3;

        private static TileDef[] Build()
        {
            var tiles = new List<TileDef>();
            // Sides are written north, east, south, west: W wall, O open, C corridor, D door.
            Add(tiles, "void", "WWWW", 1.5f);
            Add(tiles, "room", "OOOO", 3f);
            Add(tiles, "edge", "WOOO", 2f);
            Add(tiles, "corner", "WWOO", 3f);
            Add(tiles, "edgeDoor", "DOOO", 0.5f);
            Add(tiles, "straight", "CWCW", 2f);
            Add(tiles, "bend", "CCWW", 1.5f);
            Add(tiles, "tee", "CCCW", 0.5f);
            Add(tiles, "cross", "CCCC", 0.15f);
            Add(tiles, "dead", "CWWW", 0.05f);
            Add(tiles, "corrDoor", "CWDW", 1.2f);
            return tiles.ToArray();
        }

        // The weight is shared between the rotations, so a symmetric tile is not favoured over a lopsided one.
        private static void Add(List<TileDef> tiles, string name, string sides, float weight)
        {
            var rotations = new List<string>();
            for (int turn = 0; turn < 4; turn++)
            {
                string rotated = sides.Substring(4 - turn) + sides.Substring(0, 4 - turn);
                if (!rotations.Contains(rotated)) rotations.Add(rotated);
            }

            foreach (string r in rotations)
            {
                tiles.Add(new TileDef(name, Parse(r[0]), Parse(r[1]), Parse(r[2]), Parse(r[3]), weight / rotations.Count));
            }
        }

        private static Edge Parse(char c) =>
            c == 'O' ? Edge.Open : c == 'C' ? Edge.Corridor : c == 'D' ? Edge.Door : Edge.Wall;
    }
}
