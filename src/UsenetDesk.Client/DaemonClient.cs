using System.Net.Http.Json;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Paths;

namespace UsenetDesk.Client {
    /// <summary>The one way every front end talks to the daemon.</summary>
    public sealed class DaemonClient : IDisposable {
        private static readonly Uri BaseAddress = new("http://usenetdesk.local");

        private readonly HttpClient _http;

        public DaemonClient(UserFolder folder) {
            SocketPath = folder.SocketFile;
            _http = new HttpClient(UnixSocketHandler.Create(SocketPath)) {
                BaseAddress = BaseAddress,
                Timeout = TimeSpan.FromSeconds(30),
            };
        }

        public string SocketPath { get; }

        public async Task<DaemonStatus> GetStatusAsync(CancellationToken cancellationToken) {
            var status = await SendAsync(() => _http.GetFromJsonAsync<DaemonStatus>(ApiRoutes.Status, cancellationToken), cancellationToken);
            return status ?? throw EmptyAnswer();
        }

        /// <summary>Returns the new status, or null when the passphrase was wrong.</summary>
        public async Task<DaemonStatus?> UnlockSecretsAsync(string passphrase, CancellationToken cancellationToken) {
            var response = await SendAsync(() => _http.PostAsJsonAsync(ApiRoutes.UnlockSecrets, new UnlockRequest(passphrase), cancellationToken), cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden) {
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<DaemonStatus>(cancellationToken);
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
            _http.Dispose();
        }

        private static async Task<T> SendAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken) {
            try {
                return await call();
            } catch (HttpRequestException ex) {
                throw Unavailable(ex);
            } catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested) {
                throw new DaemonUnavailableException("The background service did not answer in time. Restart UsenetDesk.", ex);
            }
        }

        private static DaemonUnavailableException EmptyAnswer() {
            return new DaemonUnavailableException("The background service sent an empty answer. Restart UsenetDesk.");
        }

        private static DaemonUnavailableException Unavailable(Exception inner) {
            return new DaemonUnavailableException("UsenetDesk's background service is not running. Start it with 'usenetdeskd', or reopen the app.", inner);
        }
    }
}
