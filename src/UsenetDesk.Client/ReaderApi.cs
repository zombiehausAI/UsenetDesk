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

        /// <summary>Downloads one attachment. The type reported is decided from the file's contents.</summary>
        public async Task<AttachmentData> GetAttachmentAsync(Guid articleId, int index, CancellationToken cancellationToken) {
            using var response = await _http.SendRawAsync(HttpMethod.Get, ApiRoutes.Attachment(articleId, index), cancellationToken);
            var name = response.Headers.TryGetValues("X-Attachment-Name", out var values) ? Uri.UnescapeDataString(values.First()) : "attachment";
            return new AttachmentData(name, response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream", await response.Content.ReadAsByteArrayAsync(cancellationToken));
        }

        public Task MarkReadAsync(IReadOnlyList<Guid> articleIds, bool read, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync(HttpMethod.Post, ApiRoutes.MarkRead, new MarkReadRequest(articleIds, read), cancellationToken);
        }

        public Task<IReadOnlyList<ArticleSummary>> SearchAsync(string query, int limit, CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<ArticleSummary>>($"{ApiRoutes.Search}?q={Uri.EscapeDataString(query)}&limit={limit}", cancellationToken);
        }
    }
}
