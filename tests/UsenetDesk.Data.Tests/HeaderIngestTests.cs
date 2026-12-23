using Microsoft.EntityFrameworkCore;
using UsenetDesk.Data.Sqlite;

namespace UsenetDesk.Data.Tests {
    public sealed class HeaderIngestTests {
        [Fact]
        public async Task NewHeadersAreStoredWithTheirLocations() {
            using var database = await TestDatabase.CreateAsync();
            var (serverGroupId, _) = await IngestFixtures.AddServerGroupAsync(database);
            var ingest = new SqliteHeaderIngest(database.Factory);

            var result = await ingest.IngestAsync(serverGroupId, [IngestFixtures.Header(10, "<a@x>", "First", 1), IngestFixtures.Header(11, "<b@x>", "Second", 2)], IngestFixtures.Now.AddDays(-30), CancellationToken.None);

            Assert.Equal(2, result.NewArticles);
            Assert.Equal(2, result.NewLocations);
            await using var db = database.Factory.CreateDbContext();
            Assert.Equal(2, await db.Articles.CountAsync());
            Assert.Equal([10L, 11L], await db.ArticleLocations.OrderBy(location => location.ArticleNumber).Select(location => location.ArticleNumber).ToListAsync());
        }

        [Fact]
        public async Task HeadersOlderThanTheCutoffAreNeverStored() {
            using var database = await TestDatabase.CreateAsync();
            var (serverGroupId, _) = await IngestFixtures.AddServerGroupAsync(database);

            var result = await new SqliteHeaderIngest(database.Factory).IngestAsync(serverGroupId, [IngestFixtures.Header(1, "<old@x>", "Old", 90), IngestFixtures.Header(2, "<new@x>", "New", 1)], IngestFixtures.Now.AddDays(-30), CancellationToken.None);

            Assert.Equal(1, result.SkippedOld);
            Assert.Equal(1, result.NewArticles);
            await using var db = database.Factory.CreateDbContext();
            Assert.Equal("<new@x>", (await db.Articles.SingleAsync()).MessageId);
        }

        [Fact]
        public async Task IngestingTheSameHeadersAgainChangesNothing() {
            using var database = await TestDatabase.CreateAsync();
            var (serverGroupId, _) = await IngestFixtures.AddServerGroupAsync(database);
            var ingest = new SqliteHeaderIngest(database.Factory);
            var headers = new[] { IngestFixtures.Header(1, "<a@x>", "A", 1) };

            await ingest.IngestAsync(serverGroupId, headers, IngestFixtures.Now.AddDays(-30), CancellationToken.None);
            var again = await ingest.IngestAsync(serverGroupId, headers, IngestFixtures.Now.AddDays(-30), CancellationToken.None);

            Assert.Equal(0, again.NewArticles);
            Assert.Equal(0, again.NewLocations);
        }

        [Fact]
        public async Task SameMessageOnTwoServersIsOneArticleWithTwoLocations() {
            using var database = await TestDatabase.CreateAsync();
            var (first, _) = await IngestFixtures.AddServerGroupAsync(database, "alt.test", "one");
            var (second, _) = await IngestFixtures.AddServerGroupAsync(database, "alt.test", "two");
            var ingest = new SqliteHeaderIngest(database.Factory);

            await ingest.IngestAsync(first, [IngestFixtures.Header(500, "<same@x>", "Shared", 1)], IngestFixtures.Now.AddDays(-30), CancellationToken.None);
            var result = await ingest.IngestAsync(second, [IngestFixtures.Header(9000, "<same@x>", "Shared", 1)], IngestFixtures.Now.AddDays(-30), CancellationToken.None);

            Assert.Equal(0, result.NewArticles);
            Assert.Equal(1, result.NewLocations);
            await using var db = database.Factory.CreateDbContext();
            Assert.Equal(1, await db.Articles.CountAsync());
            Assert.Equal([500L, 9000L], await db.ArticleLocations.OrderBy(location => location.ArticleNumber).Select(location => location.ArticleNumber).ToListAsync());
        }

        [Fact]
        public async Task HostileTextIsStoredAsDataNotExecuted() {
            using var database = await TestDatabase.CreateAsync();
            var (serverGroupId, _) = await IngestFixtures.AddServerGroupAsync(database);

            await new SqliteHeaderIngest(database.Factory).IngestAsync(serverGroupId, [IngestFixtures.Header(1, "<a@x>", "x'); DROP TABLE Article; --", 1)], IngestFixtures.Now.AddDays(-30), CancellationToken.None);

            await using var db = database.Factory.CreateDbContext();
            Assert.Equal("x'); DROP TABLE Article; --", (await db.Articles.SingleAsync()).Subject);
        }

        [Fact]
        public async Task LargeBatchesAreFast() {
            using var database = await TestDatabase.CreateAsync();
            var (serverGroupId, _) = await IngestFixtures.AddServerGroupAsync(database);
            var headers = Enumerable.Range(1, 20000).Select(i => IngestFixtures.Header(i, $"<{i}@x>", $"Subject {i}", 1)).ToList();
            var watch = System.Diagnostics.Stopwatch.StartNew();

            var result = await new SqliteHeaderIngest(database.Factory).IngestAsync(serverGroupId, headers, IngestFixtures.Now.AddDays(-30), CancellationToken.None);

            Assert.Equal(20000, result.NewArticles);
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"20000 headers took {watch.Elapsed}");
        }
    }
}
