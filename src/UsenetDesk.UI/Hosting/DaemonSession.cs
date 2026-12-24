using UsenetDesk.Client;
using UsenetDesk.Core.Paths;

namespace UsenetDesk.UI.Hosting {
    /// <summary>The window's one connection to the background service. The webview never touches the daemon directly.</summary>
    public sealed class DaemonSession : IDisposable {
        private readonly DaemonClient _client;

        public DaemonSession(UserFolder folder) {
            Folder = folder;
            _client = new DaemonClient(folder);
            Backend = new DaemonDeskBackend(_client);
        }

        public UserFolder Folder { get; }

        public IDeskBackend Backend { get; }

        /// <summary>Starts the daemon if it is not running. Safe to call repeatedly.</summary>
        public Task EnsureRunningAsync(CancellationToken cancellationToken) {
            return new DaemonLauncher(_client).EnsureRunningAsync(TimeSpan.FromSeconds(15), cancellationToken);
        }

        public void Dispose() {
            _client.Dispose();
        }
    }
}
