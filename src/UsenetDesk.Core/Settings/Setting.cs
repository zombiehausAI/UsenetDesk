namespace UsenetDesk.Core.Settings {
    /// <summary>One named setting. Values are JSON text so any setting can be exported and imported the same way.</summary>
    public sealed class Setting {
        public string Key { get; set; } = string.Empty;

        public string Value { get; set; } = string.Empty;
    }
}
