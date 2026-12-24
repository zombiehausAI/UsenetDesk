using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Indexers;
using UsenetDesk.Data;
using UsenetDesk.Newznab;

namespace UsenetDesk.Daemon.Indexers {
    public sealed class ReleaseSearchService {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly IndexerClientFactory _clients;

        public ReleaseSearchService(IDbContextFactory<UsenetDeskDbContext> factory, IndexerClientFactory clients) {
            _factory = factory;
            _clients = clients;
        }

        public async Task<ReleaseSearchResponse> SearchAsync(SearchQuery query, CancellationToken cancellationToken) {
            if (string.IsNullOrWhiteSpace(query.Text) && string.IsNullOrWhiteSpace(query.ImdbId) && string.IsNullOrWhiteSpace(query.TvdbId)) {
                throw new ArgumentException("Type something to search for.");
            }

            var clients = await EnabledClientsAsync(cancellationToken);
            try {
                if (clients.Count == 0) {
                    throw new InvalidOperationException("No indexer is set up yet. Add one first, with its address and API key.");
                }

                var outcome = await SearchAggregator.SearchAsync(clients.Select(c => c.Client).ToList(), query, cancellationToken);
                return new ReleaseSearchResponse(outcome.Results, outcome.Failures);
            } finally {
                foreach (var (client, _) in clients) {
                    client.Dispose();
                }
            }
        }

        /// <summary>Fetches the NZB bytes for a result the user chose. Nothing is fetched before that.</summary>
        public async Task<byte[]> GetNzbAsync(Guid indexerId, string resultId, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var indexer = await db.Indexers.AsNoTracking().FirstOrDefaultAsync(i => i.Id == indexerId && i.Enabled, cancellationToken)
                ?? throw new KeyNotFoundException("That indexer is no longer set up, or is switched off.");
            using var client = _clients.Create(indexer);
            return await client.GetNzbAsync(resultId, cancellationToken);
        }

        private async Task<List<(NewznabClient Client, int Priority)>> EnabledClientsAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var indexers = await db.Indexers.AsNoTracking().Where(i => i.Enabled).OrderBy(i => i.Priority).ThenBy(i => i.Name).ToListAsync(cancellationToken);
            return indexers.Select(i => (_clients.Create(i), i.Priority)).ToList();
        }
    }
}
