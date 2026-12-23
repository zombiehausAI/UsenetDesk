using System.Text;

namespace UsenetDesk.Tui.Terminal {
    /// <summary>Turns bytes from a terminal into keys. Unknown escape sequences are dropped rather than typed into a field.</summary>
    public static class KeyParser {
        public static IReadOnlyList<Key> Parse(ReadOnlySpan<byte> bytes) {
            var keys = new List<Key>();
            var i = 0;
            while (i < bytes.Length) {
                var b = bytes[i];
                if (b == 0x1b) {
                    i += ParseEscape(bytes[i..], keys);
                } else if (b is (byte)'\r' or (byte)'\n') {
                    keys.Add(Key.Special(KeyCode.Enter));
                    i++;
                } else if (b == (byte)'\t') {
                    keys.Add(Key.Special(KeyCode.Tab));
                    i++;
                } else if (b is 0x7f or 0x08) {
                    keys.Add(Key.Special(KeyCode.Backspace));
                    i++;
                } else if (b < 0x20) {
                    keys.Add(new Key(KeyCode.Character, ((char)(b + 0x60)).ToString(), Ctrl: true));
                    i++;
                } else {
                    i += ParseText(bytes[i..], keys);
                }
            }

            return keys;
        }

        private static int ParseText(ReadOnlySpan<byte> bytes, List<Key> keys) {
            var length = bytes[0] switch {
                >= 0xf0 => 4,
                >= 0xe0 => 3,
                >= 0xc0 => 2,
                _ => 1,
            };
            length = Math.Min(length, bytes.Length);
            var text = Encoding.UTF8.GetString(bytes[..length]);
            if (!text.Contains('\uFFFD', StringComparison.Ordinal)) {
                keys.Add(new Key(KeyCode.Character, text));
            }

            return length;
        }

        private static int ParseEscape(ReadOnlySpan<byte> bytes, List<Key> keys) {
            if (bytes.Length == 1 || (bytes[1] != (byte)'[' && bytes[1] != (byte)'O')) {
                keys.Add(Key.Special(KeyCode.Escape));
                return 1;
            }

            var end = 2;
            while (end < bytes.Length && bytes[end] is >= 0x30 and <= 0x3f) {
                end++;
            }

            if (end >= bytes.Length) {
                return bytes.Length;
            }

            var parameters = Encoding.ASCII.GetString(bytes[2..end]);
            var code = Map((char)bytes[end], parameters);
            if (code is { } known) {
                keys.Add(Key.Special(known));
            }

            return end + 1;
        }

        private static KeyCode? Map(char final, string parameters) {
            return final switch {
                'A' => KeyCode.Up,
                'B' => KeyCode.Down,
                'C' => KeyCode.Right,
                'D' => KeyCode.Left,
                'H' => KeyCode.Home,
                'F' => KeyCode.End,
                'Z' => KeyCode.BackTab,
                '~' => parameters switch {
                    "1" or "7" => KeyCode.Home,
                    "4" or "8" => KeyCode.End,
                    "3" => KeyCode.Delete,
                    "5" => KeyCode.PageUp,
                    "6" => KeyCode.PageDown,
                    _ => null,
                },
                _ => null,
            };
        }
    }
}
