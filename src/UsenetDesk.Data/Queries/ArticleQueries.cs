using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Articles;

namespace UsenetDesk.Data.Queries {
    /// <summary>Reader queries: what to list for a group, unread counts, and read marks.</summary>
    public sealed class ArticleQueries {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;

        public ArticleQueries(IDbContextFactory<UsenetDeskDbContext> factory) {
            _factory = factory;
        }

        /// <summary>The newest articles of a group across all servers, each once.</summary>
        public async Task<IReadOnlyList<ArticleSummary>> GetGroupArticlesAsync(Guid newsgroupId, int limit, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            return await db.Articles.AsNoTracking()
                .Where(article => article.Locations.Any(location => location.ServerGroup!.NewsgroupId == newsgroupId))
                .OrderByDescending(article => article.Date)
                .Take(Math.Clamp(limit, 1, 100000))
                .Select(article => new ArticleSummary(article.Id, article.MessageId, article.Subject, article.From, article.Date, article.References, article.Bytes, article.IsRead))
                .ToListAsync(cancellationToken);
        }

        public async Task<ArticleSummary?> FindAsync(Guid articleId, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            return await db.Articles.AsNoTracking()
                .Where(article => article.Id == articleId)
                .Select(article => new ArticleSummary(article.Id, article.MessageId, article.Subject, article.From, article.Date, article.References, article.Bytes, article.IsRead))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<IReadOnlyDictionary<Guid, int>> GetUnreadCountsAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var counts = await db.ArticleLocations.AsNoTracking()
                .Where(location => !location.Article!.IsRead)
                .GroupBy(location => location.ServerGroup!.NewsgroupId)
                .Select(group => new { GroupId = group.Key, Count = group.Select(location => location.ArticleId).Distinct().Count() })
                .ToListAsync(cancellationToken);
            return counts.ToDictionary(entry => entry.GroupId, entry => entry.Count);
        }

        public async Task SetReadAsync(IReadOnlyCollection<Guid> articleIds, bool read, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Articles.Where(article => articleIds.Contains(article.Id)).ExecuteUpdateAsync(setters => setters.SetProperty(article => article.IsRead, read), cancellationToken);
        }
    }
}
