using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Servers;
using UsenetDesk.Daemon.Secrets;
using UsenetDesk.Data;
using UsenetDesk.Nntp.Connections;
using UsenetDesk.Nntp.Errors;

namespace UsenetDesk.Daemon.Servers {
    public sealed class ServerService {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly SecretVault _vault;
        private readonly ServerPoolRegistry _registry;

        public ServerService(IDbContextFactory<UsenetDeskDbContext> factory, SecretVault vault, ServerPoolRegistry registry) {
            _factory = factory;
            _vault = vault;
            _registry = registry;
        }

        public async Task<IReadOnlyList<ServerDto>> ListAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var servers = await db.Servers.AsNoTracking().OrderBy(server => server.Priority).ThenBy(server => server.Name).ToListAsync(cancellationToken);
            return servers.Select(ServerMapper.ToDto).ToList();
        }

        public async Task<ServerDto> CreateAsync(ServerInput input, CancellationToken cancellationToken) {
            ServerInputValidator.Validate(input);
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var server = new Server();
            ServerMapper.Apply(input, server);
            if (!string.IsNullOrEmpty(input.Password)) {
                server.ProtectedPassword = _vault.Store.Protect(input.Password, ServerPoolRegistry.PasswordContext(server.Id));
            }

            db.Servers.Add(server);
            await db.SaveChangesAsync(cancellationToken);
            return ServerMapper.ToDto(server);
        }

        public async Task<ServerDto> UpdateAsync(Guid id, ServerInput input, CancellationToken cancellationToken) {
            ServerInputValidator.Validate(input);
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var server = await db.Servers.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That server no longer exists.");
            ServerMapper.Apply(input, server);
            if (input.Password is not null) {
                server.ProtectedPassword = input.Password.Length == 0 ? string.Empty : _vault.Store.Protect(input.Password, ServerPoolRegistry.PasswordContext(server.Id));
            }

            await db.SaveChangesAsync(cancellationToken);
            await _registry.InvalidateAsync(id);
            return ServerMapper.ToDto(server);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Servers.Where(server => server.Id == id).ExecuteDeleteAsync(cancellationToken);
            await db.Articles.Where(article => !article.Locations.Any()).ExecuteDeleteAsync(cancellationToken);
            await _registry.InvalidateAsync(id);
        }

        /// <summary>Tries the settings as entered, without saving. A null password in the input is not filled in; use TestSavedAsync for that.</summary>
        public Task<ConnectionTestResult> TestAsync(ServerInput input, CancellationToken cancellationToken) {
            ServerInputValidator.Validate(input);
            return RunTestAsync(new NntpEndpoint(input.Host.Trim(), input.Port, input.UseTls, input.Username.Trim(), input.Password ?? string.Empty), cancellationToken);
        }

        /// <summary>Tests a saved server and records what it reported about posting.</summary>
        public async Task<ConnectionTestResult> TestSavedAsync(Guid id, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var server = await db.Servers.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That server no longer exists.");
            var result = await RunTestAsync(_registry.EndpointFor(server), cancellationToken);
            if (result.Ok) {
                server.PostingCapability = result.PostingCapability;
                server.PostingReport = result.PostingReport;
                server.PostingCheckedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(cancellationToken);
            }

            return result;
        }

        private static async Task<ConnectionTestResult> RunTestAsync(NntpEndpoint endpoint, CancellationToken cancellationToken) {
            try {
                await using var connection = await NntpConnection.ConnectAsync(endpoint, cancellationToken);
                var capabilities = await connection.SignInAsync(endpoint, cancellationToken);
                await connection.QuitAsync();
                var posting = capabilities.Posting == PostingCapability.Allowed ? "Posting is allowed." : "Posting is not available on this account.";
                return new ConnectionTestResult(true, "Connected. " + posting, capabilities.Posting, capabilities.PostingReport);
            } catch (NntpException ex) {
                return new ConnectionTestResult(false, ex.Message, PostingCapability.Unknown, string.Empty);
            }
        }
    }
}
