using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Retention;
using UsenetDesk.Daemon.Servers;
using UsenetDesk.Data;
using UsenetDesk.Data.Queries;
using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Daemon.Groups {
    public sealed class GroupService {
        private const int MaxBrowseResults = 1000;

        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly ArticleQueries _queries;
        private readonly ServerPoolRegistry _registry;

        public GroupService(IDbContextFactory<UsenetDeskDbContext> factory, ArticleQueries queries, ServerPoolRegistry registry) {
            _factory = factory;
            _queries = queries;
            _registry = registry;
        }

        public async Task<IReadOnlyList<GroupDto>> ListSubscribedAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var groups = await db.Newsgroups.AsNoTracking().Where(group => group.Subscribed).OrderBy(group => group.Section).ThenBy(group => group.Name).ToListAsync(cancellationToken);
            var unread = await _queries.GetUnreadCountsAsync(cancellationToken);
            var statuses = await db.ServerGroups.AsNoTracking().GroupBy(serverGroup => serverGroup.NewsgroupId).Select(group => new { group.Key, Status = group.Max(serverGroup => serverGroup.PostingStatus) }).ToDictionaryAsync(entry => entry.Key, entry => entry.Status, cancellationToken);
            return groups.Select(group => new GroupDto(group.Id, group.Name, group.Description, group.Subscribed, group.Section, unread.GetValueOrDefault(group.Id), group.Retention, statuses.GetValueOrDefault(group.Id))).ToList();
        }

        public async Task<GroupDto> SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken) {
            var name = request.Name.Trim();
            GroupNameRules.RequireName(name);
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var group = await db.Newsgroups.FirstOrDefaultAsync(candidate => candidate.Name == name, cancellationToken);
            if (group is null) {
                group = new Newsgroup { Name = name };
                db.Newsgroups.Add(group);
            }

            group.Subscribed = true;
            group.Section = request.Section;
            await db.SaveChangesAsync(cancellationToken);
            return new GroupDto(group.Id, group.Name, group.Description, true, group.Section, 0, group.Retention, PostingStatus.Unknown);
        }

        /// <summary>Unsubscribes. Stored headers stay until retention removes them, so resubscribing is instant.</summary>
        public async Task UnsubscribeAsync(Guid id, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Newsgroups.Where(group => group.Id == id).ExecuteUpdateAsync(setters => setters.SetProperty(group => group.Subscribed, false), cancellationToken);
        }

        public async Task SetRetentionAsync(Guid id, RetentionPeriod? period, CancellationToken cancellationToken) {
            period?.Validate();
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var group = await db.Newsgroups.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That group no longer exists.");
            group.Retention = period;
            await db.SaveChangesAsync(cancellationToken);
        }

        /// <summary>Lists groups a server carries that match the pattern, up to a sensible limit.</summary>
        public async Task<IReadOnlyList<BrowseGroupDto>> BrowseAsync(Guid serverId, string pattern, CancellationToken cancellationToken) {
            GroupNameRules.RequirePattern(pattern);
            var pool = (await _registry.GetPoolsAsync(cancellationToken)).FirstOrDefault(candidate => candidate.ServerId == serverId)
                ?? throw new KeyNotFoundException("That server is not available. Check that it is enabled.");
            await using var lease = await pool.Pool.LeaseAsync(ConnectionPurpose.Read, cancellationToken);
            var found = await lease.Connection.ListActiveAsync(pattern, cancellationToken);

            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var subscribed = (await db.Newsgroups.AsNoTracking().Where(group => group.Subscribed).Select(group => group.Name).ToListAsync(cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return found.Take(MaxBrowseResults)
                .Select(group => new BrowseGroupDto(group.Name, Math.Max(0, group.High - group.Low + 1), group.Status, subscribed.Contains(group.Name)))
                .ToList();
        }
    }
}
