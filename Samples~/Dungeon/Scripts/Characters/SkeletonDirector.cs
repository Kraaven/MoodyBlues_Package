using System.Collections.Generic;
using MoodyBlues;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Decides who wakes, keeps at most a few awake so fights stay fair and recordings small, and
    /// shows each one the way to the player with a search over the grid.
    /// </summary>
    public sealed class SkeletonDirector : MonoBehaviour
    {
        [SerializeField] private int maxAwake = 3;
        [SerializeField] private float wakeRange = 7f;
        [SerializeField] private int wakeSteps = 4;
        [SerializeField] private float loseRange = 14f;
        [SerializeField] private int loseSteps = 6;
        [SerializeField] private float loseSeconds = 6f;

        private readonly List<Skeleton> _skeletons = new List<Skeleton>(16);
        private IDungeonWorld _world;
        private DungeonLayout _layout;
        private int[] _distance;
        private int[] _queue;
        private bool[] _gone;
        private int _searchedFrom;

        public void Bind(IDungeonWorld world) => _world = world;

        public void Begin(DungeonLayout layout)
        {
            _layout = layout;
            _distance = new int[layout.CellCount];
            _queue = new int[layout.CellCount];
            _gone = new bool[layout.CellCount];
            _searchedFrom = -1;
        }

        public void Add(Skeleton skeleton)
        {
            skeleton.Bind(_world);
            _skeletons.Add(skeleton);
        }

        public void Clear() => _skeletons.Clear();

        /// <summary>A cell has collapsed: nothing can walk through it, and whoever is on it goes down.</summary>
        public void CellFell(int cell)
        {
            _gone[cell] = true;
            _searchedFrom = -1;
            foreach (Skeleton skeleton in _skeletons)
            {
                if (skeleton.gameObject.activeSelf && _layout.CellAt(skeleton.transform.position) == cell) skeleton.Drop();
            }
        }

        public void Tick(float dt)
        {
            Vector3 player = _world.Player.transform.position;
            int playerCell = _layout.CellAt(player);
            if (playerCell != _searchedFrom)
            {
                _searchedFrom = playerCell;
                GridPath.Distances(_layout, playerCell, _gone, _distance, _queue);
            }

            int awake = 0;
            foreach (Skeleton skeleton in _skeletons)
            {
                if (skeleton.IsAwake) awake++;
            }

            foreach (Skeleton skeleton in _skeletons)
            {
                if (!skeleton.gameObject.activeSelf) continue;

                Vector3 position = skeleton.transform.position;
                int cell = _layout.CellAt(position);
                int steps = _distance[cell];
                float range = Flat.Distance(position, player);

                if (skeleton.CanWake && awake < maxAwake && _world.Player.IsAlive &&
                    range < wakeRange && steps >= 0 && steps <= wakeSteps)
                {
                    skeleton.Wake();
                    awake++;
                    MoodyBluesLog.Info($"{skeleton.DisplayName} woke up", LogColor.Yellow);
                }
                else if (skeleton.IsAwake)
                {
                    bool lost = range > loseRange || steps < 0 || steps > loseSteps || !_world.Player.IsAlive;
                    skeleton.LostTime = lost ? skeleton.LostTime + dt : 0f;
                    if (skeleton.LostTime > loseSeconds) skeleton.Rest();
                }

                bool direct = steps == 0 || (steps == 1 && range < DungeonLayout.CellSize * 0.75f);
                skeleton.Tick(dt, direct ? player : Waypoint(position, cell, player), direct);
            }
        }

        /// <summary>Hits every skeleton the swing covers and returns how many.</summary>
        public int Strike(in Strike strike)
        {
            int hits = 0;
            foreach (Skeleton skeleton in _skeletons)
            {
                if (!skeleton.gameObject.activeSelf || !strike.Covers(skeleton.transform.position, 0.5f)) continue;
                if (!skeleton.TakeHit(1, strike.Origin)) continue;

                hits++;
                if (skeleton.IsDown) _world.SkeletonBeaten(skeleton);
            }
            return hits;
        }

        /// <summary>The nearest awake skeleton in range.</summary>
        public bool TryFindAwake(Vector3 from, float range, out Vector3 position)
        {
            position = default;
            float best = range;
            bool found = false;
            foreach (Skeleton skeleton in _skeletons)
            {
                if (!skeleton.IsAwake) continue;

                float distance = Flat.Distance(from, skeleton.transform.position);
                if (distance > best) continue;
                best = distance;
                position = skeleton.transform.position;
                found = true;
            }
            return found;
        }

        private Vector3 Waypoint(Vector3 position, int cell, Vector3 player)
        {
            if (_distance[cell] < 0) return position;
            int next = GridPath.Downhill(_layout, cell, _distance);
            if (next < 0) return player;

            Vector3 here = _layout.CellCentre(cell), there = _layout.CellCentre(next);
            Vector3 through = (there - here).normalized;
            Vector3 middle = (here + there) * 0.5f;

            // Doorways are narrow: line up with the gap before walking through it.
            Vector3 fromMiddle = Flat.Offset(middle, position);
            float sideways = (fromMiddle - through * Vector3.Dot(fromMiddle, through)).magnitude;
            return sideways > 0.5f ? middle - through * 1.1f : middle + through * 1.1f;
        }
    }
}
