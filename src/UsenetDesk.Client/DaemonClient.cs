using UsenetDesk.Core.Api;
using UsenetDesk.Core.Paths;

namespace UsenetDesk.Client {
    /// <summary>The one way every front end talks to the daemon.</summary>
    public sealed class DaemonClient : IDisposable {
        private static readonly Uri BaseAddress = new("http://usenetdesk.local");

        private readonly HttpClient _client;
        private readonly ApiHttp _http;

        public DaemonClient(UserFolder folder) {
            SocketPath = folder.SocketFile;
            _client = new HttpClient(UnixSocketHandler.Create(SocketPath)) {
                BaseAddress = BaseAddress,
                Timeout = TimeSpan.FromMinutes(5),
            };
            _http = new ApiHttp(_client);
            Servers = new ServersApi(_http);
            Groups = new GroupsApi(_http);
            Reader = new ReaderApi(_http);
            Posting = new PostingApi(_http);
            Indexers = new IndexersApi(_http);
            Downloads = new DownloadsApi(_http);
        }

        public string SocketPath { get; }

        public ServersApi Servers { get; }

        public GroupsApi Groups { get; }

        public ReaderApi Reader { get; }

        public PostingApi Posting { get; }

        public IndexersApi Indexers { get; }

        public DownloadsApi Downloads { get; }

        public Task<DaemonStatus> GetStatusAsync(CancellationToken cancellationToken) {
            return _http.GetAsync<DaemonStatus>(ApiRoutes.Status, cancellationToken);
        }

        /// <summary>Returns the new status, or null when the passphrase was wrong.</summary>
        public async Task<DaemonStatus?> UnlockSecretsAsync(string passphrase, CancellationToken cancellationToken) {
            try {
                return await _http.PostAsync<UnlockRequest, DaemonStatus>(ApiRoutes.UnlockSecrets, new UnlockRequest(passphrase), cancellationToken);
            } catch (DaemonApiException ex) when (ex.Status == System.Net.HttpStatusCode.Forbidden) {
                return null;
            }
        }

        /// <summary>True if the daemon answers.</summary>
        public async Task<bool> IsRunningAsync(CancellationToken cancellationToken) {
            try {
                await GetStatusAsync(cancellationToken);
                return true;
            } catch (DaemonUnavailableException) {
                return false;
            }
        }

        public HttpMessageHandler CreateHandler() {
            return UnixSocketHandler.Create(SocketPath);
        }

        public void Dispose() {
            _client.Dispose();
        }
    }
}
