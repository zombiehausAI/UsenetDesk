namespace UsenetDesk.Core.Theming {
    /// <summary>The color tokens of a theme, as "#RRGGBB". Every front end takes its colors from here.</summary>
    public sealed class ThemeColors {
        public string Background { get; set; } = string.Empty;

        public string Surface { get; set; } = string.Empty;

        public string SurfaceAlt { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;

        public string TextMuted { get; set; } = string.Empty;

        public string Accent { get; set; } = string.Empty;

        public string AccentText { get; set; } = string.Empty;

        public string Border { get; set; } = string.Empty;

        public string Success { get; set; } = string.Empty;

        public string Warning { get; set; } = string.Empty;

        public string Danger { get; set; } = string.Empty;

        public string Selection { get; set; } = string.Empty;

        public string SelectionText { get; set; } = string.Empty;

        public string Link { get; set; } = string.Empty;
    }
}
