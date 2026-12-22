using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// What is in the dungeon. Small things stand in the four quadrants of a cell, which keeps every
    /// door's line and the middle of each cell free to walk through.
    /// </summary>
    public sealed partial class DungeonPlanner
    {
        private const float QuadrantOffset = 1.05f;
        private const float CoinSpacing = 0.75f;
        private const int MinSpikeDistance = 3;
        private const int MinSkeletonDistance = 5;

        // Quadrant q lies between sides q and q+1: north-east, south-east, south-west, north-west.
        private static readonly Vector3[] QuadrantCentre =
        {
            new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, -1f), new Vector3(-1f, 0f, -1f), new Vector3(-1f, 0f, 1f),
        };

        private static readonly PieceKind[] Banners =
        {
            PieceKind.BannerRed, PieceKind.BannerPattern, PieceKind.BannerTriple,
            PieceKind.BannerShield, PieceKind.BannerThin,
        };

        private static readonly PieceKind[] Barrels =
        {
            PieceKind.BarrelSmall, PieceKind.BarrelSmall, PieceKind.BarrelLarge, PieceKind.BarrelLarge,
            PieceKind.Keg, PieceKind.BarrelStack,
        };

        private static readonly PieceKind[] Crates = { PieceKind.BoxSmall, PieceKind.BoxLarge, PieceKind.CratesStacked };

        private static readonly PieceKind[] Odds =
        {
            PieceKind.Chair, PieceKind.Stool, PieceKind.BottleBrown, PieceKind.BottleGreen, PieceKind.Candle,
            PieceKind.CandleTriple, PieceKind.Trunk, PieceKind.ShelfCandles, PieceKind.Rubble, PieceKind.PlateFood,
        };

        private readonly HashSet<int> _spikeCells = new HashSet<int>();
        private readonly HashSet<int> _takenQuadrants = new HashSet<int>();

        private void PlaceContents()
        {
            int relic = _layout.Index(_layout.Relic);
            PlaceRelicRoom(relic);
            PlaceSpikes(relic);
            PlaceCoinChests(relic);
            PlaceCrates(relic);
            PlaceBarrels(relic);
            PlaceFurniture(relic);
            PlaceCoins(relic);
            PlaceSkeletons(relic);
        }

        private void PlaceRelicRoom(int cell)
        {
            Vector3 centre = _layout.CellCentre(cell);
            Add(PieceKind.RelicChest, centre, 180f, cell, -1, 0.08f);
            Add(PieceKind.Relic, centre + Vector3.up * DungeonMetrics.RelicHeight, 0f, cell, -1, 0.15f);
            for (int q = 0; q < 4; q++)
            {
                Add(PieceKind.CandleTriple, centre + QuadrantCentre[q] * 1.3f, q * 90f, cell, -1, 0.12f);
                _takenQuadrants.Add(cell * 4 + q);
            }
        }

        private void PlaceSpikes(int relic)
        {
            List<int> corridors = Cells(cell => _layout[cell].IsStraightCorridor && cell != relic && StepsFromStart(cell) > MinSpikeDistance);
            int wanted = _random.Range(3, 6);
            foreach (int cell in corridors)
            {
                if (_spikeCells.Count >= wanted) break;
                if (AnyWithin(_spikeCells, cell, 2)) continue;

                _spikeCells.Add(cell);
                // The corridor runs north-south or east-west; the trap's spikes look the same either way.
                Add(PieceKind.FloorSpikes, _layout.CellCentre(cell), _layout[cell][0] == Edge.Wall ? 90f : 0f, cell, -1, 0f);
            }
        }

        // Dead ends reward the detour; if there are too few, room corners will do.
        private void PlaceCoinChests(int relic)
        {
            List<int> places = Cells(cell => cell != relic && _layout[cell].IsDeadEnd);
            places.AddRange(Cells(cell => cell != relic && IsRoom(cell)));

            int placed = 0;
            foreach (int cell in places)
            {
                if (placed >= 2) break;
                // A wall to the south would hide the chest from the camera, so the north corners come first.
                int q = NorthQuadrant(cell);
                if (q < 0) q = FreeQuadrant(cell, 2);
                if (q < 0) q = FreeQuadrant(cell, 1);
                if (q < 0) continue;

                AddInQuadrant(PieceKind.CoinChest, cell, q, 0f);
                placed++;
            }
        }

        private void PlaceCrates(int relic) => ScatterInRooms(relic, Crates, _random.Range(4, 7), 2);

        private void PlaceBarrels(int relic) => ScatterInRooms(relic, Barrels, _random.Range(10, 17), 1);

        private void ScatterInRooms(int relic, PieceKind[] kinds, int wanted, int wallsNeeded)
        {
            foreach (int cell in Cells(c => c != relic && IsRoom(c)))
            {
                if (wanted <= 0) return;
                int q = FreeQuadrant(cell, wallsNeeded);
                if (q < 0) continue;

                AddInQuadrant(_random.Pick(kinds), cell, q, _random.Range(-20f, 20f));
                wanted--;
            }
        }

        // Banners hang on room walls, tables stand against them and odds and ends sit in the corners.
        private void PlaceFurniture(int relic)
        {
            int banners = _random.Range(7, 11);
            int tables = _random.Range(3, 5);
            var hung = new List<int>();

            foreach (int cell in Cells(c => c != relic && IsRoom(c)))
            {
                int side = SomeWallSide(cell);
                if (side < 0) continue;

                if (banners > 0 && !AnyWithin(hung, cell, 2) && !HasTorch(cell, side))
                {
                    hung.Add(cell);
                    SpawnItem wall = _items[_wallOnSide[cell * 4 + side]];
                    Add(_random.Pick(Banners), WallFace(cell, side), SideYaw(side) + 180f, wall.OwnerA, wall.OwnerB, 0.1f);
                    banners--;
                }
                else if (tables > 0 && TryPlaceTable(cell, side))
                {
                    tables--;
                }
            }

            ScatterInRooms(relic, Odds, _random.Range(7, 11), 1);
        }

        private bool TryPlaceTable(int cell, int side)
        {
            // A table takes both quadrants along its side.
            int first = cell * 4 + side, second = cell * 4 + ((side + 3) & 3);
            if (_takenQuadrants.Contains(first) || _takenQuadrants.Contains(second)) return false;
            _takenQuadrants.Add(first);
            _takenQuadrants.Add(second);

            // The long tables only fit where the wall turns a corner.
            bool corner = IsWall(cell, (side + 1) & 3) || IsWall(cell, (side + 3) & 3);
            PieceKind kind = !corner ? PieceKind.TableMedium
                : _random.Chance(0.5f) ? PieceKind.TableDecorated : PieceKind.TableLong;
            Vector3 position = _layout.CellCentre(cell) + SideDirection(side) * QuadrantOffset;
            Add(kind, position, SideYaw(side) + 180f, cell, -1, 0.1f);
            return true;
        }

        private void PlaceCoins(int relic)
        {
            int wanted = _random.Range(28, 39);
            List<int> places = Cells(c => c != relic && !_spikeCells.Contains(c) && !_layout.IsPlatform(c)
                                          && (IsRoom(c) || _layout[c].IsDeadEnd));
            var used = new List<int>();
            foreach (int cell in places)
            {
                if (wanted < 3) break;
                if (AnyWithin(used, cell, 2)) continue;
                used.Add(cell);

                int count = System.Math.Min(wanted, _random.Range(3, 6));
                wanted -= count;
                Vector3 along = _random.Chance(0.5f) ? Vector3.right : Vector3.forward;
                for (int i = 0; i < count; i++)
                {
                    Vector3 offset = along * ((i - (count - 1) / 2f) * CoinSpacing);
                    Vector3 position = _layout.CellCentre(cell) + offset + Vector3.up * DungeonMetrics.CoinHeight;
                    Add(PieceKind.Coin, position, i * 30f, cell, -1, 0.12f);
                }
            }
        }

        private void PlaceSkeletons(int relic)
        {
            // The guard stands on the side the player will come from, between them and the relic.
            int entrance = 0;
            for (int side = 0; side < 4; side++)
            {
                int next = GridPath.Step(_layout, relic, side);
                if (next >= 0 && _layout.Distance(next) < _layout.Distance(relic)) entrance = side;
            }
            Vector3 guard = _layout.CellCentre(relic) + SideDirection(entrance) * 1.35f;
            Add(PieceKind.SkeletonGuard, guard, SideYaw(entrance), relic, -1, 0.15f);

            int wanted = _random.Range(5, 8);
            List<int> rooms = Cells(c => c != relic && IsRoom(c) && StepsFromStart(c) >= MinSkeletonDistance);
            var used = new List<int> { relic };

            // Spread them out; crowd them only if the map is too small for that.
            for (int apart = 3; apart >= 1 && wanted > 0; apart--)
            {
                foreach (int cell in rooms)
                {
                    if (wanted <= 0) break;
                    if (AnyWithin(used, cell, apart)) continue;
                    used.Add(cell);
                    wanted--;

                    float roll = _random.Value();
                    PieceKind kind = roll < 0.5f ? PieceKind.SkeletonMinion
                        : roll < 0.8f ? PieceKind.SkeletonRogue : PieceKind.SkeletonWarrior;
                    var jitter = new Vector3(_random.Range(-0.4f, 0.4f), 0f, _random.Range(-0.4f, 0.4f));
                    Add(kind, _layout.CellCentre(cell) + jitter, _random.Range(0f, 360f), cell, -1, 0.15f);
                }
            }
        }

        private void AddInQuadrant(PieceKind kind, int cell, int quadrant, float turn)
        {
            _takenQuadrants.Add(cell * 4 + quadrant);
            Vector3 position = _layout.CellCentre(cell) + QuadrantCentre[quadrant] * QuadrantOffset;
            // Face the middle of the cell, which is where the player sees it from.
            float yaw = quadrant * 90f + 225f + turn;
            Add(kind, position, yaw % 360f, cell, -1, 0.1f);
        }

        private int FreeQuadrant(int cell, int wallsNeeded)
        {
            if (_spikeCells.Contains(cell) || _layout.IsPlatform(cell)) return -1;

            int start = _random.Range(0, 4);
            for (int i = 0; i < 4; i++)
            {
                int q = (start + i) & 3;
                int walls = (IsWall(cell, q) ? 1 : 0) + (IsWall(cell, (q + 1) & 3) ? 1 : 0);
                if (walls >= wallsNeeded && !_takenQuadrants.Contains(cell * 4 + q)) return q;
            }
            return -1;
        }

        // North-west or north-east, if it is free and against a wall.
        private int NorthQuadrant(int cell)
        {
            if (_spikeCells.Contains(cell)) return -1;
            foreach (int q in new[] { 3, 0 })
            {
                bool walled = IsWall(cell, q) || IsWall(cell, (q + 1) & 3);
                if (walled && !_takenQuadrants.Contains(cell * 4 + q)) return q;
            }
            return -1;
        }

        private bool IsWall(int cell, int side) => _layout[cell][side] == Edge.Wall;

        private int SomeWallSide(int cell)
        {
            int start = _random.Range(0, 4);
            for (int i = 0; i < 4; i++)
            {
                int side = (start + i) & 3;
                if (IsWall(cell, side) && _wallOnSide[cell * 4 + side] >= 0) return side;
            }
            return -1;
        }

        private bool HasTorch(int cell, int side)
        {
            Vector3 face = WallFace(cell, side);
            return _items.Exists(item => item.Kind == PieceKind.Torch &&
                                         Mathf.Abs(item.Position.x - face.x) < 0.1f &&
                                         Mathf.Abs(item.Position.z - face.z) < 0.1f);
        }

        // Reachable cells matching a condition, shuffled.
        private List<int> Cells(System.Predicate<int> wanted)
        {
            var cells = new List<int>();
            for (int cell = 0; cell < _layout.CellCount; cell++)
            {
                if (_layout.IsReachable(cell) && !_layout.IsPlatform(cell) && wanted(cell)) cells.Add(cell);
            }
            _random.Shuffle(cells);
            return cells;
        }

        private int StepsFromStart(int cell) => _layout.Distance(cell);

        private bool AnyWithin(IEnumerable<int> cells, int cell, int distance)
        {
            foreach (int other in cells)
            {
                if (GridDistance(other, cell) < distance) return true;
            }
            return false;
        }
    }
}
