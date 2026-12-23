namespace UsenetDesk.Core.Posting {
    /// <summary>Who a post comes from: the name and address on the From line, and an optional signature.</summary>
    public sealed class Identity {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        /// <summary>A label for choosing between identities, for example "Work".</summary>
        public string Label { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Signature { get; set; } = string.Empty;

        public bool IsDefault { get; set; }
    }
}
