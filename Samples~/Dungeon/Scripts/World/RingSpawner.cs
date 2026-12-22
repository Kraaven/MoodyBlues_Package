using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Builds the dungeon ring by ring around the player and takes it apart again. All rising and
    /// sinking pieces are moved from here, so no piece needs a script of its own for it.
    /// </summary>
    public sealed class RingSpawner : MonoBehaviour
    {
        [SerializeField] private Transform root;
        [SerializeField] private float ringInterval = 0.3f;
        [SerializeField] private float riseTime = 0.45f;
        [SerializeField] private float riseDepth = 3f;
        [Tooltip("Spreads the cost of spawning over frames.")]
        [SerializeField] private int maxSpawnsPerFrame = 30;
        [SerializeField] private float sinkRingInterval = 0.12f;
        [SerializeField] private float sinkTime = 0.4f;

        private readonly List<SpawnItem> _queue = new List<SpawnItem>(900);
        private readonly List<DungeonPiece> _pieces = new List<DungeonPiece>(900);
        private readonly List<Rising> _rising = new List<Rising>(256);

        private DungeonPalette _palette;
        private int[] _unlandedInRing = new int[0];
        private int[] _ringSize = new int[0];
        private int _next;
        private int _nextRingToLand;
        private int _outerRing;
        private float _clock;

        private struct Rising
        {
            public DungeonPiece Piece;
            public float Age;
        }

        public IReadOnlyList<DungeonPiece> Pieces => _pieces;
        public bool IsBuilding { get; private set; }
        public bool IsSinking { get; private set; }

        /// <summary>A piece has just appeared, still below the floor.</summary>
        public event Action<DungeonPiece> Spawned;

        /// <summary>A ring is in place, with its number and piece count. Raised in ring order.</summary>
        public event Action<int, int> RingLanded;

        public event Action Finished;

        public void Build(List<SpawnItem> plan, DungeonPalette palette)
        {
            Clear();
            _palette = palette;
            _queue.AddRange(plan);
            _queue.Sort((a, b) => StartTime(a).CompareTo(StartTime(b)));

            _outerRing = 0;
            foreach (SpawnItem item in _queue) _outerRing = Mathf.Max(_outerRing, item.Ring);
            _unlandedInRing = new int[_outerRing + 1];
            foreach (SpawnItem item in _queue) _unlandedInRing[item.Ring]++;
            _ringSize = (int[])_unlandedInRing.Clone();

            IsBuilding = true;
        }

        /// <summary>Spawns one more thing into the finished dungeon, such as a coin from a barrel.</summary>
        public DungeonPiece SpawnNow(SpawnItem item)
        {
            DungeonPiece piece = Create(item, item.Position);
            _pieces.Add(piece);
            Spawned?.Invoke(piece);
            return piece;
        }

        /// <summary>Starts taking the dungeon down, outermost ring first.</summary>
        public void Sink()
        {
            IsBuilding = false;
            IsSinking = true;
            _rising.Clear();
            _queue.Clear();
            _clock = 0f;
            _outerRing = 0;
            foreach (DungeonPiece piece in _pieces) _outerRing = Mathf.Max(_outerRing, piece.Item.Ring);
        }

        /// <summary>Destroys everything at once.</summary>
        public void Clear()
        {
            foreach (DungeonPiece piece in _pieces)
            {
                if (piece.Transform != null) Destroy(piece.Transform.gameObject);
            }
            _pieces.Clear();
            _rising.Clear();
            _queue.Clear();
            _next = 0;
            _nextRingToLand = 0;
            _clock = 0f;
            IsBuilding = false;
            IsSinking = false;
        }

        public void Tick(float dt)
        {
            _clock += dt;
            if (IsBuilding) TickBuild(dt);
            else if (IsSinking) TickSink(dt);
        }

        private void TickBuild(float dt)
        {
            for (int spawned = 0; spawned < maxSpawnsPerFrame && _next < _queue.Count; spawned++, _next++)
            {
                SpawnItem item = _queue[_next];
                if (StartTime(item) > _clock) break;

                DungeonPiece piece = Create(item, item.Position + Vector3.down * riseDepth);
                _pieces.Add(piece);
                _rising.Add(new Rising { Piece = piece });
                Spawned?.Invoke(piece);
            }

            for (int i = _rising.Count - 1; i >= 0; i--)
            {
                Rising rising = _rising[i];
                rising.Age += dt;
                float t = Mathf.Clamp01(rising.Age / riseTime);
                SpawnItem item = rising.Piece.Item;
                rising.Piece.Transform.position = item.Position + Vector3.down * (riseDepth * (1f - Overshoot(t)));
                _rising[i] = rising;

                if (t < 1f) continue;
                _unlandedInRing[item.Ring]--;
                _rising.RemoveAt(i);
            }

            // An empty ring lands when its turn would have, not all at once on the first frame.
            while (_nextRingToLand < _unlandedInRing.Length && _unlandedInRing[_nextRingToLand] == 0 &&
                   _clock >= _nextRingToLand * ringInterval + riseTime)
            {
                RingLanded?.Invoke(_nextRingToLand, _ringSize[_nextRingToLand]);
                _nextRingToLand++;
            }

            if (_next < _queue.Count || _rising.Count > 0 || _nextRingToLand < _unlandedInRing.Length) return;
            IsBuilding = false;
            Finished?.Invoke();
        }

        private void TickSink(float dt)
        {
            bool busy = false;
            foreach (DungeonPiece piece in _pieces)
            {
                // The relic may be on the player's back; it goes with the final Clear.
                if (piece.Item.Kind == PieceKind.Relic || !piece.Transform.gameObject.activeSelf) continue;

                float age = _clock - (_outerRing - piece.Item.Ring) * sinkRingInterval;
                if (age < 0f)
                {
                    busy = true;
                    continue;
                }

                piece.Dropped = true;
                if (piece.Prop != null) piece.Prop.enabled = false;
                piece.Transform.position += Vector3.down * (riseDepth / sinkTime * 2f * Mathf.Clamp01(age / sinkTime) * dt);
                if (age < sinkTime) busy = true;
                else piece.Transform.gameObject.SetActive(false);
            }

            if (!busy) Clear();
        }

        private DungeonPiece Create(SpawnItem item, Vector3 position)
        {
            GameObject instance = Instantiate(_palette.Piece(item.Kind), position, Quaternion.Euler(0f, item.Yaw, 0f), root);
            if (item.Kind >= PieceKind.Wall && item.Kind <= PieceKind.Pillar)
            {
                float height = item.Kind == PieceKind.Doorway ? _palette.DoorwayHeight : _palette.WallHeight;
                instance.transform.localScale = new Vector3(1f, height, 1f);
            }
            return new DungeonPiece(item, instance.transform, instance.GetComponent<DungeonProp>());
        }

        private float StartTime(SpawnItem item) => item.Ring * ringInterval + item.Delay;

        // Ease-out-back: shoots a little past the floor and settles.
        private static float Overshoot(float t)
        {
            const float pull = 1.4f;
            float u = t - 1f;
            return 1f + (pull + 1f) * u * u * u + pull * u * u;
        }
    }
}
