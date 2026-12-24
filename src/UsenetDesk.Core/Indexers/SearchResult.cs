namespace UsenetDesk.Core.Indexers {
    /// <summary>
    /// One release found by an indexer. ResultId is what the indexer needs to hand out the NZB later;
    /// it is never a URL, because those can carry the API key.
    /// </summary>
    public sealed record SearchResult(
        Guid IndexerId,
        string IndexerName,
        string ResultId,
        string Title,
        long Size,
        DateTimeOffset PostedAt,
        string Poster,
        string Group,
        string Category,
        int Grabs);
}
