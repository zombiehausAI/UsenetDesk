using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Search;

namespace UsenetDesk.Data.Sqlite {
    /// <summary>Full-text search over subject and sender using SQLite FTS5. The index is kept current by triggers and can be rebuilt at any time.</summary>
    public sealed class SqliteArticleSearch : IArticleSearch {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;

        public SqliteArticleSearch(IDbContextFactory<UsenetDeskDbContext> factory) {
            _factory = factory;
        }

        /// <summary>Turns what the user typed into a safe FTS5 query: every word must match, as a prefix. Operators and punctuation are ignored.</summary>
        public static string? BuildQuery(string text) {
            var terms = new List<string>();
            var word = new StringBuilder();
            foreach (var c in text + " ") {
                if (char.IsLetterOrDigit(c)) {
                    word.Append(c);
                } else if (word.Length > 0) {
                    terms.Add("\"" + word + "\"*");
                    word.Clear();
                }
            }

            return terms.Count == 0 ? null : string.Join(' ', terms.Take(12));
        }

        public async Task<IReadOnlyList<ArticleSummary>> SearchAsync(string query, int limit, CancellationToken cancellationToken) {
            var match = BuildQuery(query);
            if (match is null) {
                return [];
            }

            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT a.Id, a.MessageId, a.Subject, a.\"From\", a.Date, a.\"References\", a.Bytes, a.IsRead " +
                "FROM ArticleSearch s JOIN Article a ON a.rowid = s.rowid WHERE ArticleSearch MATCH $match ORDER BY s.rank LIMIT $limit";
            command.Parameters.AddWithValue("$match", match);
            command.Parameters.AddWithValue("$limit", Math.Clamp(limit, 1, 1000));

            var results = new List<ArticleSummary>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) {
                results.Add(new ArticleSummary(
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(4)),
                    reader.GetString(5),
                    reader.GetInt64(6),
                    reader.GetBoolean(7)));
            }

            return results;
        }

        /// <summary>Rebuilds the whole index from the Article table.</summary>
        public async Task RebuildAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Database.ExecuteSqlRawAsync("INSERT INTO ArticleSearch(ArticleSearch) VALUES('rebuild')", cancellationToken);
        }
    }
}
