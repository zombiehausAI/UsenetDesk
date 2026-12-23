using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Config;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Retention;
using UsenetDesk.Daemon.Servers;
using UsenetDesk.Data;
using UsenetDesk.Nntp.Errors;
using UsenetDesk.Nntp.Fetching;
using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Daemon.Groups {
    /// <summary>Fetches new headers for a group from every server, within the group's retention period.</summary>
    public sealed class SyncService {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly ServerPoolRegistry _registry;
        private readonly IHeaderIngest _ingest;
        private readonly BootstrapConfig _config;
        private readonly TimeProvider _time;

        public SyncService(IDbContextFactory<UsenetDeskDbContext> factory, ServerPoolRegistry registry, IHeaderIngest ingest, BootstrapConfig config, TimeProvider time) {
            _factory = factory;
            _registry = registry;
            _ingest = ingest;
            _config = config;
            _time = time;
        }

        public async Task<SyncResultDto> SyncGroupAsync(Guid groupId, CancellationToken cancellationToken) {
            Newsgroup group;
            await using (var db = await _factory.CreateDbContextAsync(cancellationToken)) {
                group = await db.Newsgroups.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == groupId, cancellationToken)
                    ?? throw new KeyNotFoundException("That group no longer exists.");
            }

            var cutoff = RetentionResolver.CutoffFor(group, _config.DefaultRetention, _time.GetUtcNow());
            var pools = (await _registry.GetPoolsAsync(cancellationToken)).Where(pool => !pool.FillOnly).ToList();
            if (pools.Count == 0) {
                throw new InvalidOperationException("No news server is set up. Add one in Settings, then try again.");
            }

            var added = 0;
            var skipped = 0;
            var problems = new List<string>();
            foreach (var pool in pools) {
                try {
                    var result = await SyncFromServerAsync(pool, group, cutoff, cancellationToken);
                    added += result.NewArticles;
                    skipped += result.SkippedOld;
                } catch (NntpException ex) {
                    problems.Add($"{pool.Name}: {ex.Message}");
                }
            }

            return new SyncResultDto(added, skipped, problems);
        }

        private async Task<IngestResult> SyncFromServerAsync(ServerPool pool, Newsgroup group, DateTimeOffset cutoff, CancellationToken cancellationToken) {
            await using var lease = await pool.Pool.LeaseAsync(ConnectionPurpose.Read, cancellationToken);
            var connection = lease.Connection;
            var info = await connection.SelectGroupAsync(group.Name, cancellationToken);
            var listed = await connection.ListActiveAsync(group.Name, cancellationToken);
            var active = listed.Count > 0 ? listed[0] : null;

            var serverGroup = await EnsureServerGroupAsync(pool.ServerId, group.Id, cancellationToken);
            var added = 0;
            var skipped = 0;
            var fetcher = new GroupHeaderFetcher(connection);
            await foreach (var batch in fetcher.FetchAsync(group.Name, serverGroup.LastFetched, cutoff, cancellationToken)) {
                var result = await _ingest.IngestAsync(serverGroup.Id, batch, cutoff, cancellationToken);
                added += result.NewArticles;
                skipped += result.SkippedOld;
            }

            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.ServerGroups.Where(candidate => candidate.Id == serverGroup.Id).ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.LowWatermark, info.Low)
                .SetProperty(candidate => candidate.HighWatermark, info.High)
                .SetProperty(candidate => candidate.LastFetched, info.High)
                .SetProperty(candidate => candidate.PostingStatus, active?.Status ?? PostingStatus.Unknown)
                .SetProperty(candidate => candidate.SyncedAt, _time.GetUtcNow()), cancellationToken);
            return new IngestResult(added, 0, skipped);
        }

        private async Task<ServerGroup> EnsureServerGroupAsync(Guid serverId, Guid groupId, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var serverGroup = await db.ServerGroups.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.ServerId == serverId && candidate.NewsgroupId == groupId, cancellationToken);
            if (serverGroup is not null) {
                return serverGroup;
            }

            serverGroup = new ServerGroup { ServerId = serverId, NewsgroupId = groupId };
            db.ServerGroups.Add(serverGroup);
            await db.SaveChangesAsync(cancellationToken);
            return serverGroup;
        }
    }
}
