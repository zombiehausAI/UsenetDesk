namespace UsenetDesk.Core.Indexers {
    public sealed class Indexer {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public string Name { get; set; } = string.Empty;

        /// <summary>The site's address without "/api", for example https://indexer.example.</summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>The API key, protected by ISecretStore with the context "indexer:{Id}:apikey".</summary>
        public string ProtectedApiKey { get; set; } = string.Empty;

        public bool Enabled { get; set; } = true;

        /// <summary>Lower numbers win when the same release is found on several indexers.</summary>
        public int Priority { get; set; }

        /// <summary>The shortest gap between requests, so a limited plan is not used up by one search.</summary>
        public int MinSecondsBetweenRequests { get; set; } = 1;
    }
}
