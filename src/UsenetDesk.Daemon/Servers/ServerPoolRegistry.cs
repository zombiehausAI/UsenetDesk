using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Servers;
using UsenetDesk.Data;
using UsenetDesk.Daemon.Secrets;
using UsenetDesk.Nntp.Connections;
using UsenetDesk.Nntp.Fetching;
using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Daemon.Servers {
    /// <summary>Owns one connection pool per enabled server and rebuilds a pool when its server's settings change.</summary>
    public sealed class ServerPoolRegistry : IAsyncDisposable {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly SecretVault _vault;
        private readonly ConcurrentDictionary<Guid, ServerPool> _pools = new();

        public ServerPoolRegistry(IDbContextFactory<UsenetDeskDbContext> factory, SecretVault vault) {
            _factory = factory;
            _vault = vault;
        }

        public static string PasswordContext(Guid serverId) {
            return $"server:{serverId}:password";
        }

        public NntpEndpoint EndpointFor(Server server) {
            var password = string.IsNullOrEmpty(server.ProtectedPassword) ? string.Empty : _vault.Store.Unprotect(server.ProtectedPassword, PasswordContext(server.Id));
            return new NntpEndpoint(server.Host, server.Port, server.UseTls, server.Username, password);
        }

        /// <summary>Pools for every enabled server, creating any that are missing.</summary>
        public async Task<IReadOnlyList<ServerPool>> GetPoolsAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var servers = await db.Servers.AsNoTracking().Where(server => server.Enabled).OrderBy(server => server.Priority).ToListAsync(cancellationToken);
            var pools = new List<ServerPool>();
            foreach (var server in servers) {
                pools.Add(_pools.GetOrAdd(server.Id, _ => new ServerPool(
                    server.Id, server.Name, server.Priority, server.FillOnly,
                    new NntpConnectionPool(EndpointFor(server), server.MaxConnections, server.ReservedReadConnections))));
            }

            foreach (var staleId in _pools.Keys.Except(servers.Select(server => server.Id)).ToList()) {
                await InvalidateAsync(staleId);
            }

            return pools;
        }

        public async Task<ArticleFetcher> GetFetcherAsync(CancellationToken cancellationToken) {
            return new ArticleFetcher(await GetPoolsAsync(cancellationToken));
        }

        /// <summary>Closes and forgets a server's pool so the next use picks up changed settings.</summary>
        public async Task InvalidateAsync(Guid serverId) {
            if (_pools.TryRemove(serverId, out var pool)) {
                await pool.Pool.DisposeAsync();
            }
        }

        public async ValueTask DisposeAsync() {
            foreach (var id in _pools.Keys.ToList()) {
                await InvalidateAsync(id);
            }
        }
    }
}
