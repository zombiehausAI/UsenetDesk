using UsenetDesk.Data.Queries;
using UsenetDesk.Data.Sqlite;

namespace UsenetDesk.Data.Tests {
    public sealed class ArticleQueriesTests {
        [Fact]
        public async Task GroupListShowsNewestFirstAndEachArticleOnce() {
            using var database = await TestDatabase.CreateAsync();
            var (first, groupId) = await IngestFixtures.AddServerGroupAsync(database, "alt.test", "one");
            var (second, _) = await IngestFixtures.AddServerGroupAsync(database, "alt.test", "two");
            var ingest = new SqliteHeaderIngest(database.Factory);
            var cutoff = IngestFixtures.Now.AddDays(-30);
            await ingest.IngestAsync(first, [IngestFixtures.Header(1, "<old@x>", "Old", 5), IngestFixtures.Header(2, "<new@x>", "New", 1)], cutoff, CancellationToken.None);
            await ingest.IngestAsync(second, [IngestFixtures.Header(70, "<new@x>", "New", 1)], cutoff, CancellationToken.None);

            var list = await new ArticleQueries(database.Factory).GetGroupArticlesAsync(groupId, 100, CancellationToken.None);

            Assert.Equal(["<new@x>", "<old@x>"], list.Select(article => article.MessageId));
        }

        [Fact]
        public async Task ArticlesFromOtherGroupsAreNotListed() {
            using var database = await TestDatabase.CreateAsync();
            var (a, groupA) = await IngestFixtures.AddServerGroupAsync(database, "alt.a", "one");
            var (b, groupB) = await IngestFixtures.AddServerGroupAsync(database, "alt.b", "one2");
            var ingest = new SqliteHeaderIngest(database.Factory);
            var cutoff = IngestFixtures.Now.AddDays(-30);
            await ingest.IngestAsync(a, [IngestFixtures.Header(1, "<a@x>", "A", 1)], cutoff, CancellationToken.None);
            await ingest.IngestAsync(b, [IngestFixtures.Header(1, "<b@x>", "B", 1)], cutoff, CancellationToken.None);

            var list = await new ArticleQueries(database.Factory).GetGroupArticlesAsync(groupA, 100, CancellationToken.None);

            Assert.Equal("<a@x>", Assert.Single(list).MessageId);
            Assert.NotEqual(groupA, groupB);
        }

        [Fact]
        public async Task UnreadCountsDropAsArticlesAreMarkedRead() {
            using var database = await TestDatabase.CreateAsync();
            var (serverGroupId, groupId) = await IngestFixtures.AddServerGroupAsync(database);
            await new SqliteHeaderIngest(database.Factory).IngestAsync(serverGroupId, [IngestFixtures.Header(1, "<a@x>", "A", 1), IngestFixtures.Header(2, "<b@x>", "B", 1)], IngestFixtures.Now.AddDays(-30), CancellationToken.None);
            var queries = new ArticleQueries(database.Factory);

            Assert.Equal(2, (await queries.GetUnreadCountsAsync(CancellationToken.None))[groupId]);
            var first = (await queries.GetGroupArticlesAsync(groupId, 10, CancellationToken.None))[0];
            await queries.SetReadAsync([first.Id], true, CancellationToken.None);

            Assert.Equal(1, (await queries.GetUnreadCountsAsync(CancellationToken.None))[groupId]);
            Assert.True((await queries.FindAsync(first.Id, CancellationToken.None))!.IsRead);
            await queries.SetReadAsync([first.Id], false, CancellationToken.None);
            Assert.Equal(2, (await queries.GetUnreadCountsAsync(CancellationToken.None))[groupId]);
        }
    }
}
