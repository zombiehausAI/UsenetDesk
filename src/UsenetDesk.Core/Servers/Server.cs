namespace UsenetDesk.Core.Servers {
    public sealed class Server {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public string Name { get; set; } = string.Empty;

        public string Host { get; set; } = string.Empty;

        public int Port { get; set; } = 563;

        public bool UseTls { get; set; } = true;

        public string Username { get; set; } = string.Empty;

        /// <summary>The password, protected by ISecretStore with the context "server:{Id}:password".</summary>
        public string ProtectedPassword { get; set; } = string.Empty;

        /// <summary>Lower numbers are tried first.</summary>
        public int Priority { get; set; }

        public int MaxConnections { get; set; } = 8;

        /// <summary>Connections kept free for reading so downloads never starve the reader.</summary>
        public int ReservedReadConnections { get; set; } = 2;

        /// <summary>Block accounts: only used to fill articles other servers lack.</summary>
        public bool FillOnly { get; set; }

        public bool Enabled { get; set; } = true;

        public PostingMode PostingMode { get; set; } = PostingMode.Auto;

        public PostingCapability PostingCapability { get; set; } = PostingCapability.Unknown;

        /// <summary>The server's own words from the last posting check or refusal, shown next to the setting.</summary>
        public string PostingReport { get; set; } = string.Empty;

        public DateTimeOffset? PostingCheckedAt { get; set; }

        /// <summary>True when this server should be offered for posting.</summary>
        public bool CanPost => Enabled && PostingMode switch {
            PostingMode.Disabled => false,
            PostingMode.Enabled => true,
            _ => PostingCapability == PostingCapability.Allowed,
        };
    }
}
