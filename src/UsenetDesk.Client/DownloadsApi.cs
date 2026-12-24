using UsenetDesk.Core.Api;

namespace UsenetDesk.Client {
    public sealed class DownloadsApi {
        private readonly ApiHttp _http;

        internal DownloadsApi(ApiHttp http) {
            _http = http;
        }

        public Task<IReadOnlyList<DownloadDto>> ListAsync(CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<DownloadDto>>(ApiRoutes.Downloads, cancellationToken);
        }

        public Task<DownloadDto> AddAsync(AddDownloadRequest request, CancellationToken cancellationToken) {
            return _http.PostAsync<AddDownloadRequest, DownloadDto>(ApiRoutes.Downloads, request, cancellationToken);
        }

        public Task<DownloadDto> AddFromIndexerAsync(AddIndexerDownloadRequest request, CancellationToken cancellationToken) {
            return _http.PostAsync<AddIndexerDownloadRequest, DownloadDto>(ApiRoutes.Downloads + "/from-indexer", request, cancellationToken);
        }

        public Task PauseAsync(Guid id, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync(HttpMethod.Post, $"{ApiRoutes.Downloads}/{id}/pause", new { }, cancellationToken);
        }

        public Task ResumeAsync(Guid id, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync(HttpMethod.Post, $"{ApiRoutes.Downloads}/{id}/resume", new { }, cancellationToken);
        }

        public Task RemoveAsync(Guid id, bool deleteFiles, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync<object>(HttpMethod.Delete, $"{ApiRoutes.Downloads}/{id}?deleteFiles={(deleteFiles ? "true" : "false")}", null, cancellationToken);
        }
    }
}
