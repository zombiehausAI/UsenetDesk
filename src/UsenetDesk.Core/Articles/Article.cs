namespace UsenetDesk.Core.Articles {
    /// <summary>An article header, unique by Message-ID. Article numbers differ per server, so they live in ArticleLocation.</summary>
    public sealed class Article {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public string MessageId { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;

        public string From { get; set; } = string.Empty;

        public DateTimeOffset Date { get; set; }

        /// <summary>The References header: Message-IDs of ancestors, oldest first, space separated.</summary>
        public string References { get; set; } = string.Empty;

        public long Bytes { get; set; }

        public int Lines { get; set; }

        public bool IsRead { get; set; }

        public List<ArticleLocation> Locations { get; set; } = [];
    }
}
