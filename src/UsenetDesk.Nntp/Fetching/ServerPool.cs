using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Nntp.Fetching {
    /// <summary>One configured server as the fetcher sees it.</summary>
    public sealed record ServerPool(Guid ServerId, string Name, int Priority, bool FillOnly, NntpConnectionPool Pool);
}
