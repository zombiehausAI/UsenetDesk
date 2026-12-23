using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Retention;

namespace UsenetDesk.Data.Retention {
    /// <summary>Removes headers older than each group's retention period, then articles nobody carries any more.</summary>
    public sealed class RetentionPurger {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;

        public RetentionPurger(IDbContextFactory<UsenetDeskDbContext> factory) {
            _factory = factory;
        }

        public async Task<PurgeResult> PurgeAsync(RetentionPeriod globalDefault, DateTimeOffset now, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var groups = await db.Newsgroups.AsNoTracking().ToListAsync(cancellationToken);

            var locationsRemoved = 0;
            foreach (var group in groups) {
                var cutoff = RetentionResolver.CutoffFor(group, globalDefault, now);
                var groupId = group.Id;
                locationsRemoved += await db.ArticleLocations
                    .Where(location => location.ServerGroup!.NewsgroupId == groupId && location.Article!.Date < cutoff)
                    .ExecuteDeleteAsync(cancellationToken);
            }

            var articlesRemoved = await db.Articles
                .Where(article => !article.Locations.Any())
                .ExecuteDeleteAsync(cancellationToken);

            return new PurgeResult(articlesRemoved, locationsRemoved);
        }
    }
}
