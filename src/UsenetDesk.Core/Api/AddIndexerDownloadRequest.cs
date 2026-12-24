namespace UsenetDesk.Core.Api {
    /// <summary>Get a release found by search: the daemon fetches the NZB from that indexer, then queues it.</summary>
    public sealed record AddIndexerDownloadRequest(Guid IndexerId, string ResultId, string Name, bool Unpack = true);
}
