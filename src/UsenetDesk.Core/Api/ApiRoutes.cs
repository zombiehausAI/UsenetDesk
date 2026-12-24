namespace UsenetDesk.Core.Api {
    /// <summary>The local API paths, shared by the daemon and every client.</summary>
    public static class ApiRoutes {
        public const string Status = "/api/status";
        public const string UnlockSecrets = "/api/secrets/unlock";
        public const string EventsHub = "/hubs/events";

        public const string Servers = "/api/servers";
        public const string Indexers = "/api/indexers";
        public const string Downloads = "/api/downloads";
        public const string ReleaseSearch = "/api/releases/search";
        public const string TestServer = "/api/servers/test";
        public const string Groups = "/api/groups";
        public const string Subscribe = "/api/groups/subscribe";
        public const string Search = "/api/search";
        public const string MarkRead = "/api/articles/read";
        public const string Identities = "/api/identities";
        public const string Drafts = "/api/drafts";
        public const string ComposeReply = "/api/compose/reply";
        public const string ComposeNew = "/api/compose/new";

        public static string Server(Guid id) {
            return $"{Servers}/{id}";
        }

        public static string TestSavedServer(Guid id) {
            return $"{Servers}/{id}/test";
        }

        public static string BrowseServerGroups(Guid serverId, string filter) {
            return $"{Servers}/{serverId}/groups?filter={Uri.EscapeDataString(filter)}";
        }

        public static string Group(Guid id) {
            return $"{Groups}/{id}";
        }

        public static string Sync(Guid groupId) {
            return $"{Groups}/{groupId}/sync";
        }

        public static string Threads(Guid groupId, int limit) {
            return $"{Groups}/{groupId}/threads?limit={limit}";
        }

        public static string Identity(Guid id) {
            return $"{Identities}/{id}";
        }

        public static string Draft(Guid id) {
            return $"{Drafts}/{id}";
        }

        public static string PreviewDraft(Guid id, Guid? serverId) {
            return $"{Drafts}/{id}/preview" + (serverId is null ? string.Empty : $"?serverId={serverId}");
        }

        public static string SendDraft(Guid id) {
            return $"{Drafts}/{id}/send";
        }

        public static string Attachment(Guid articleId, int index) {
            return $"/api/articles/{articleId}/attachments/{index}";
        }

        public static string Article(Guid id) {
            return $"/api/articles/{id}";
        }
    }
}
