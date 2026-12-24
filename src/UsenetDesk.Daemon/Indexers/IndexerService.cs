using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Indexers;
using UsenetDesk.Daemon.Secrets;
using UsenetDesk.Data;
using UsenetDesk.Newznab;

namespace UsenetDesk.Daemon.Indexers {
    public sealed class IndexerService {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly SecretVault _vault;
        private readonly IndexerClientFactory _clients;

        public IndexerService(IDbContextFactory<UsenetDeskDbContext> factory, SecretVault vault, IndexerClientFactory clients) {
            _factory = factory;
            _vault = vault;
            _clients = clients;
        }

        public async Task<IReadOnlyList<IndexerDto>> ListAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var indexers = await db.Indexers.AsNoTracking().OrderBy(i => i.Priority).ThenBy(i => i.Name).ToListAsync(cancellationToken);
            return indexers.Select(IndexerMapper.ToDto).ToList();
        }

        public async Task<IndexerDto> CreateAsync(IndexerInput input, CancellationToken cancellationToken) {
            var address = IndexerInputValidator.Validate(input);
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var indexer = new Indexer();
            IndexerMapper.Apply(input, address, indexer);
            if (!string.IsNullOrEmpty(input.ApiKey)) {
                indexer.ProtectedApiKey = _vault.Store.Protect(input.ApiKey.Trim(), IndexerClientFactory.KeyContext(indexer.Id));
            }

            db.Indexers.Add(indexer);
            await db.SaveChangesAsync(cancellationToken);
            return IndexerMapper.ToDto(indexer);
        }

        public async Task<IndexerDto> UpdateAsync(Guid id, IndexerInput input, CancellationToken cancellationToken) {
            var address = IndexerInputValidator.Validate(input);
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var indexer = await db.Indexers.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That indexer no longer exists.");
            IndexerMapper.Apply(input, address, indexer);
            if (input.ApiKey is not null) {
                indexer.ProtectedApiKey = input.ApiKey.Trim().Length == 0 ? string.Empty : _vault.Store.Protect(input.ApiKey.Trim(), IndexerClientFactory.KeyContext(id));
            }

            await db.SaveChangesAsync(cancellationToken);
            return IndexerMapper.ToDto(indexer);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Indexers.Where(i => i.Id == id).ExecuteDeleteAsync(cancellationToken);
        }

        /// <summary>Tries the address and key as entered, without saving.</summary>
        public Task<IndexerTestResult> TestAsync(IndexerInput input, CancellationToken cancellationToken) {
            var address = IndexerInputValidator.Validate(input);
            using var client = _clients.Create(Guid.NewGuid(), input.Name.Trim(), address, input.ApiKey?.Trim() ?? string.Empty, 0);
            return RunTestAsync(client, cancellationToken);
        }

        public async Task<IndexerTestResult> TestSavedAsync(Guid id, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var indexer = await db.Indexers.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That indexer no longer exists.");
            using var client = _clients.Create(indexer);
            return await RunTestAsync(client, cancellationToken);
        }

        private static async Task<IndexerTestResult> RunTestAsync(NewznabClient client, CancellationToken cancellationToken) {
            try {
                var caps = await client.GetCapabilitiesAsync(cancellationToken);
                return new IndexerTestResult(true, $"Connected to {(caps.Title.Length > 0 ? caps.Title : client.Name)}.", caps.SupportsTv, caps.SupportsMovie, caps.Categories.Count);
            } catch (IndexerException ex) {
                return new IndexerTestResult(false, ex.Message, false, false, 0);
            }
        }
    }
}
