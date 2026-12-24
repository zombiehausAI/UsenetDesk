using UsenetDesk.Core.Api;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Client {
    /// <summary>What the front ends (window and terminal) ask of the daemon, in one place. Tests use an in-memory one, so views never need a running daemon.</summary>
    public interface IDeskBackend {
        Task<IReadOnlyList<ServerDto>> ListServersAsync(CancellationToken cancellationToken);

        Task<ServerDto> CreateServerAsync(ServerInput input, CancellationToken cancellationToken);

        Task<ConnectionTestResult> TestServerAsync(ServerInput input, CancellationToken cancellationToken);

        Task<IReadOnlyList<BrowseGroupDto>> BrowseGroupsAsync(Guid serverId, string filter, CancellationToken cancellationToken);

        Task<IReadOnlyList<GroupDto>> ListGroupsAsync(CancellationToken cancellationToken);

        Task<GroupDto> SubscribeAsync(string name, GroupSection section, CancellationToken cancellationToken);

        Task UnsubscribeAsync(Guid groupId, CancellationToken cancellationToken);

        Task<SyncResultDto> SyncAsync(Guid groupId, CancellationToken cancellationToken);

        Task<IReadOnlyList<ThreadDto>> GetThreadsAsync(Guid groupId, CancellationToken cancellationToken);

        Task<ArticleContentDto> GetArticleAsync(Guid articleId, CancellationToken cancellationToken);

        Task<AttachmentData> GetAttachmentAsync(Guid articleId, int index, CancellationToken cancellationToken);

        Task MarkReadAsync(IReadOnlyList<Guid> articleIds, bool read, CancellationToken cancellationToken);

        Task<IReadOnlyList<ArticleSummary>> SearchAsync(string query, CancellationToken cancellationToken);

        Task<IReadOnlyList<IdentityDto>> ListIdentitiesAsync(CancellationToken cancellationToken);

        Task<IdentityDto> CreateIdentityAsync(IdentityInput input, CancellationToken cancellationToken);

        Task<DraftDto> NewPostAsync(Guid groupId, CancellationToken cancellationToken);

        Task<DraftDto> ReplyAsync(Guid articleId, CancellationToken cancellationToken);

        Task<DraftDto> SaveDraftAsync(Guid draftId, DraftInput input, CancellationToken cancellationToken);

        Task DeleteDraftAsync(Guid draftId, CancellationToken cancellationToken);

        Task<PostPreviewDto> PreviewAsync(Guid draftId, CancellationToken cancellationToken);

        Task<PostResultDto> SendAsync(Guid draftId, Guid? serverId, CancellationToken cancellationToken);

        Task<IReadOnlyList<IndexerDto>> ListIndexersAsync(CancellationToken cancellationToken);

        Task<IndexerTestResult> TestIndexerAsync(IndexerInput input, CancellationToken cancellationToken);

        Task<IndexerDto> CreateIndexerAsync(IndexerInput input, CancellationToken cancellationToken);

        Task<ReleaseSearchResponse> SearchReleasesAsync(SearchQuery query, CancellationToken cancellationToken);

        Task<IReadOnlyList<DownloadDto>> ListDownloadsAsync(CancellationToken cancellationToken);

        Task<DownloadDto> AddNzbAsync(AddDownloadRequest request, CancellationToken cancellationToken);

        Task<DownloadDto> AddReleaseAsync(AddIndexerDownloadRequest request, CancellationToken cancellationToken);

        Task PauseDownloadAsync(Guid id, CancellationToken cancellationToken);

        Task ResumeDownloadAsync(Guid id, CancellationToken cancellationToken);

        Task RemoveDownloadAsync(Guid id, bool deleteFiles, CancellationToken cancellationToken);
    }
}
