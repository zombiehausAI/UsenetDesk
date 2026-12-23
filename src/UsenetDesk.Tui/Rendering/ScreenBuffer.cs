using System.Text;

namespace UsenetDesk.Tui.Rendering {
    public sealed class ScreenBuffer {
        private readonly Cell[] _cells;

        public ScreenBuffer(int width, int height, Style fill) {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            _cells = new Cell[Width * Height];
            Clear(fill);
        }

        public int Width { get; }

        public int Height { get; }

        public Cell this[int x, int y] {
            get => _cells[(y * Width) + x];
            set => _cells[(y * Width) + x] = value;
        }

        public void Clear(Style fill) {
            Array.Fill(_cells, new Cell(" ", fill));
        }

        /// <summary>The visible text, one line per row, with trailing spaces removed. Used by tests and by plain-text output.</summary>
        public string ToText() {
            var text = new StringBuilder();
            for (var y = 0; y < Height; y++) {
                var line = new StringBuilder();
                for (var x = 0; x < Width; x++) {
                    line.Append(this[x, y].Text);
                }

                text.Append(line.ToString().TrimEnd()).Append('\n');
            }

            return text.ToString();
        }
    }
}
