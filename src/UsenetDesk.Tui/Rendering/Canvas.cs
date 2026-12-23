using System.Text;

namespace UsenetDesk.Tui.Rendering {
    /// <summary>A drawing area inside a buffer. Everything drawn is clipped to it, so a view cannot overwrite its neighbours.</summary>
    public sealed class Canvas {
        private readonly ScreenBuffer _buffer;
        private readonly int _left;
        private readonly int _top;

        public Canvas(ScreenBuffer buffer, int left, int top, int width, int height) {
            _buffer = buffer;
            _left = Math.Max(0, left);
            _top = Math.Max(0, top);
            Width = Math.Max(0, Math.Min(width, buffer.Width - _left));
            Height = Math.Max(0, Math.Min(height, buffer.Height - _top));
        }

        public int Width { get; }

        public int Height { get; }

        public Canvas Sub(int left, int top, int width, int height) {
            return new Canvas(_buffer, _left + left, _top + top, Math.Min(width, Width - left), Math.Min(height, Height - top));
        }

        public void Fill(Style style) {
            for (var y = 0; y < Height; y++) {
                Text(0, y, new string(' ', Width), style);
            }
        }

        /// <summary>Writes text at a position and returns the number of columns used. Text past the right edge is cut.</summary>
        public int Text(int x, int y, string text, Style style) {
            if (y < 0 || y >= Height) {
                return 0;
            }

            var column = x;
            foreach (var rune in text.EnumerateRunes()) {
                var width = CharWidth.Of(rune);
                if (width == 0) {
                    continue;
                }

                if (column < 0) {
                    column += width;
                    continue;
                }

                if (column + width > Width) {
                    break;
                }

                Put(column, y, rune, width, style);
                column += width;
            }

            return column - x;
        }

        /// <summary>Writes text padded or cut to exactly <paramref name="width"/> columns, with a "…" when it was cut.</summary>
        public void Fit(int x, int y, int width, string text, Style style) {
            var fitted = Truncate(text, width);
            Text(x, y, fitted + new string(' ', Math.Max(0, width - CharWidth.Of(fitted))), style);
        }

        public static string Truncate(string text, int width) {
            if (width <= 0) {
                return string.Empty;
            }

            if (CharWidth.Of(text) <= width) {
                return text;
            }

            var result = new StringBuilder();
            var used = 0;
            foreach (var rune in text.EnumerateRunes()) {
                var w = CharWidth.Of(rune);
                if (used + w > width - 1) {
                    break;
                }

                result.Append(rune.ToString());
                used += w;
            }

            return result.Append('…').ToString();
        }

        private void Put(int column, int y, Rune rune, int width, Style style) {
            _buffer[_left + column, _top + y] = new Cell(rune.ToString(), style);
            if (width == 2) {
                _buffer[_left + column + 1, _top + y] = new Cell(string.Empty, style);
            }
        }
    }
}
