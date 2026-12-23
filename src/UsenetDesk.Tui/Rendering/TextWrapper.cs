using System.Text;

namespace UsenetDesk.Tui.Rendering {
    public static class TextWrapper {
        /// <summary>Wraps a body to a width, keeping blank lines and the indentation of quoted lines. Words longer than the width are broken.</summary>
        public static IReadOnlyList<string> Wrap(string text, int width) {
            var lines = new List<string>();
            foreach (var raw in text.Replace("\t", "    ").Split('\n')) {
                WrapLine(raw.TrimEnd(), Math.Max(4, width), lines);
            }

            return lines;
        }

        private static void WrapLine(string line, int width, List<string> lines) {
            if (CharWidth.Of(line) <= width) {
                lines.Add(line);
                return;
            }

            var prefix = new string(line.TakeWhile(ch => ch is '>' or ' ').ToArray());
            var current = new StringBuilder(prefix);
            foreach (var word in line[prefix.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
                var pieces = CharWidth.Of(word) > width - prefix.Length ? Break(word, width - prefix.Length) : [word];
                foreach (var piece in pieces) {
                    var spacer = current.Length > prefix.Length ? 1 : 0;
                    if (CharWidth.Of(current.ToString()) + spacer + CharWidth.Of(piece) > width && current.Length > prefix.Length) {
                        lines.Add(current.ToString());
                        current.Clear().Append(prefix);
                        spacer = 0;
                    }

                    current.Append(spacer == 1 ? " " : string.Empty).Append(piece);
                }
            }

            lines.Add(current.ToString());
        }

        private static List<string> Break(string word, int width) {
            var parts = new List<string>();
            var part = new StringBuilder();
            var used = 0;
            foreach (var rune in word.EnumerateRunes()) {
                var w = CharWidth.Of(rune);
                if (used + w > width && part.Length > 0) {
                    parts.Add(part.ToString());
                    part.Clear();
                    used = 0;
                }

                part.Append(rune.ToString());
                used += w;
            }

            parts.Add(part.ToString());
            return parts;
        }
    }
}
