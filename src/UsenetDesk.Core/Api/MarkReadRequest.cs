namespace UsenetDesk.Core.Api {
    public sealed record MarkReadRequest(IReadOnlyList<Guid> ArticleIds, bool Read);
}
