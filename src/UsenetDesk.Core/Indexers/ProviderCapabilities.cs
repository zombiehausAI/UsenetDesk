namespace UsenetDesk.Core.Indexers {
    public sealed record ProviderCapabilities(
        string Title,
        bool SupportsSearch,
        bool SupportsTv,
        bool SupportsMovie,
        int MaxResults,
        IReadOnlyList<IndexerCategory> Categories);
}
