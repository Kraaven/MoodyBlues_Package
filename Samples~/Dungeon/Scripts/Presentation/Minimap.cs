using UnityEngine;
using UnityEngine.UI;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// The corner map, drawn into a small texture from the layout itself. It reveals what the player
    /// has walked past and is redrawn only when something on it changes.
    /// </summary>
    public sealed class Minimap : MonoBehaviour
    {
        private const int CellPixels = 8;
        private const float CollapseShownSeconds = 1.5f;

        [SerializeField] private RawImage image;
        [SerializeField] private Color32 floor = new Color32(120, 108, 150, 235);
        [SerializeField] private Color32 platform = new Color32(170, 140, 220, 255);
        [SerializeField] private Color32 wall = new Color32(235, 228, 255, 255);
        [SerializeField] private Color32 collapsed = new Color32(120, 24, 32, 235);
        [SerializeField] private Color32 player = new Color32(255, 255, 255, 255);
        [SerializeField] private Color32 relic = new Color32(255, 200, 40, 255);

        private DungeonLayout _layout;
        private Texture2D _texture;
        private Color32[] _pixels;
        private bool[] _revealed;
        private float[] _fellAt;
        private int _playerCell;
        private bool _showRelic;
        private bool _dirty;
        private float _clock;
        private float _nextVanish;

        public void Begin(DungeonLayout layout)
        {
            _layout = layout;
            if (_texture == null)
            {
                int side = layout.Size * CellPixels;
                _texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                _pixels = new Color32[side * side];
                image.texture = _texture;
            }

            _revealed = new bool[layout.CellCount];
            _fellAt = new float[layout.CellCount];
            _playerCell = -1;
            _showRelic = true;
            _clock = 0f;
            _nextVanish = float.MaxValue;
            _dirty = true;
            image.enabled = true;
        }

        public void Hide() => image.enabled = false;

        /// <summary>Walking into a cell shows it and everything it opens onto.</summary>
        public void Visit(int cell)
        {
            if (cell == _playerCell) return;
            _playerCell = cell;
            _revealed[cell] = true;
            for (int side = 0; side < 4; side++)
            {
                int next = GridPath.Step(_layout, cell, side);
                if (next >= 0) _revealed[next] = true;
            }
            _dirty = true;
        }

        public void RemoveRelic()
        {
            _showRelic = false;
            _dirty = true;
        }

        public void Collapse(int cell)
        {
            _fellAt[cell] = Mathf.Max(0.01f, _clock);
            _nextVanish = Mathf.Min(_nextVanish, _clock + CollapseShownSeconds);
            _dirty = true;
        }

        public void Tick(float dt)
        {
            _clock += dt;
            if (_clock >= _nextVanish) _dirty = true;
            if (!_dirty || _layout == null) return;
            _dirty = false;
            Redraw();
        }

        private void Redraw()
        {
            System.Array.Clear(_pixels, 0, _pixels.Length);
            _nextVanish = float.MaxValue;

            for (int cell = 0; cell < _layout.CellCount; cell++)
            {
                if (!_layout.IsReachable(cell)) continue;

                bool fallen = _fellAt[cell] > 0f;
                if (fallen)
                {
                    float vanishAt = _fellAt[cell] + CollapseShownSeconds;
                    if (_clock >= vanishAt) continue;
                    _nextVanish = Mathf.Min(_nextVanish, vanishAt);
                    Fill(cell, 0, 0, CellPixels, CellPixels, collapsed);
                }
                else if (_revealed[cell] || _layout.IsPlatform(cell))
                {
                    DrawCell(cell);
                }
            }

            int relicCell = _layout.Index(_layout.Relic);
            if (_showRelic && _revealed[relicCell]) Fill(relicCell, 2, 2, 4, 4, relic);
            if (_playerCell >= 0) Fill(_playerCell, 2, 2, 4, 4, player);

            _texture.SetPixels32(_pixels);
            _texture.Apply(false);
        }

        private void DrawCell(int cell)
        {
            Fill(cell, 0, 0, CellPixels, CellPixels, _layout.IsPlatform(cell) ? platform : floor);
            if (_layout[cell][0] == Edge.Wall) Fill(cell, 0, CellPixels - 1, CellPixels, 1, wall);
            if (_layout[cell][1] == Edge.Wall) Fill(cell, CellPixels - 1, 0, 1, CellPixels, wall);
            if (_layout[cell][2] == Edge.Wall) Fill(cell, 0, 0, CellPixels, 1, wall);
            if (_layout[cell][3] == Edge.Wall) Fill(cell, 0, 0, 1, CellPixels, wall);
        }

        private void Fill(int cell, int x, int y, int width, int height, Color32 colour)
        {
            int side = _layout.Size * CellPixels;
            int left = _layout.X(cell) * CellPixels + x, bottom = _layout.Y(cell) * CellPixels + y;
            for (int row = bottom; row < bottom + height; row++)
            {
                for (int column = left; column < left + width; column++) _pixels[row * side + column] = colour;
            }
        }

        private void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }
    }
}
