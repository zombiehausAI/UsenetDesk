using System.Text;

namespace UsenetDesk.Core.Text {
    /// <summary>
    /// Makes message text safe to show anywhere, including a terminal: removes escape sequences and control
    /// characters (which could move the cursor, change the title or fake output) and keeps newlines and tabs.
    /// </summary>
    public static class TextSanitizer {
        public static string ForDisplay(string? text) {
            if (string.IsNullOrEmpty(text)) {
                return string.Empty;
            }

            var output = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++) {
                var c = text[i];
                if (c == '\u001b') {
                    i = SkipEscapeSequence(text, i);
                } else if (c == '\r') {
                    if (i + 1 >= text.Length || text[i + 1] != '\n') {
                        output.Append('\n');
                    }
                } else if (c is '\n' or '\t' || !IsUnsafeControl(c)) {
                    output.Append(c);
                }
            }

            return output.ToString();
        }

        /// <summary>For single-line fields such as Subject and From: also folds line breaks into spaces.</summary>
        public static string ForSingleLine(string? text) {
            return ForDisplay(text).Replace('\n', ' ').Replace('\t', ' ').Trim();
        }

        private static bool IsUnsafeControl(char c) {
            return c < ' ' || c == '\u007f' || (c >= '\u0080' && c <= '\u009f') || c is '\u202a' or '\u202b' or '\u202c' or '\u202d' or '\u202e' or '\u2066' or '\u2067' or '\u2068' or '\u2069';
        }

        /// <summary>Returns the index of the last character that belongs to the sequence starting at <paramref name="start"/>.</summary>
        private static int SkipEscapeSequence(string text, int start) {
            var i = start + 1;
            if (i >= text.Length) {
                return start;
            }

            if (text[i] == '[') {
                i++;
                while (i < text.Length && text[i] is >= '\u0020' and <= '\u003f') {
                    i++;
                }

                return i < text.Length ? i : text.Length - 1;
            }

            if (text[i] == ']' || text[i] == 'P' || text[i] == '_' || text[i] == '^') {
                i++;
                while (i < text.Length && text[i] != '\u0007' && !(text[i] == '\u001b' && i + 1 < text.Length && text[i + 1] == '\\')) {
                    i++;
                }

                if (i < text.Length && text[i] == '\u001b') {
                    i++;
                }

                return Math.Min(i, text.Length - 1);
            }

            return i;
        }
    }
}
