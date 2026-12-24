using System.Collections.Concurrent;
using UsenetDesk.Core.Indexers;
using UsenetDesk.Daemon.Secrets;
using UsenetDesk.Newznab;

namespace UsenetDesk.Daemon.Indexers {
    /// <summary>Creates clients with the decrypted key, and keeps one request spacer per indexer so searches from different places share the rate limit.</summary>
    public sealed class IndexerClientFactory : IDisposable {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
        private readonly SecretVault _vault;
        private readonly TimeProvider _time;
        private readonly ConcurrentDictionary<(Guid Id, int Seconds), RequestSpacer> _spacers = new();
        // Redirects are off on purpose: the key is in the address, and a redirect could carry it to another site.
        private readonly SocketsHttpHandler _handler = new() { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(15) };

        public IndexerClientFactory(SecretVault vault, TimeProvider time) {
            _vault = vault;
            _time = time;
        }

        public static string KeyContext(Guid id) {
            return $"indexer:{id}:apikey";
        }

        public NewznabClient Create(Indexer indexer) {
            var key = string.IsNullOrEmpty(indexer.ProtectedApiKey) ? string.Empty : _vault.Store.Unprotect(indexer.ProtectedApiKey, KeyContext(indexer.Id));
            return Create(indexer.Id, indexer.Name, indexer.BaseUrl, key, indexer.MinSecondsBetweenRequests);
        }

        public NewznabClient Create(Guid id, string name, string baseUrl, string apiKey, int minSeconds) {
            var http = new HttpClient(_handler, disposeHandler: false) { BaseAddress = new Uri(baseUrl), Timeout = Timeout };
            var spacer = _spacers.GetOrAdd((id, minSeconds), _ => new RequestSpacer(TimeSpan.FromSeconds(minSeconds), _time));
            return new NewznabClient(id, name, http, apiKey, spacer);
        }

        public void Dispose() {
            foreach (var spacer in _spacers.Values) {
                spacer.Dispose();
            }

            _handler.Dispose();
        }
    }
}
