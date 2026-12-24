namespace UsenetDesk.Core.Api {
    /// <summary>Names of messages the daemon pushes to connected clients over SignalR.</summary>
    public static class EventNames {
        public const string StatusChanged = "StatusChanged";
        public const string DownloadsChanged = "DownloadsChanged";
    }
}
