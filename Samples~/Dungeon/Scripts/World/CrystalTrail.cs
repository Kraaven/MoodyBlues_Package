using System.Collections.Generic;
using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Violet crystals that light the way home, one per cell along the shortest path. Only the ones
    /// near the player exist, taken from a small pool, and each goes out once it has been passed.
    /// </summary>
    public sealed class CrystalTrail : MonoBehaviour
    {
        [SerializeField] private Transform root;
        [SerializeField] private float height = 1.2f;
        [SerializeField] private float spacingSeconds = 0.12f;
        [SerializeField] private float visibleRange = 14f;
        [SerializeField] private float spinSpeed = 70f;

        private readonly List<int> _path = new List<int>(64);
        private readonly List<Transform> _shown = new List<Transform>(64);
        private readonly Stack<Transform> _pool = new Stack<Transform>(16);
        private DungeonLayout _layout;
        private DungeonPalette _palette;
        private float _clock;
        private int _passed;

        public void Begin(DungeonLayout layout, DungeonPalette palette, int fromCell)
        {
            Clear();
            _layout = layout;
            _palette = palette;

            var steps = new int[layout.CellCount];
            for (int i = 0; i < steps.Length; i++) steps[i] = layout.Distance(i);

            for (int cell = fromCell; cell >= 0 && !layout.IsPlatform(cell); cell = GridPath.Downhill(layout, cell, steps))
            {
                _path.Add(cell);
                _shown.Add(null);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _shown.Count; i++) Hide(i);
            _path.Clear();
            _shown.Clear();
            _clock = 0f;
            _passed = 0;
        }

        public void Tick(float dt, Vector3 player)
        {
            if (_path.Count == 0) return;
            _clock += dt;

            int playerCell = _layout.CellAt(player);
            for (int i = _passed; i < _path.Count; i++)
            {
                if (_path[i] == playerCell) _passed = i + 1;
            }

            int revealed = Mathf.Min(_path.Count, Mathf.FloorToInt(_clock / spacingSeconds));
            float rangeSquared = visibleRange * visibleRange;
            for (int i = 0; i < _path.Count; i++)
            {
                Vector3 position = _layout.CellCentre(_path[i]) + Vector3.up * (height + Mathf.Sin(_clock * 2.5f + i) * 0.12f);
                bool wanted = i >= _passed && i < revealed && (position - player).sqrMagnitude < rangeSquared;
                if (!wanted)
                {
                    Hide(i);
                    continue;
                }

                if (_shown[i] == null) _shown[i] = Take();
                _shown[i].SetPositionAndRotation(position, Quaternion.Euler(0f, _clock * spinSpeed + i * 40f, 0f));
            }
        }

        private Transform Take()
        {
            Transform crystal = _pool.Count > 0 ? _pool.Pop() : Instantiate(_palette.Effect(EffectKind.Crystal), root).transform;
            crystal.gameObject.SetActive(true);
            return crystal;
        }

        private void Hide(int index)
        {
            Transform crystal = _shown[index];
            if (crystal == null) return;

            crystal.gameObject.SetActive(false);
            _pool.Push(crystal);
            _shown[index] = null;
        }
    }
}
