using UsenetDesk.Core.Api;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Client {
    public sealed class IndexersApi {
        private readonly ApiHttp _http;

        internal IndexersApi(ApiHttp http) {
            _http = http;
        }

        public Task<IReadOnlyList<IndexerDto>> ListAsync(CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<IndexerDto>>(ApiRoutes.Indexers, cancellationToken);
        }

        public Task<IndexerDto> CreateAsync(IndexerInput input, CancellationToken cancellationToken) {
            return _http.PostAsync<IndexerInput, IndexerDto>(ApiRoutes.Indexers, input, cancellationToken);
        }

        public Task<IndexerDto> UpdateAsync(Guid id, IndexerInput input, CancellationToken cancellationToken) {
            return _http.PutAsync<IndexerInput, IndexerDto>($"{ApiRoutes.Indexers}/{id}", input, cancellationToken);
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync<object>(HttpMethod.Delete, $"{ApiRoutes.Indexers}/{id}", null, cancellationToken);
        }

        public Task<IndexerTestResult> TestAsync(IndexerInput input, CancellationToken cancellationToken) {
            return _http.PostAsync<IndexerInput, IndexerTestResult>($"{ApiRoutes.Indexers}/test", input, cancellationToken);
        }

        public Task<IndexerTestResult> TestSavedAsync(Guid id, CancellationToken cancellationToken) {
            return _http.PostAsync<object, IndexerTestResult>($"{ApiRoutes.Indexers}/{id}/test", new { }, cancellationToken);
        }

        public Task<ReleaseSearchResponse> SearchAsync(SearchQuery query, CancellationToken cancellationToken) {
            return _http.PostAsync<SearchQuery, ReleaseSearchResponse>(ApiRoutes.ReleaseSearch, query, cancellationToken);
        }
    }
}
