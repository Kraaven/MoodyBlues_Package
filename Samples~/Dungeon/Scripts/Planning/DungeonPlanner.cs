using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Turns a layout into a flat list of things to spawn, before anything spawns. Architecture is in
    /// this file, contents in DungeonPlanner.Contents.cs. Uses the layout's seed, so the same seed
    /// gives the same dungeon down to the last coin.
    /// </summary>
    public sealed partial class DungeonPlanner
    {
        private const float TorchHeight = 1.35f;

        private readonly DungeonLayout _layout;
        private readonly SeededRandom _random;
        private readonly List<SpawnItem> _items = new List<SpawnItem>(900);

        // The wall or doorway standing on each side of each cell, as an index into _items, or -1.
        private readonly int[] _wallOnSide;

        private DungeonPlanner(DungeonLayout layout)
        {
            _layout = layout;
            _random = new SeededRandom(layout.Seed ^ 0x5EED1E55u);
            _wallOnSide = new int[layout.CellCount * 4];
            for (int i = 0; i < _wallOnSide.Length; i++) _wallOnSide[i] = -1;
        }

        public static List<SpawnItem> Plan(DungeonLayout layout)
        {
            var planner = new DungeonPlanner(layout);
            planner.PlaceWalls();
            planner.PlacePillars();
            planner.PlaceTorches();
            planner.PlaceContents();
            planner.PlaceFloors(); // last, because spikes take the place of a floor
            return planner._items;
        }

        private void PlaceWalls()
        {
            for (int cell = 0; cell < _layout.CellCount; cell++)
            {
                for (int side = 0; side < 4; side++)
                {
                    // Every edge belongs to two cells. Only one of them builds it.
                    int other = _layout.Neighbour(cell, side);
                    if (side >= 2 && other >= 0) continue;

                    bool here = _layout.IsReachable(cell);
                    bool there = other >= 0 && _layout.IsReachable(other);
                    if (!here && !there) continue;

                    Edge edge = _layout[cell][side];
                    if (edge != Edge.Wall && edge != Edge.Door) continue;

                    PieceKind kind = edge == Edge.Door ? PieceKind.Doorway : PickWall(here && there);
                    _wallOnSide[cell * 4 + side] = _items.Count;
                    if (other >= 0) _wallOnSide[other * 4 + TileSet.Opposite(side)] = _items.Count;

                    Vector3 midpoint = _layout.CellCentre(cell) + SideDirection(side) * (DungeonLayout.CellSize / 2f);
                    Add(kind, midpoint, side % 2 == 0 ? 0f : 90f, here ? cell : other, here && there ? other : -1, 0.03f);
                }
            }
        }

        private PieceKind PickWall(bool inside)
        {
            float roll = _random.Value();
            if (roll < 0.10f) return PieceKind.WallCracked;
            if (roll < 0.20f) return PieceKind.WallArched;
            // A gate on the outside would lead nowhere but the void.
            if (roll < 0.25f && inside) return PieceKind.WallGated;
            return PieceKind.Wall;
        }

        // A pillar hides the joint wherever walls end, turn or meet. Two walls in a straight line need none.
        private void PlacePillars()
        {
            int size = _layout.Size;
            for (int cornerX = 0; cornerX <= size; cornerX++)
            {
                for (int cornerY = 0; cornerY <= size; cornerY++)
                {
                    bool north = HasWall(cornerX - 1, cornerY, 1) || HasWall(cornerX, cornerY, 3);
                    bool south = HasWall(cornerX - 1, cornerY - 1, 1) || HasWall(cornerX, cornerY - 1, 3);
                    bool east = HasWall(cornerX, cornerY - 1, 0) || HasWall(cornerX, cornerY, 2);
                    bool west = HasWall(cornerX - 1, cornerY - 1, 0) || HasWall(cornerX - 1, cornerY, 2);

                    int count = (north ? 1 : 0) + (south ? 1 : 0) + (east ? 1 : 0) + (west ? 1 : 0);
                    bool straight = count == 2 && ((north && south) || (east && west));
                    if (count == 0 || straight) continue;

                    var position = new Vector3(
                        (cornerX - size / 2 - 0.5f) * DungeonLayout.CellSize, 0f,
                        (cornerY - size / 2 - 0.5f) * DungeonLayout.CellSize);
                    Add(PieceKind.Pillar, position, 0f, LastToFallAround(cornerX, cornerY), -1, 0.04f);
                }
            }
        }

        private bool HasWall(int x, int y, int side) =>
            _layout.Contains(x, y) && _wallOnSide[_layout.Index(x, y) * 4 + side] >= 0;

        // The collapse runs towards the start, so the neighbour closest to it falls last.
        private int LastToFallAround(int cornerX, int cornerY)
        {
            int best = -1;
            for (int x = cornerX - 1; x <= cornerX; x++)
            {
                for (int y = cornerY - 1; y <= cornerY; y++)
                {
                    if (!_layout.Contains(x, y)) continue;
                    int cell = _layout.Index(x, y);
                    if (!_layout.IsReachable(cell)) continue;
                    if (_layout.IsPlatform(cell)) return cell;
                    if (best < 0 || _layout.Distance(cell) < _layout.Distance(best)) best = cell;
                }
            }
            return best;
        }

        // About every fourth room wall gets a torch, never two close together.
        private void PlaceTorches()
        {
            var walls = new List<(int cell, int side)>();
            for (int cell = 0; cell < _layout.CellCount; cell++)
            {
                if (!IsRoom(cell)) continue;
                for (int side = 0; side < 4; side++)
                {
                    int item = _wallOnSide[cell * 4 + side];
                    if (item >= 0 && (_items[item].Kind == PieceKind.Wall || _items[item].Kind == PieceKind.WallCracked))
                    {
                        walls.Add((cell, side));
                    }
                }
            }
            _random.Shuffle(walls);

            var lit = new List<int>();
            int wanted = walls.Count / 4;
            foreach ((int cell, int side) in walls)
            {
                if (lit.Count >= wanted) break;
                if (lit.Exists(other => GridDistance(other, cell) < 2)) continue;
                lit.Add(cell);

                SpawnItem wall = _items[_wallOnSide[cell * 4 + side]];
                Vector3 face = WallFace(cell, side) + Vector3.up * TorchHeight;
                Add(PieceKind.Torch, face, SideYaw(side) + 180f, wall.OwnerA, wall.OwnerB, 0.08f);
            }
        }

        private void PlaceFloors()
        {
            for (int cell = 0; cell < _layout.CellCount; cell++)
            {
                if (!_layout.IsReachable(cell) || _layout.IsPlatform(cell) || _spikeCells.Contains(cell)) continue;

                PieceKind kind = _layout[cell].IsRoom
                    ? (_random.Chance(0.15f / 0.85f) ? PieceKind.FloorRocks : PieceKind.FloorTile)
                    : (_random.Chance(0.2f) ? PieceKind.FloorDirtRocky : PieceKind.FloorDirt);
                Add(kind, _layout.CellCentre(cell), _random.Range(0, 4) * 90f, cell, -1, 0f);
            }
        }

        private void Add(PieceKind kind, Vector3 position, float yaw, int ownerA, int ownerB, float delay)
        {
            float flat = Mathf.Sqrt(position.x * position.x + position.z * position.z);
            _items.Add(new SpawnItem
            {
                Kind = kind,
                Position = position,
                Yaw = yaw,
                Ring = Mathf.RoundToInt(flat / DungeonLayout.CellSize),
                Delay = delay + _random.Range(0f, 0.07f),
                OwnerA = ownerA,
                OwnerB = ownerB,
            });
        }

        private bool IsRoom(int cell) =>
            _layout.IsReachable(cell) && !_layout.IsPlatform(cell) && _layout[cell].IsRoom;

        private int GridDistance(int a, int b) =>
            System.Math.Max(System.Math.Abs(_layout.X(a) - _layout.X(b)), System.Math.Abs(_layout.Y(a) - _layout.Y(b)));

        private Vector3 WallFace(int cell, int side) =>
            _layout.CellCentre(cell) +
            SideDirection(side) * (DungeonLayout.CellSize / 2f - DungeonMetrics.WallHalfThickness);

        private static Vector3 SideDirection(int side) => new Vector3(TileSet.StepX[side], 0f, TileSet.StepY[side]);

        private static float SideYaw(int side) => side * 90f;
    }
}
