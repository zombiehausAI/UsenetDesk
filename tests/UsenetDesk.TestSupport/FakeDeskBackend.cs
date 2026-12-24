using UsenetDesk.Core.Api;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Indexers;
using UsenetDesk.Core.Posting;
using UsenetDesk.Client;

namespace UsenetDesk.TestSupport {
    public sealed class FakeDeskBackend : IDeskBackend {
        public List<ServerDto> Servers { get; } = [];

        public List<GroupDto> Groups { get; } = [];

        public List<IdentityDto> Identities { get; } = [];

        public List<ThreadDto> Threads { get; } = [];

        public ArticleContentDto? Article { get; set; }

        public AttachmentData? Attachment { get; set; }

        public List<(Guid Id, bool Read)> MarkedRead { get; } = [];

        public List<(string Newsgroups, string Subject, string Body)> SavedDrafts { get; } = [];

        public List<Guid> DeletedDrafts { get; } = [];

        public List<Guid> Sent { get; } = [];

        public bool CanSend { get; set; } = true;

        public ServerInput? CreatedServer { get; private set; }

        public bool TestOk { get; set; } = true;

        public List<IndexerDto> Indexers { get; } = [];

        public List<SearchResult> Releases { get; } = [];

        public Dictionary<string, string> IndexerFailures { get; } = [];

        public SearchQuery? LastReleaseQuery { get; private set; }

        public List<DownloadDto> Downloads { get; } = [];

        public List<AddIndexerDownloadRequest> AddedReleases { get; } = [];

        public List<AddDownloadRequest> AddedNzbs { get; } = [];

        public List<(string Action, Guid Id)> DownloadActions { get; } = [];

        public IndexerInput? CreatedIndexer { get; private set; }

        public Task<IReadOnlyList<ServerDto>> ListServersAsync(CancellationToken cancellationToken) {
            return Task.FromResult<IReadOnlyList<ServerDto>>(Servers);
        }

        public Task<ServerDto> CreateServerAsync(ServerInput input, CancellationToken cancellationToken) {
            CreatedServer = input;
            return Task.FromResult(new ServerDto(Guid.NewGuid(), input.Name, input.Host, input.Port, input.UseTls, input.Username, true, 0, input.MaxConnections, 0, false, true, input.PostingMode, default, string.Empty, true));
        }

        public Task<ConnectionTestResult> TestServerAsync(ServerInput input, CancellationToken cancellationToken) {
            return Task.FromResult(new ConnectionTestResult(TestOk, TestOk ? "Connected." : "The password was refused.", default, string.Empty));
        }

        public Task<IReadOnlyList<BrowseGroupDto>> BrowseGroupsAsync(Guid serverId, string filter, CancellationToken cancellationToken) {
            return Task.FromResult<IReadOnlyList<BrowseGroupDto>>([]);
        }

        public Task<IReadOnlyList<GroupDto>> ListGroupsAsync(CancellationToken cancellationToken) {
            return Task.FromResult<IReadOnlyList<GroupDto>>(Groups.ToList());
        }

        public Task<GroupDto> SubscribeAsync(string name, GroupSection section, CancellationToken cancellationToken) {
            var group = new GroupDto(Guid.NewGuid(), name, string.Empty, true, section, 0, null, PostingStatus.Unknown);
            Groups.Add(group);
            return Task.FromResult(group);
        }

        public Task UnsubscribeAsync(Guid groupId, CancellationToken cancellationToken) {
            Groups.RemoveAll(g => g.Id == groupId);
            return Task.CompletedTask;
        }

        public Task<SyncResultDto> SyncAsync(Guid groupId, CancellationToken cancellationToken) {
            return Task.FromResult(new SyncResultDto(3, 0, []));
        }

        public Task<IReadOnlyList<ThreadDto>> GetThreadsAsync(Guid groupId, CancellationToken cancellationToken) {
            return Task.FromResult<IReadOnlyList<ThreadDto>>(Threads.ToList());
        }

        public Task<ArticleContentDto> GetArticleAsync(Guid articleId, CancellationToken cancellationToken) {
            return Task.FromResult(Article!);
        }

        public Task<AttachmentData> GetAttachmentAsync(Guid articleId, int index, CancellationToken cancellationToken) {
            return Task.FromResult(Attachment!);
        }

