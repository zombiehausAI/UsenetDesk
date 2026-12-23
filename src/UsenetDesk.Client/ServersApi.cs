using UsenetDesk.Core.Api;

namespace UsenetDesk.Client {
    public sealed class ServersApi {
        private readonly ApiHttp _http;

        internal ServersApi(ApiHttp http) {
            _http = http;
        }

        public Task<IReadOnlyList<ServerDto>> ListAsync(CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<ServerDto>>(ApiRoutes.Servers, cancellationToken);
        }

        public Task<ServerDto> CreateAsync(ServerInput input, CancellationToken cancellationToken) {
            return _http.PostAsync<ServerInput, ServerDto>(ApiRoutes.Servers, input, cancellationToken);
        }

        public Task<ServerDto> UpdateAsync(Guid id, ServerInput input, CancellationToken cancellationToken) {
            return _http.PutAsync<ServerInput, ServerDto>(ApiRoutes.Server(id), input, cancellationToken);
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync<object>(HttpMethod.Delete, ApiRoutes.Server(id), null, cancellationToken);
        }

        /// <summary>Tries the settings as entered, without saving.</summary>
        public Task<ConnectionTestResult> TestAsync(ServerInput input, CancellationToken cancellationToken) {
            return _http.PostAsync<ServerInput, ConnectionTestResult>(ApiRoutes.TestServer, input, cancellationToken);
        }

        public Task<ConnectionTestResult> TestSavedAsync(Guid id, CancellationToken cancellationToken) {
            return _http.PostAsync<object, ConnectionTestResult>(ApiRoutes.TestSavedServer(id), new { }, cancellationToken);
        }

        public Task<IReadOnlyList<BrowseGroupDto>> BrowseGroupsAsync(Guid serverId, string filter, CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<BrowseGroupDto>>(ApiRoutes.BrowseServerGroups(serverId, filter), cancellationToken);
        }
    }
}
