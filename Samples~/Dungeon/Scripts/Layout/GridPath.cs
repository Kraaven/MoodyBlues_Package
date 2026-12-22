namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>Breadth-first search over the layout. Cheap enough to replace any navigation mesh.</summary>
    public static class GridPath
    {
        /// <summary>
        /// Fills <paramref name="distance"/> with the steps from <paramref name="from"/> to every cell
        /// reachable through open edges, and -1 elsewhere. Both arrays need one slot per cell and are
        /// supplied by the caller so that repeated searches allocate nothing.
        /// </summary>
        /// <param name="blocked">Cells that may not be entered, or null.</param>
        public static void Distances(DungeonLayout layout, int from, bool[] blocked, int[] distance, int[] queue)
        {
            for (int i = 0; i < distance.Length; i++) distance[i] = -1;

            distance[from] = 0;
            queue[0] = from;
            int head = 0, tail = 1;
            while (head < tail)
            {
                int cell = queue[head++];
                for (int side = 0; side < 4; side++)
                {
                    int next = Step(layout, cell, side);
                    if (next < 0 || distance[next] >= 0 || (blocked != null && blocked[next])) continue;
                    distance[next] = distance[cell] + 1;
                    queue[tail++] = next;
                }
            }
        }

        /// <summary>The neighbour you can walk to through this side, or -1.</summary>
        public static int Step(DungeonLayout layout, int cell, int side) =>
            layout[cell][side] == Edge.Wall ? -1 : layout.Neighbour(cell, side);

        /// <summary>The neighbour that is one step closer to where the distances were measured from, or -1.</summary>
        public static int Downhill(DungeonLayout layout, int cell, int[] distance)
        {
            for (int side = 0; side < 4; side++)
            {
                int next = Step(layout, cell, side);
                if (next >= 0 && distance[next] >= 0 && distance[next] < distance[cell]) return next;
            }
            return -1;
        }
    }
}
