namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Turns a seed into an accepted layout: solve, keep what can be reached from the start, and retry
    /// if the result is a dead end or too small. The relic goes in the furthest reachable cell, so
    /// every dungeon can be won.
    /// </summary>
    public static class DungeonGenerator
    {
        public const int MinReachableCells = 100;
        public const int MinRelicDistance = 14;
        private const int MaxAttempts = 50;

        public static DungeonLayout Generate(string seedText)
        {
            string name = SeedText.Normalize(seedText);
            DungeonLayout layout = Search(name, new DungeonLayout(1, new TileDef[1]));
            if (layout != null) return layout;

            // Never observed, but a game must not be left without a dungeon.
            var failed = new DungeonLayout(1, new TileDef[1]);
            layout = Search(SeedText.Default, failed);
            layout.SeedName = name;
            layout.UsedFallback = true;
            return layout;
        }

        // The failures of every attempt are collected on a scratch layout, then moved to the winner.
        private static DungeonLayout Search(string name, DungeonLayout failures)
        {
            uint seed = SeedText.Hash(name);
            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                if (!WfcSolver.TrySolve(DungeonLayout.GridSize, SeedText.Hash(seed, attempt), out DungeonLayout layout))
                {
                    failures.FailedAttempts.Add(AttemptFailure.DeadEnd);
                    continue;
                }

                MeasureAndTrim(layout);
                if (layout.ReachableCount < MinReachableCells || layout.MaxDistance < MinRelicDistance)
                {
                    failures.FailedAttempts.Add(AttemptFailure.TooSmall);
                    continue;
                }

                layout.Seed = seed;
                layout.SeedName = name;
                layout.FailedAttempts.AddRange(failures.FailedAttempts);
                return layout;
            }
            return null;
        }

        // Cells that cannot be reached become void, which leaves every edge next to them a wall.
        private static void MeasureAndTrim(DungeonLayout layout)
        {
            var distance = new int[layout.CellCount];
            GridPath.Distances(layout, layout.Index(layout.Start), null, distance, new int[layout.CellCount]);

            TileDef empty = TileSet.All[0];
            for (int cell = 0; cell < layout.CellCount; cell++)
            {
                layout.SetDistance(cell, distance[cell]);
                if (distance[cell] < 0)
                {
                    layout.SetTile(cell, empty);
                    continue;
                }

                layout.ReachableCount++;
                if (distance[cell] <= layout.MaxDistance) continue;
                layout.MaxDistance = distance[cell];
                layout.Relic = new UnityEngine.Vector2Int(layout.X(cell), layout.Y(cell));
            }
        }
    }
}
