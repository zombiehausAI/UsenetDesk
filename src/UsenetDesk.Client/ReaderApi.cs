using UsenetDesk.Core.Api;
using UsenetDesk.Core.Articles;

namespace UsenetDesk.Client {
    public sealed class ReaderApi {
        private readonly ApiHttp _http;

        internal ReaderApi(ApiHttp http) {
            _http = http;
        }

        public Task<IReadOnlyList<ThreadDto>> GetThreadsAsync(Guid groupId, int limit, CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<ThreadDto>>(ApiRoutes.Threads(groupId, limit), cancellationToken);
        }

        public Task<ArticleContentDto> GetArticleAsync(Guid articleId, CancellationToken cancellationToken) {
            return _http.GetAsync<ArticleContentDto>(ApiRoutes.Article(articleId), cancellationToken);
        }

        public Task MarkReadAsync(IReadOnlyList<Guid> articleIds, bool read, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync(HttpMethod.Post, ApiRoutes.MarkRead, new MarkReadRequest(articleIds, read), cancellationToken);
        }

        public Task<IReadOnlyList<ArticleSummary>> SearchAsync(string query, int limit, CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<ArticleSummary>>($"{ApiRoutes.Search}?q={Uri.EscapeDataString(query)}&limit={limit}", cancellationToken);
        }
    }
}
