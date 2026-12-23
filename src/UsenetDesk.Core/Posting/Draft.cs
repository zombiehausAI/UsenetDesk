namespace UsenetDesk.Core.Posting {
    /// <summary>An unsent post. Saved automatically; kept (with the reason) when sending fails. MessageId is fixed when the draft is made so a retry can never duplicate a post.</summary>
    public sealed class Draft {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public DraftKind Kind { get; set; }

        public string Newsgroups { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;

        public string References { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;

        public Guid? IdentityId { get; set; }

        public Guid? ServerId { get; set; }

        public string MessageId { get; set; } = string.Empty;

        public string LastError { get; set; } = string.Empty;

        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
