using UsenetDesk.Core.Api;

namespace UsenetDesk.Client {
    public sealed class PostingApi {
        private readonly ApiHttp _http;

        internal PostingApi(ApiHttp http) {
            _http = http;
        }

        public Task<IReadOnlyList<IdentityDto>> ListIdentitiesAsync(CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<IdentityDto>>(ApiRoutes.Identities, cancellationToken);
        }

        public Task<IdentityDto> CreateIdentityAsync(IdentityInput input, CancellationToken cancellationToken) {
            return _http.PostAsync<IdentityInput, IdentityDto>(ApiRoutes.Identities, input, cancellationToken);
        }

        public Task<IdentityDto> UpdateIdentityAsync(Guid id, IdentityInput input, CancellationToken cancellationToken) {
            return _http.PutAsync<IdentityInput, IdentityDto>(ApiRoutes.Identity(id), input, cancellationToken);
        }

        public Task DeleteIdentityAsync(Guid id, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync<object>(HttpMethod.Delete, ApiRoutes.Identity(id), null, cancellationToken);
        }

        public Task<IReadOnlyList<DraftDto>> ListDraftsAsync(CancellationToken cancellationToken) {
            return _http.GetAsync<IReadOnlyList<DraftDto>>(ApiRoutes.Drafts, cancellationToken);
        }

        public Task<DraftDto> GetDraftAsync(Guid id, CancellationToken cancellationToken) {
            return _http.GetAsync<DraftDto>(ApiRoutes.Draft(id), cancellationToken);
        }

        public Task<DraftDto> SaveDraftAsync(Guid id, DraftInput input, CancellationToken cancellationToken) {
            return _http.PutAsync<DraftInput, DraftDto>(ApiRoutes.Draft(id), input, cancellationToken);
        }

        public Task DeleteDraftAsync(Guid id, CancellationToken cancellationToken) {
            return _http.SendNoContentAsync<object>(HttpMethod.Delete, ApiRoutes.Draft(id), null, cancellationToken);
        }

        public Task<DraftDto> NewPostAsync(Guid groupId, CancellationToken cancellationToken) {
            return _http.PostAsync<ComposeNewRequest, DraftDto>(ApiRoutes.ComposeNew, new ComposeNewRequest(groupId), cancellationToken);
        }

        public Task<DraftDto> ReplyAsync(Guid articleId, CancellationToken cancellationToken) {
            return _http.PostAsync<ComposeReplyRequest, DraftDto>(ApiRoutes.ComposeReply, new ComposeReplyRequest(articleId), cancellationToken);
        }

        public Task<PostPreviewDto> PreviewAsync(Guid draftId, Guid? serverId, CancellationToken cancellationToken) {
            return _http.GetAsync<PostPreviewDto>(ApiRoutes.PreviewDraft(draftId, serverId), cancellationToken);
        }

        public Task<PostResultDto> SendAsync(Guid draftId, Guid? serverId, CancellationToken cancellationToken) {
            return _http.PostAsync<PostRequest, PostResultDto>(ApiRoutes.SendDraft(draftId), new PostRequest(serverId), cancellationToken);
        }
    }
}
