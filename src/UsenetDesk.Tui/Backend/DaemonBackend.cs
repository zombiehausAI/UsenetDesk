using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Groups;

namespace UsenetDesk.Tui.Backend {
    public sealed class DaemonBackend : ITuiBackend {
        private const int ThreadLimit = 2000;
        private const int SearchLimit = 200;
        private readonly DaemonClient _client;

        public DaemonBackend(DaemonClient client) {
            _client = client;
        }

        public Task<IReadOnlyList<ServerDto>> ListServersAsync(CancellationToken cancellationToken) {
            return _client.Servers.ListAsync(cancellationToken);
        }

        public Task<ServerDto> CreateServerAsync(ServerInput input, CancellationToken cancellationToken) {
            return _client.Servers.CreateAsync(input, cancellationToken);
        }

        public Task<ConnectionTestResult> TestServerAsync(ServerInput input, CancellationToken cancellationToken) {
            return _client.Servers.TestAsync(input, cancellationToken);
        }

        public Task<IReadOnlyList<BrowseGroupDto>> BrowseGroupsAsync(Guid serverId, string filter, CancellationToken cancellationToken) {
            return _client.Servers.BrowseGroupsAsync(serverId, filter, cancellationToken);
        }

        public Task<IReadOnlyList<GroupDto>> ListGroupsAsync(CancellationToken cancellationToken) {
            return _client.Groups.ListAsync(cancellationToken);
        }

        public Task<GroupDto> SubscribeAsync(string name, GroupSection section, CancellationToken cancellationToken) {
            return _client.Groups.SubscribeAsync(new SubscribeRequest(name, section), cancellationToken);
        }

        public Task UnsubscribeAsync(Guid groupId, CancellationToken cancellationToken) {
            return _client.Groups.UnsubscribeAsync(groupId, cancellationToken);
        }

        public Task<SyncResultDto> SyncAsync(Guid groupId, CancellationToken cancellationToken) {
            return _client.Groups.SyncAsync(groupId, cancellationToken);
        }

        public Task<IReadOnlyList<ThreadDto>> GetThreadsAsync(Guid groupId, CancellationToken cancellationToken) {
            return _client.Reader.GetThreadsAsync(groupId, ThreadLimit, cancellationToken);
        }

        public Task<ArticleContentDto> GetArticleAsync(Guid articleId, CancellationToken cancellationToken) {
            return _client.Reader.GetArticleAsync(articleId, cancellationToken);
        }

        public Task<AttachmentData> GetAttachmentAsync(Guid articleId, int index, CancellationToken cancellationToken) {
            return _client.Reader.GetAttachmentAsync(articleId, index, cancellationToken);
        }

        public Task MarkReadAsync(IReadOnlyList<Guid> articleIds, bool read, CancellationToken cancellationToken) {
            return _client.Reader.MarkReadAsync(articleIds, read, cancellationToken);
        }

        public Task<IReadOnlyList<ArticleSummary>> SearchAsync(string query, CancellationToken cancellationToken) {
            return _client.Reader.SearchAsync(query, SearchLimit, cancellationToken);
        }

        public Task<IReadOnlyList<IdentityDto>> ListIdentitiesAsync(CancellationToken cancellationToken) {
            return _client.Posting.ListIdentitiesAsync(cancellationToken);
        }

        public Task<IdentityDto> CreateIdentityAsync(IdentityInput input, CancellationToken cancellationToken) {
            return _client.Posting.CreateIdentityAsync(input, cancellationToken);
        }

        public Task<DraftDto> NewPostAsync(Guid groupId, CancellationToken cancellationToken) {
            return _client.Posting.NewPostAsync(groupId, cancellationToken);
        }

        public Task<DraftDto> ReplyAsync(Guid articleId, CancellationToken cancellationToken) {
            return _client.Posting.ReplyAsync(articleId, cancellationToken);
        }

        public Task<DraftDto> SaveDraftAsync(Guid draftId, DraftInput input, CancellationToken cancellationToken) {
            return _client.Posting.SaveDraftAsync(draftId, input, cancellationToken);
        }

        public Task DeleteDraftAsync(Guid draftId, CancellationToken cancellationToken) {
            return _client.Posting.DeleteDraftAsync(draftId, cancellationToken);
        }

        public Task<PostPreviewDto> PreviewAsync(Guid draftId, CancellationToken cancellationToken) {
            return _client.Posting.PreviewAsync(draftId, null, cancellationToken);
        }

        public Task<PostResultDto> SendAsync(Guid draftId, Guid? serverId, CancellationToken cancellationToken) {
            return _client.Posting.SendAsync(draftId, serverId, cancellationToken);
        }
    }
}
