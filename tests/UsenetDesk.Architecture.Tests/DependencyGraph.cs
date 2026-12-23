namespace UsenetDesk.Architecture.Tests {
    /// <summary>The allowed project references, mirroring docs/architecture.md. Anything not listed is forbidden.</summary>
    internal static class DependencyGraph {
        public static readonly IReadOnlyDictionary<string, string[]> Allowed = new Dictionary<string, string[]> {
            ["UsenetDesk.Core"] = [],
            ["UsenetDesk.Security"] = ["UsenetDesk.Core"],
            ["UsenetDesk.Data"] = ["UsenetDesk.Core"],
            ["UsenetDesk.Data.Sqlite"] = ["UsenetDesk.Core", "UsenetDesk.Data"],
            ["UsenetDesk.Nntp"] = ["UsenetDesk.Core"],
            ["UsenetDesk.Newznab"] = ["UsenetDesk.Core"],
            ["UsenetDesk.Downloads"] = ["UsenetDesk.Core", "UsenetDesk.Nntp"],
            ["UsenetDesk.Updates"] = ["UsenetDesk.Core"],
            ["UsenetDesk.Client"] = ["UsenetDesk.Core"],
            ["UsenetDesk.Daemon"] = [
                "UsenetDesk.Core", "UsenetDesk.Security", "UsenetDesk.Data", "UsenetDesk.Data.Sqlite",
                "UsenetDesk.Nntp", "UsenetDesk.Newznab", "UsenetDesk.Downloads", "UsenetDesk.Updates",
            ],
            ["UsenetDesk.UI"] = ["UsenetDesk.Core", "UsenetDesk.Client", "UsenetDesk.Updates"],
            ["UsenetDesk.Tui"] = ["UsenetDesk.Core", "UsenetDesk.Client"],
            ["UsenetDesk.Tray"] = ["UsenetDesk.Core", "UsenetDesk.Client"],
        };
    }
}
