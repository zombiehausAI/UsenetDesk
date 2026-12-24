namespace UsenetDesk.Core.Indexers {
    /// <summary>A source of releases. Newznab is the first; others can follow without touching callers.</summary>
    public interface ISearchProvider {
        Guid Id { get; }

        string Name { get; }

        Task<ProviderCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken);

        Task<IReadOnlyList<SearchResult>> SearchAsync(SearchQuery query, CancellationToken cancellationToken);

        /// <summary>Fetches the NZB for a result. Called only when the user chooses to get it.</summary>
        Task<byte[]> GetNzbAsync(string resultId, CancellationToken cancellationToken);
    }
}
