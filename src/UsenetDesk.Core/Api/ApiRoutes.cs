namespace UsenetDesk.Core.Api {
    /// <summary>The local API paths, shared by the daemon and every client.</summary>
    public static class ApiRoutes {
        public const string Status = "/api/status";
        public const string UnlockSecrets = "/api/secrets/unlock";
        public const string EventsHub = "/hubs/events";
    }
}
