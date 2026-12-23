using UsenetDesk.Core.Articles;

namespace UsenetDesk.Core.Search {
    /// <summary>Full-text search over stored headers (subject and sender). One interface so other databases can provide it later.</summary>
    public interface IArticleSearch {
        Task<IReadOnlyList<ArticleSummary>> SearchAsync(string query, int limit, CancellationToken cancellationToken);
    }
}
