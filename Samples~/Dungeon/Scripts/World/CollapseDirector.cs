using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Breaks the dungeon after the relic is lifted. A front sweeps from the furthest cell towards the
    /// start; each cell it reaches trembles, then drops everything it was holding into the void. The
    /// front is a little slower than the player, and hurries only when left far behind.
    /// </summary>
    public sealed class CollapseDirector : MonoBehaviour
    {
        [SerializeField] private float rumbleTime = 3f;
        [Tooltip("Front speed in cells per second. The player runs 1.7.")]
        [SerializeField] private float cellsPerSecond = 1.25f;
        [SerializeField] private float catchUpGap = 10f;
        [SerializeField] private float catchUpFactor = 1.6f;
        [SerializeField] private float trembleTime = 0.4f;
        [SerializeField] private float trembleHeight = 0.06f;
        [SerializeField] private float fallTime = 1.1f;
        [SerializeField] private float gravity = 22f;

        private enum CellState : byte { Standing, Trembling, Gone }

        private struct Falling
        {
            public Transform Transform;
            public Vector3 Spin;
            public float Age;
        }

        private struct Trembling
        {
            public int Cell;
            public float Age;
        }

        private readonly List<Falling> _falling = new List<Falling>(256);
        private readonly List<Trembling> _trembling = new List<Trembling>(32);
        private DungeonLayout _layout;
        private CellState[] _state;
        private List<DungeonPiece>[] _held;
        private int[] _order;
        private int _nextInOrder;
        private float _front;
        private float _clock;

        /// <summary>True from the lifting of the relic until Clear.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>Seconds of rumble still to come before anything falls.</summary>
        public bool IsRumbling => IsRunning && _clock < rumbleTime;

        /// <summary>A cell has started to drop: nothing can stand there any more.</summary>
        public event Action<int> CellFell;

        public bool IsGone(int cell) => IsRunning && _state[cell] == CellState.Gone;

        public void Begin(DungeonLayout layout, IReadOnlyList<DungeonPiece> pieces)
        {
            _layout = layout;
            _state = new CellState[layout.CellCount];
            _held = new List<DungeonPiece>[layout.CellCount];
            foreach (DungeonPiece piece in pieces) Hold(piece);

            var order = new List<int>();
            for (int cell = 0; cell < layout.CellCount; cell++)
            {
                if (layout.IsReachable(cell) && !layout.IsPlatform(cell)) order.Add(cell);
            }
            order.Sort((a, b) => layout.Distance(b).CompareTo(layout.Distance(a)));
            _order = order.ToArray();

            _nextInOrder = 0;
            _front = layout.MaxDistance;
            _clock = 0f;
            IsRunning = true;
        }

        /// <summary>Makes a piece fall with its cells. Skeletons and the relic look after themselves.</summary>
        public void Hold(DungeonPiece piece)
        {
            if (_held == null || piece.Item.IsSkeleton || piece.Item.Kind == PieceKind.Relic) return;

            HoldIn(piece.Item.OwnerA, piece);
            HoldIn(piece.Item.OwnerB, piece);
        }

        public void Clear()
        {
            IsRunning = false;
            _held = null;
            _falling.Clear();
            _trembling.Clear();
        }

        /// <param name="playerSteps">The player's distance from the start in cells.</param>
        public void Tick(float dt, int playerSteps)
        {
            if (!IsRunning) return;

            _clock += dt;
            if (_clock >= rumbleTime) Advance(dt, playerSteps);
            TickTrembling(dt);
            TickFalling(dt);
        }

        private void Advance(float dt, int playerSteps)
        {
            float speed = cellsPerSecond;
            if (_front - playerSteps > catchUpGap) speed *= catchUpFactor;
            _front -= speed * dt;

            while (_nextInOrder < _order.Length && _layout.Distance(_order[_nextInOrder]) >= _front)
            {
                int cell = _order[_nextInOrder++];
                _state[cell] = CellState.Trembling;
                _trembling.Add(new Trembling { Cell = cell });
            }
        }

        private void TickTrembling(float dt)
        {
            for (int i = _trembling.Count - 1; i >= 0; i--)
            {
                Trembling trembling = _trembling[i];
                trembling.Age += dt;
                _trembling[i] = trembling;

                bool over = trembling.Age >= trembleTime;
                float offset = over ? 0f : Mathf.Sin(trembling.Age * 70f) * trembleHeight;
                List<DungeonPiece> held = _held[trembling.Cell];
                if (held != null)
                {
                    foreach (DungeonPiece piece in held)
                    {
                        // A wall shared with a cell that is still standing stays put.
                        if (piece.Dropped || !LosesLastSupport(piece, trembling.Cell)) continue;
                        Vector3 position = piece.Transform.position;
                        position.y = piece.Item.Position.y + offset;
                        piece.Transform.position = position;
                    }
                }

                if (!over) continue;
                _trembling.RemoveAt(i);
                Drop(trembling.Cell);
            }
        }

        private void Drop(int cell)
        {
            _state[cell] = CellState.Gone;
            List<DungeonPiece> held = _held[cell];
            if (held != null)
            {
                foreach (DungeonPiece piece in held)
                {
                    if (piece.Dropped || !LosesLastSupport(piece, cell)) continue;

                    piece.Dropped = true;
                    if (piece.Prop != null) piece.Prop.enabled = false;
                    foreach (Collider body in piece.Transform.GetComponentsInChildren<Collider>()) body.enabled = false;
                    var spin = new Vector3(UnityEngine.Random.Range(-90f, 90f), UnityEngine.Random.Range(-30f, 30f),
                        UnityEngine.Random.Range(-90f, 90f));
                    _falling.Add(new Falling { Transform = piece.Transform, Spin = spin });
                }
            }
            CellFell?.Invoke(cell);
        }

        private void TickFalling(float dt)
        {
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                Falling falling = _falling[i];
                falling.Age += dt;
                falling.Transform.position += Vector3.down * (gravity * falling.Age * dt);
                falling.Transform.Rotate(falling.Spin * dt, Space.World);
                _falling[i] = falling;

                if (falling.Age < fallTime) continue;
                falling.Transform.gameObject.SetActive(false);
                _falling.RemoveAt(i);
            }
        }

        private bool LosesLastSupport(DungeonPiece piece, int cell)
        {
            int other = piece.Item.OwnerA == cell ? piece.Item.OwnerB : piece.Item.OwnerA;
            return other < 0 || _state[other] == CellState.Gone;
        }

        private void HoldIn(int cell, DungeonPiece piece)
        {
            if (cell < 0) return;
            (_held[cell] ?? (_held[cell] = new List<DungeonPiece>())).Add(piece);
        }
    }
}
