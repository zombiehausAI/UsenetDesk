using UsenetDesk.Core.Servers;

namespace UsenetDesk.Core.Groups {
    /// <summary>A newsgroup as one server carries it, with that server's article number range (watermarks).</summary>
    public sealed class ServerGroup {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public Guid ServerId { get; set; }

        public Server? Server { get; set; }

        public Guid NewsgroupId { get; set; }

        public Newsgroup? Newsgroup { get; set; }

        public long LowWatermark { get; set; }

        public long HighWatermark { get; set; }

        /// <summary>The highest article number already fetched from this server.</summary>
        public long LastFetched { get; set; }

        public PostingStatus PostingStatus { get; set; } = PostingStatus.Unknown;

        public DateTimeOffset? SyncedAt { get; set; }
    }
}
