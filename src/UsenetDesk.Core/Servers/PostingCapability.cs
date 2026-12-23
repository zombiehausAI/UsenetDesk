namespace UsenetDesk.Core.Servers {
    /// <summary>What a server last reported about posting (RFC 3977 greeting and CAPABILITIES).</summary>
    public enum PostingCapability {
        Unknown = 0,
        Allowed = 1,
        Prohibited = 2,
    }
}
