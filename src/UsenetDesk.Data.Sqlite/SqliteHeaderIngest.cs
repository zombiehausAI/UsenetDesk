using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Articles;

namespace UsenetDesk.Data.Sqlite {
    /// <summary>
    /// Bulk header insert with prepared statements in one transaction. EF change tracking is far too slow for
    /// hundreds of thousands of headers. Articles are unique by Message-ID, so a header seen on a second server
    /// only adds a location.
    /// </summary>
    public sealed class SqliteHeaderIngest : IHeaderIngest {
        private const string InsertArticle =
            "INSERT OR IGNORE INTO Article (Id, MessageId, Subject, \"From\", Date, \"References\", Bytes, Lines, IsRead) VALUES ($id, $messageId, $subject, $from, $date, $references, $bytes, $lines, 0)";

        private const string InsertLocation =
            "INSERT OR IGNORE INTO ArticleLocation (Id, ArticleId, ServerGroupId, ArticleNumber) SELECT $id, Id, $serverGroupId, $number FROM Article WHERE MessageId = $messageId";

        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;

        public SqliteHeaderIngest(IDbContextFactory<UsenetDeskDbContext> factory) {
            _factory = factory;
        }

        public async Task<IngestResult> IngestAsync(Guid serverGroupId, IReadOnlyList<ArticleHeader> headers, DateTimeOffset cutoff, CancellationToken cancellationToken) {
            var fresh = headers.Where(header => header.Date >= cutoff).ToList();
            var skipped = headers.Count - fresh.Count;
            if (fresh.Count == 0) {
                return new IngestResult(0, 0, skipped);
            }

            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            await connection.OpenAsync(cancellationToken);
            await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

            await using var article = connection.CreateCommand();
            article.Transaction = transaction;
            article.CommandText = InsertArticle;
            var articleParameters = new[] {
                article.Parameters.Add("$id", SqliteType.Text),
                article.Parameters.Add("$messageId", SqliteType.Text),
                article.Parameters.Add("$subject", SqliteType.Text),
                article.Parameters.Add("$from", SqliteType.Text),
                article.Parameters.Add("$date", SqliteType.Integer),
                article.Parameters.Add("$references", SqliteType.Text),
                article.Parameters.Add("$bytes", SqliteType.Integer),
                article.Parameters.Add("$lines", SqliteType.Integer),
            };
            await article.PrepareAsync(cancellationToken);

            await using var location = connection.CreateCommand();
            location.Transaction = transaction;
            location.CommandText = InsertLocation;
            var locationId = location.Parameters.Add("$id", SqliteType.Text);
            var locationGroup = location.Parameters.Add("$serverGroupId", SqliteType.Text);
            var locationNumber = location.Parameters.Add("$number", SqliteType.Integer);
            var locationMessage = location.Parameters.Add("$messageId", SqliteType.Text);
            await location.PrepareAsync(cancellationToken);

            var newArticles = 0;
            var newLocations = 0;
            foreach (var header in fresh) {
                articleParameters[0].Value = Guid.CreateVersion7().ToString().ToUpperInvariant();
                articleParameters[1].Value = header.MessageId;
                articleParameters[2].Value = header.Subject;
                articleParameters[3].Value = header.From;
                articleParameters[4].Value = header.Date.ToUnixTimeMilliseconds();
                articleParameters[5].Value = header.References;
                articleParameters[6].Value = header.Bytes;
                articleParameters[7].Value = header.Lines;
                newArticles += await article.ExecuteNonQueryAsync(cancellationToken);

                locationId.Value = Guid.CreateVersion7().ToString().ToUpperInvariant();
                locationGroup.Value = serverGroupId.ToString().ToUpperInvariant();
                locationNumber.Value = header.Number;
                locationMessage.Value = header.MessageId;
                newLocations += await location.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return new IngestResult(newArticles, newLocations, skipped);
        }
    }
}
