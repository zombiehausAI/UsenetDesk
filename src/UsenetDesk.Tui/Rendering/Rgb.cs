namespace UsenetDesk.Tui.Rendering {
    public readonly record struct Rgb(byte R, byte G, byte B) {
        /// <summary>Reads "#rrggbb", which is the only form themes may use.</summary>
        public static Rgb Parse(string hex, Rgb fallback) {
            if (hex.Length == 7 && hex[0] == '#'
                && byte.TryParse(hex.AsSpan(1, 2), System.Globalization.NumberStyles.HexNumber, null, out var r)
                && byte.TryParse(hex.AsSpan(3, 2), System.Globalization.NumberStyles.HexNumber, null, out var g)
                && byte.TryParse(hex.AsSpan(5, 2), System.Globalization.NumberStyles.HexNumber, null, out var b)) {
                return new Rgb(r, g, b);
            }

            return fallback;
        }

        /// <summary>The nearest entry of the xterm 256-colour cube or grey ramp, for terminals without true colour.</summary>
        public int ToAnsi256() {
            if (R == G && G == B) {
                if (R < 8) {
                    return 16;
                }

                return R > 248 ? 231 : 232 + ((R - 8) * 24 / 247);
            }

            return 16 + (36 * Level(R)) + (6 * Level(G)) + Level(B);
        }

        private static int Level(byte value) {
            return value < 48 ? 0 : value < 115 ? 1 : (value - 35) / 40;
        }
    }
}
