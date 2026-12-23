namespace UsenetDesk.Core.Servers {
    /// <summary>The user's "Posting on my account" setting for a news server.</summary>
    public enum PostingMode {
        /// <summary>Follow what the server reports (default).</summary>
        Auto = 0,
        /// <summary>Offer the server for posting even if it reports that posting is not allowed.</summary>
        Enabled = 1,
        /// <summary>Never post through this server.</summary>
        Disabled = 2,
    }
}