        public Task MarkReadAsync(IReadOnlyList<Guid> articleIds, bool read, CancellationToken cancellationToken) {
            MarkedRead.AddRange(articleIds.Select(id => (id, read)));
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ArticleSummary>> SearchAsync(string query, CancellationToken cancellationToken) {
            return Task.FromResult<IReadOnlyList<ArticleSummary>>([]);
        }

        public Task<IReadOnlyList<IdentityDto>> ListIdentitiesAsync(CancellationToken cancellationToken) {
            return Task.FromResult<IReadOnlyList<IdentityDto>>(Identities);
        }

        public Task<IdentityDto> CreateIdentityAsync(IdentityInput input, CancellationToken cancellationToken) {
            var identity = new IdentityDto(Guid.NewGuid(), input.Label, input.DisplayName, input.Email, input.Signature, input.IsDefault);
            Identities.Add(identity);
            return Task.FromResult(identity);
        }

        public Task<DraftDto> NewPostAsync(Guid groupId, CancellationToken cancellationToken) {
            return Task.FromResult(Draft("comp.test", string.Empty, string.Empty));
        }

        public Task<DraftDto> ReplyAsync(Guid articleId, CancellationToken cancellationToken) {
            return Task.FromResult(Draft("comp.test", "Re: Hello", "someone wrote:\n> hi\n\n"));
        }

        public Task<DraftDto> SaveDraftAsync(Guid draftId, DraftInput input, CancellationToken cancellationToken) {
            SavedDrafts.Add((input.Newsgroups, input.Subject, input.Body));
            return Task.FromResult(Draft(input.Newsgroups, input.Subject, input.Body) with { Id = draftId });
        }

        public Task DeleteDraftAsync(Guid draftId, CancellationToken cancellationToken) {
            DeletedDrafts.Add(draftId);
            return Task.CompletedTask;
        }

        public Task<PostPreviewDto> PreviewAsync(Guid draftId, CancellationToken cancellationToken) {
            var checks = CanSend ? [] : new List<PostCheckDto> { new(PostSeverity.Error, "The subject is empty.") };
            return Task.FromResult(new PostPreviewDto("Subject: Hello\n\nbody text", Guid.NewGuid(), "Test server", checks, CanSend));
        }

        public Task<PostResultDto> SendAsync(Guid draftId, Guid? serverId, CancellationToken cancellationToken) {
            Sent.Add(draftId);
            return Task.FromResult(new PostResultDto("<id@x>", serverId ?? Guid.Empty, "Test server", false));
        }

        public Task<IReadOnlyList<IndexerDto>> ListIndexersAsync(CancellationToken cancellationToken) {
            return Task.FromResult<IReadOnlyList<IndexerDto>>(Indexers.ToList());
        }

        public Task<IndexerTestResult> TestIndexerAsync(IndexerInput input, CancellationToken cancellationToken) {
            return Task.FromResult(new IndexerTestResult(TestOk, TestOk ? "Connected." : "The API key was refused.", true, true, 12));
        }

        public Task<IndexerDto> CreateIndexerAsync(IndexerInput input, CancellationToken cancellationToken) {
            CreatedIndexer = input;
            var indexer = new IndexerDto(Guid.NewGuid(), input.Name, input.BaseUrl, true, input.Enabled, input.Priority, input.MinSecondsBetweenRequests);
            Indexers.Add(indexer);
            return Task.FromResult(indexer);
        }

        public Task<ReleaseSearchResponse> SearchReleasesAsync(SearchQuery query, CancellationToken cancellationToken) {
            LastReleaseQuery = query;
            return Task.FromResult(new ReleaseSearchResponse(Releases.ToList(), new Dictionary<string, string>(IndexerFailures)));
        }

        public Task<IReadOnlyList<DownloadDto>> ListDownloadsAsync(CancellationToken cancellationToken) {
            return Task.FromResult<IReadOnlyList<DownloadDto>>(Downloads.ToList());
        }

        public Task<DownloadDto> AddNzbAsync(AddDownloadRequest request, CancellationToken cancellationToken) {
            AddedNzbs.Add(request);
            return Task.FromResult(Job(request.Name ?? "nzb"));
        }

        public Task<DownloadDto> AddReleaseAsync(AddIndexerDownloadRequest request, CancellationToken cancellationToken) {
            AddedReleases.Add(request);
            return Task.FromResult(Job(request.Name));
        }

        public Task PauseDownloadAsync(Guid id, CancellationToken cancellationToken) {
            DownloadActions.Add(("pause", id));
            return Task.CompletedTask;
        }

        public Task ResumeDownloadAsync(Guid id, CancellationToken cancellationToken) {
            DownloadActions.Add(("resume", id));
            return Task.CompletedTask;
        }

        public Task RemoveDownloadAsync(Guid id, bool deleteFiles, CancellationToken cancellationToken) {
            DownloadActions.Add((deleteFiles ? "remove-files" : "remove", id));
            Downloads.RemoveAll(d => d.Id == id);
            return Task.CompletedTask;
        }

        private static DownloadDto Job(string name) {
            return new DownloadDto(Guid.NewGuid(), name, Core.Downloads.DownloadState.Queued, 0, 0, 0, string.Empty, true, DateTimeOffset.UtcNow, null, string.Empty);
        }

        private static DraftDto Draft(string groups, string subject, string body) {
            return new DraftDto(Guid.NewGuid(), DraftKind.NewPost, groups, subject, string.Empty, body, null, null, "<id@x>", string.Empty, DateTimeOffset.UtcNow);
        }
    }
}
