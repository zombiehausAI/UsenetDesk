using System.Globalization;
using System.Text;

namespace UsenetDesk.Tui.Rendering {
    /// <summary>Turns a buffer into escape sequences, sending only the cells that changed since the last frame.</summary>
    public sealed class AnsiRenderer {
        private readonly ColorMode _mode;
        private ScreenBuffer? _previous;

        public AnsiRenderer(ColorMode mode) {
            _mode = mode;
        }

        /// <summary>Forces the next frame to repaint everything, for example after returning from an editor.</summary>
        public void Invalidate() {
            _previous = null;
        }

        public string Render(ScreenBuffer buffer) {
            var full = _previous is null || _previous.Width != buffer.Width || _previous.Height != buffer.Height;
            var output = new StringBuilder();
            Style? current = null;
            for (var y = 0; y < buffer.Height; y++) {
                for (var x = 0; x < buffer.Width; x++) {
                    var cell = buffer[x, y];
                    if (cell.Text.Length == 0 || (!full && _previous![x, y] == cell)) {
                        continue;
                    }

                    output.Append("\u001b[").Append(y + 1).Append(';').Append(x + 1).Append('H');
                    if (current != cell.Style) {
                        AppendStyle(output, cell.Style);
                        current = cell.Style;
                    }

                    output.Append(cell.Text);
                }
            }

            if (output.Length > 0) {
                output.Append("\u001b[0m");
            }

            _previous = Copy(buffer);
            return output.ToString();
        }

        private static ScreenBuffer Copy(ScreenBuffer source) {
            var copy = new ScreenBuffer(source.Width, source.Height, default);
            for (var y = 0; y < source.Height; y++) {
                for (var x = 0; x < source.Width; x++) {
                    copy[x, y] = source[x, y];
                }
            }

            return copy;
        }

        private void AppendStyle(StringBuilder output, Style style) {
            output.Append("\u001b[0");
            if (style.Bold) {
                output.Append(";1");
            }

            if (style.Dim) {
                output.Append(";2");
            }

            if (style.Reverse) {
                output.Append(";7");
            }

            if (_mode == ColorMode.TrueColor) {
                output.Append(CultureInfo.InvariantCulture, $";38;2;{style.Foreground.R};{style.Foreground.G};{style.Foreground.B}");
                output.Append(CultureInfo.InvariantCulture, $";48;2;{style.Background.R};{style.Background.G};{style.Background.B}");
            } else if (_mode == ColorMode.Ansi256) {
                output.Append(CultureInfo.InvariantCulture, $";38;5;{style.Foreground.ToAnsi256()};48;5;{style.Background.ToAnsi256()}");
            }

            output.Append('m');
        }
    }
}
