using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Tests {
    /// <summary>Writes keys as text: plain characters type themselves, and names in angle brackets are special keys, such as &lt;enter&gt;.</summary>
    internal static class KeyScript {
        public static IEnumerable<Key> Parse(string script) {
            for (var i = 0; i < script.Length; i++) {
                if (script[i] == '<' && script.IndexOf('>', i) is var end and > 0) {
                    yield return Named(script[(i + 1)..end]);
                    i = end;
                } else {
                    yield return Key.Of(script[i]);
                }
            }
        }

        private static Key Named(string name) {
            return name switch {
                "enter" => Key.Special(KeyCode.Enter),
                "esc" => Key.Special(KeyCode.Escape),
                "tab" => Key.Special(KeyCode.Tab),
                "down" => Key.Special(KeyCode.Down),
                "up" => Key.Special(KeyCode.Up),
                "bs" => Key.Special(KeyCode.Backspace),
                "pgdn" => Key.Special(KeyCode.PageDown),
                "sp" => Key.Of(' '),
                _ => throw new ArgumentException($"Unknown key {name}"),
            };
        }
    }
}
