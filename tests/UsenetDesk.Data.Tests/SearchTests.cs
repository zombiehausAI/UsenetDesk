using Microsoft.EntityFrameworkCore;
using UsenetDesk.Data.Retention;
using UsenetDesk.Data.Sqlite;

namespace UsenetDesk.Data.Tests {
    public sealed class SearchTests {
        private static async Task<TestDatabase> SeededAsync() {
            var database = await TestDatabase.CreateAsync();
            var (serverGroupId, _) = await IngestFixtures.AddServerGroupAsync(database);
            await new SqliteHeaderIngest(database.Factory).IngestAsync(serverGroupId, [
                IngestFixtures.Header(1, "<1@x>", "Installing Linux on a laptop", 1, "Alice <alice@example.com>"),
                IngestFixtures.Header(2, "<2@x>", "Re: Installing Linux on a laptop", 1, "Bob <bob@example.org>"),
                IngestFixtures.Header(3, "<3@x>", "Café recommendations in Zürich", 2, "Carol <carol@example.net>"),
                IngestFixtures.Header(4, "<4@x>", "Unrelated topic", 3, "Dave <dave@example.com>"),
            ], IngestFixtures.Now.AddDays(-60), CancellationToken.None);
            return database;
        }

        [Theory]
        [InlineData("linux laptop", "<1@x>,<2@x>")]
        [InlineData("lin", "<1@x>,<2@x>")]
        [InlineData("bob", "<2@x>")]
        [InlineData("cafe zurich", "<3@x>")]
        [InlineData("nothing matches this", "")]
        public async Task WordsMatchAsPrefixesAndAccentsAreFolded(string query, string expectedIds) {
            using var database = await SeededAsync();

            var results = await new SqliteArticleSearch(database.Factory).SearchAsync(query, 50, CancellationToken.None);

            Assert.Equal(expectedIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Order(), results.Select(result => result.MessageId).Order());
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\"*()")]
        public async Task EmptyOrPunctuationOnlyQueriesReturnNothing(string query) {
            using var database = await SeededAsync();

            Assert.Empty(await new SqliteArticleSearch(database.Factory).SearchAsync(query, 50, CancellationToken.None));
        }

        [Theory]
        [InlineData("linux OR \"unterminated")]
        [InlineData("NEAR(a b) AND NOT x*")]
        [InlineData("subject:linux")]
        public async Task SearchSyntaxTypedByTheUserCannotBreakTheQuery(string query) {
            using var database = await SeededAsync();

            await new SqliteArticleSearch(database.Factory).SearchAsync(query, 50, CancellationToken.None);
        }

        [Fact]
        public void QueryBuilderQuotesEveryTerm() {
            Assert.Equal("\"Linux\"* \"laptop\"*", SqliteArticleSearch.BuildQuery("Linux, laptop!"));
            Assert.Null(SqliteArticleSearch.BuildQuery("***"));
        }

        [Fact]
        public async Task PurgedArticlesLeaveTheIndex() {
            using var database = await SeededAsync();

            await new RetentionPurger(database.Factory).PurgeAsync(new UsenetDesk.Core.Retention.RetentionPeriod(1, UsenetDesk.Core.Retention.RetentionUnit.Days), IngestFixtures.Now.AddDays(1).AddHours(1), CancellationToken.None);

            var results = await new SqliteArticleSearch(database.Factory).SearchAsync("linux", 50, CancellationToken.None);
            Assert.Empty(results);
        }

        [Fact]
        public async Task RebuildRestoresAnEmptiedIndex() {
            using var database = await SeededAsync();
            var search = new SqliteArticleSearch(database.Factory);
            await using (var db = database.Factory.CreateDbContext()) {
                await db.Database.ExecuteSqlRawAsync("INSERT INTO ArticleSearch(ArticleSearch) VALUES('delete-all')");
            }

            Assert.Empty(await search.SearchAsync("linux", 50, CancellationToken.None));
            await search.RebuildAsync(CancellationToken.None);

            Assert.Equal(2, (await search.SearchAsync("linux", 50, CancellationToken.None)).Count);
        }
    }
}
