namespace UsenetDesk.Tui.Rendering {
    public static class ColorModeDetector {
        /// <summary>Follows the NO_COLOR convention first, then the terminal's own claim about colour depth.</summary>
        public static ColorMode Detect(Func<string, string?> environment) {
            if (!string.IsNullOrEmpty(environment("NO_COLOR"))) {
                return ColorMode.None;
            }

            var term = environment("TERM") ?? string.Empty;
            if (term == "dumb") {
                return ColorMode.None;
            }

            var colorTerm = environment("COLORTERM") ?? string.Empty;
            if (colorTerm.Contains("truecolor", StringComparison.OrdinalIgnoreCase) || colorTerm.Contains("24bit", StringComparison.OrdinalIgnoreCase)) {
                return ColorMode.TrueColor;
            }

            return ColorMode.Ansi256;
        }
    }
}
