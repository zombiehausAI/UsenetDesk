namespace UsenetDesk.Core.Theming {
    /// <summary>A theme file. Unknown properties are ignored so newer themes still load; missing ones fall back to the default.</summary>
    public sealed class Theme {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        public string Name { get; set; } = string.Empty;

        /// <summary>"dark" or "light": which built-in theme fills any gaps.</summary>
        public string Mode { get; set; } = "dark";

        public ThemeColors Colors { get; set; } = new();
    }
}
