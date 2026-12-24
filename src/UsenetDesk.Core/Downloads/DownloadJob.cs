namespace UsenetDesk.Core.Downloads {
    public sealed class DownloadJob {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public string Name { get; set; } = string.Empty;

        public DownloadState State { get; set; } = DownloadState.Queued;

        /// <summary>Lower numbers run first.</summary>
        public long Position { get; set; }

        public long TotalBytes { get; set; }

        public long DoneBytes { get; set; }

        public int FailedSegments { get; set; }

        /// <summary>The latest progress note or, when failed, the reason, written for the user.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>The archive password from the NZB or the user, protected by ISecretStore with the context "download:{Id}:password".</summary>
        public string ProtectedPassword { get; set; } = string.Empty;

        public bool Unpack { get; set; } = true;

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset? CompletedAt { get; set; }

        /// <summary>Where the finished files went.</summary>
        public string ResultPath { get; set; } = string.Empty;
    }
}
