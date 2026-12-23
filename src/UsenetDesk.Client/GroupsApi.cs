using UsenetDesk.Core.Api;
using UsenetDesk.Core.Retention;

namespace UsenetDesk.Client {
    public sealed class GroupsApi {
        private readonly ApiHttp _http;

        internal GroupsApi(ApiHttp http) {
            _http = http;
        }

        public Task<IReadOnlyList<GroupDto>> ListAsync(CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<GroupDto>>(ApiRoutes.Groups, cancellationToken);
        }

        public Task<GroupDto> SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken) {
            return _http.PostAsync<SubscribeRequest, GroupDto>(ApiRoutes.Subscribe, request, cancellationToken);
        }

        public Task UnsubscribeAsync(Guid id, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync<object>(HttpMethod.Delete, ApiRoutes.Group(id), null, cancellationToken);
        }

        public Task SetRetentionAsync(Guid id, RetentionPeriod? period, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync(HttpMethod.Put, ApiRoutes.Group(id) + "/retention", period, cancellationToken);
        }

        public Task<SyncResultDto> SyncAsync(Guid id, CancellationToken cancellationToken) {
            return _http.PostAsync<object, SyncResultDto>(ApiRoutes.Sync(id), new { }, cancellationToken);
        }
    }
}
