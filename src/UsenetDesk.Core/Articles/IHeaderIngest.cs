namespace UsenetDesk.Core.Articles {
    /// <summary>Stores fetched headers in bulk. Anything older than the cutoff is dropped, never stored.</summary>
    public interface IHeaderIngest {
        Task<IngestResult> IngestAsync(Guid serverGroupId, IReadOnlyList<ArticleHeader> headers, DateTimeOffset cutoff, CancellationToken cancellationToken);
    }
}
