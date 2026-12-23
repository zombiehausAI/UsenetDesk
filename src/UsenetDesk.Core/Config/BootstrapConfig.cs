using UsenetDesk.Core.Retention;

namespace UsenetDesk.Core.Config {
    /// <summary>
    /// Settings that must be readable before the database opens. Stored in ~/.usenetdesk/config.json.
    /// Everything else lives in the database settings table.
    /// </summary>
    public sealed class BootstrapConfig {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>Only "sqlite" is available in this version.</summary>
        public string DatabaseProvider { get; set; } = "sqlite";

        /// <summary>Overrides the default database file. Empty means the default location.</summary>
        public string DatabasePath { get; set; } = string.Empty;

        public RetentionPeriod DefaultRetention { get; set; } = RetentionPeriod.Default;

        public bool CheckForUpdates { get; set; } = true;

        /// <summary>Name of the active theme; "system" follows the desktop light/dark setting.</summary>
        public string Theme { get; set; } = "system";
    }
}
