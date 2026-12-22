using System.Collections.Generic;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Wave function collapse: every cell starts able to be any tile, and choosing one removes the
    /// options its neighbours can no longer match. A cell left with no options is a dead end, and the
    /// whole attempt is thrown away, which is far simpler than backtracking and almost as fast here.
    /// </summary>
    public sealed class WfcSolver
    {
        private readonly int _size;
        private readonly SeededRandom _random;
        private readonly ulong[] _options;
        private readonly Queue<int> _changed = new Queue<int>();

        // Matching[side][edge] is the set of tiles showing that edge on that side.
        private static readonly ulong[][] Matching = BuildMatching();

        private WfcSolver(int size, uint seed)
        {
            _size = size;
            _random = new SeededRandom(seed);
            _options = new ulong[size * size];
            ulong everything = (1UL << TileSet.All.Length) - 1;
            for (int i = 0; i < _options.Length; i++) _options[i] = everything;
        }

        public static bool TrySolve(int size, uint seed, out DungeonLayout layout)
        {
            var solver = new WfcSolver(size, seed);
            layout = null;
            if (!solver.CloseBorder() || !solver.PinPlatform() || !solver.Propagate()) return false;

            for (int cell = solver.MostConstrained(); cell >= 0; cell = solver.MostConstrained())
            {
                solver.Collapse(cell);
                if (!solver.Propagate()) return false;
            }

            var tiles = new TileDef[size * size];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = TileSet.All[LowestBit(solver._options[i])];
            layout = new DungeonLayout(size, tiles);
            return true;
        }

        private bool CloseBorder()
        {
            const int wall = (int)Edge.Wall;
            for (int i = 0; i < _size; i++)
            {
                if (!Restrict(i, _size - 1, Matching[0][wall])) return false;
                if (!Restrict(_size - 1, i, Matching[1][wall])) return false;
                if (!Restrict(i, 0, Matching[2][wall])) return false;
                if (!Restrict(0, i, Matching[3][wall])) return false;
            }
            return true;
        }

        // The starting platform is always the same: open inside, a door in the middle of each side.
        private bool PinPlatform()
        {
            int centre = _size / 2;
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int x = centre + dx, y = centre + dy;
                    ulong allowed = ulong.MaxValue;
                    for (int side = 0; side < 4; side++)
                    {
                        bool inside = DungeonLayout.IsPlatformCell(_size, x + TileSet.StepX[side], y + TileSet.StepY[side]);
                        Edge edge = inside ? Edge.Open : dx == 0 || dy == 0 ? Edge.Door : Edge.Wall;
                        allowed &= Matching[side][(int)edge];
                    }
                    if (!Restrict(x, y, allowed)) return false;
                }
            }
            return true;
        }

        private bool Restrict(int x, int y, ulong allowed)
        {
            int cell = y * _size + x;
            ulong left = _options[cell] & allowed;
            if (left != _options[cell])
            {
                _options[cell] = left;
                _changed.Enqueue(cell);
            }
            return left != 0;
        }

        private bool Propagate()
        {
            while (_changed.Count > 0)
            {
                int cell = _changed.Dequeue();
                int x = cell % _size, y = cell / _size;
                ulong here = _options[cell];
                for (int side = 0; side < 4; side++)
                {
                    int nx = x + TileSet.StepX[side], ny = y + TileSet.StepY[side];
                    if (nx < 0 || ny < 0 || nx >= _size || ny >= _size) continue;

                    ulong allowed = 0;
                    for (int edge = 0; edge < 4; edge++)
                    {
                        if ((here & Matching[side][edge]) != 0) allowed |= Matching[TileSet.Opposite(side)][edge];
                    }
                    if (!Restrict(nx, ny, allowed)) return false;
                }
            }
            return true;
        }

        // The undecided cell with the fewest options, ties broken at random. -1 when all are decided.
        private int MostConstrained()
        {
            int best = -1;
            float bestScore = float.MaxValue;
            for (int cell = 0; cell < _options.Length; cell++)
            {
                ulong options = _options[cell];
                if ((options & (options - 1)) == 0) continue;

                float score = CountBits(options) + _random.Value() * 0.5f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = cell;
            }
            return best;
        }

        private void Collapse(int cell)
        {
            ulong options = _options[cell];
            float total = 0f;
            for (ulong rest = options; rest != 0; rest &= rest - 1) total += TileSet.All[LowestBit(rest)].Weight;

            float roll = _random.Value() * total;
            int chosen = 0;
            for (ulong rest = options; rest != 0; rest &= rest - 1)
            {
                chosen = LowestBit(rest);
                roll -= TileSet.All[chosen].Weight;
                if (roll <= 0f) break;
            }

            _options[cell] = 1UL << chosen;
            _changed.Enqueue(cell);
        }

        private static ulong[][] BuildMatching()
        {
            var matching = new ulong[4][];
            for (int side = 0; side < 4; side++)
            {
                matching[side] = new ulong[4];
                for (int t = 0; t < TileSet.All.Length; t++) matching[side][(int)TileSet.All[t][side]] |= 1UL << t;
            }
            return matching;
        }

        private static int CountBits(ulong value)
        {
            int count = 0;
            for (; value != 0; value &= value - 1) count++;
            return count;
        }

        private static int LowestBit(ulong value)
        {
            int bit = 0;
            while ((value & 1UL) == 0)
            {
                value >>= 1;
                bit++;
            }
            return bit;
        }
    }
}
