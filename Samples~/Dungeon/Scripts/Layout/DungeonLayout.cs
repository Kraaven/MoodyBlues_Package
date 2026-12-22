using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>Why a layout attempt was thrown away.</summary>
    public enum AttemptFailure { DeadEnd, TooSmall }

    /// <summary>
    /// A finished dungeon map as plain data: one tile per cell and each cell's distance from the start.
    /// Walls live on the edges between cells, so two neighbours only have to agree about one edge.
    /// Cell (0,0) is the south-west corner and the platform is in the middle, at the world origin.
    /// </summary>
    public sealed class DungeonLayout
    {
        public const int GridSize = 17;
        public const float CellSize = 4f;

        private readonly TileDef[] _tiles;
        private readonly int[] _distance;

        public DungeonLayout(int size, TileDef[] tiles)
        {
            Size = size;
            _tiles = tiles;
            _distance = new int[size * size];
            Start = new Vector2Int(size / 2, size / 2);
            Relic = Start;
        }

        public int Size { get; }
        public int CellCount => Size * Size;
        public Vector2Int Start { get; }

        /// <summary>The reachable cell with the longest walk from the start.</summary>
        public Vector2Int Relic { get; set; }

        public uint Seed { get; set; }
        public string SeedName { get; set; }

        /// <summary>One entry per rejected attempt, so the game can report the retries.</summary>
        public List<AttemptFailure> FailedAttempts { get; } = new List<AttemptFailure>();

        /// <summary>True when no attempt passed and the built-in seed was used instead.</summary>
        public bool UsedFallback { get; set; }

        public int ReachableCount { get; set; }
        public int MaxDistance { get; set; }

        public TileDef this[int x, int y] => _tiles[Index(x, y)];
        public TileDef this[int cell] => _tiles[cell];

        public void SetTile(int cell, TileDef tile) => _tiles[cell] = tile;

        public int Index(int x, int y) => y * Size + x;
        public int Index(Vector2Int cell) => Index(cell.x, cell.y);
        public int X(int cell) => cell % Size;
        public int Y(int cell) => cell / Size;
        public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size;

        /// <summary>Steps from the start, or -1 if the cell cannot be reached.</summary>
        public int Distance(int cell) => _distance[cell];

        public void SetDistance(int cell, int steps) => _distance[cell] = steps;

        public bool IsReachable(int cell) => _distance[cell] >= 0;

        public Edge EdgeAt(int x, int y, int side) => _tiles[Index(x, y)][side];

        /// <summary>The cell on the other side of an edge, or -1 outside the grid.</summary>
        public int Neighbour(int cell, int side)
        {
            int x = X(cell) + TileSet.StepX[side], y = Y(cell) + TileSet.StepY[side];
            return Contains(x, y) ? Index(x, y) : -1;
        }

        /// <summary>The pinned 3x3 cells in the middle, which the scene itself provides.</summary>
        public bool IsPlatform(int x, int y) => IsPlatformCell(Size, x, y);
        public bool IsPlatform(int cell) => IsPlatformCell(Size, X(cell), Y(cell));

        public static bool IsPlatformCell(int size, int x, int y)
        {
            int centre = size / 2;
            return x >= centre - 1 && x <= centre + 1 && y >= centre - 1 && y <= centre + 1;
        }

        public Vector3 CellCentre(int x, int y) =>
            new Vector3((x - Size / 2) * CellSize, 0f, (y - Size / 2) * CellSize);

        public Vector3 CellCentre(int cell) => CellCentre(X(cell), Y(cell));

        /// <summary>The cell under a world position, clamped to the grid.</summary>
        public int CellAt(Vector3 position)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(position.x / CellSize) + Size / 2, 0, Size - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(position.z / CellSize) + Size / 2, 0, Size - 1);
            return Index(x, y);
        }
    }
}
