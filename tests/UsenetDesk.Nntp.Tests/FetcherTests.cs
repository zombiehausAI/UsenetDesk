using UsenetDesk.Nntp.Errors;
using UsenetDesk.Nntp.Fetching;
using UsenetDesk.Nntp.Pooling;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Nntp.Tests {
    public sealed class FetcherTests {
        private static ServerPool Pool(FakeNntpServer server, string name, int priority, bool fillOnly = false) {
            return new ServerPool(Guid.NewGuid(), name, priority, fillOnly, new NntpConnectionPool(ServerFixture.EndpointFor(server), 2, 0));
        }

        [Fact]
        public async Task LowestPriorityNumberIsAskedFirst() {
            await using var main = ServerFixture.WithArticles();
            await using var backup = ServerFixture.WithArticles();
            var first = Pool(main, "main", 1);
            var second = Pool(backup, "backup", 2);
            await using var _ = first.Pool;
            await using var __ = second.Pool;

            var result = await new ArticleFetcher([second, first]).FetchBodyAsync("<one@example.com>", ConnectionPurpose.Read, CancellationToken.None);

            Assert.Equal(first.ServerId, result.ServerId);
            Assert.Equal(0, backup.ConnectionsAccepted);
        }

        [Fact]
        public async Task A430FallsBackToTheNextServer() {
            await using var main = ServerFixture.WithArticles(options => options.Articles.Clear());
            await using var backup = ServerFixture.WithArticles();
            var first = Pool(main, "main", 1);
            var second = Pool(backup, "backup", 2);
            await using var _ = first.Pool;
            await using var __ = second.Pool;

            var result = await new ArticleFetcher([first, second]).FetchBodyAsync("<one@example.com>", ConnectionPurpose.Read, CancellationToken.None);

            Assert.Equal(second.ServerId, result.ServerId);
        }

        [Fact]
        public async Task FillOnlyServersComeLastEvenWithBetterPriority() {
            await using var block = ServerFixture.WithArticles();
            await using var main = ServerFixture.WithArticles();
            var fill = Pool(block, "block", 1, fillOnly: true);
            var normal = Pool(main, "main", 9);
            await using var _ = fill.Pool;
            await using var __ = normal.Pool;

            var result = await new ArticleFetcher([fill, normal]).FetchBodyAsync("<one@example.com>", ConnectionPurpose.Read, CancellationToken.None);

            Assert.Equal(normal.ServerId, result.ServerId);
            Assert.Equal(0, block.ConnectionsAccepted);
        }

        [Fact]
        public async Task FillOnlyServerIsUsedWhenOthersLackTheArticle() {
            await using var block = ServerFixture.WithArticles();
            await using var main = ServerFixture.WithArticles(options => options.Articles.Clear());
            var fill = Pool(block, "block", 1, fillOnly: true);
            var normal = Pool(main, "main", 2);
            await using var _ = fill.Pool;
            await using var __ = normal.Pool;

            var result = await new ArticleFetcher([fill, normal]).FetchBodyAsync("<one@example.com>", ConnectionPurpose.Read, CancellationToken.None);

            Assert.Equal(fill.ServerId, result.ServerId);
        }

        [Fact]
        public async Task WhenNobodyHasItTheErrorListsEveryServer() {
            await using var a = ServerFixture.WithArticles(options => options.Articles.Clear());
            await using var b = ServerFixture.WithArticles(options => options.Articles.Clear());
            var one = Pool(a, "Alpha", 1);
            var two = Pool(b, "Beta", 2);
            await using var _ = one.Pool;
            await using var __ = two.Pool;

            var error = await Assert.ThrowsAsync<ArticleUnavailableException>(() => new ArticleFetcher([one, two]).FetchBodyAsync("<x@y>", ConnectionPurpose.Read, CancellationToken.None));

            Assert.Contains("Alpha", error.Message, StringComparison.Ordinal);
            Assert.Contains("Beta", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ADeadServerDoesNotStopTheFallback() {
            var dead = ServerFixture.WithArticles();
            var deadPool = Pool(dead, "dead", 1);
            await dead.DisposeAsync();
            await using var live = ServerFixture.WithArticles();
            var livePool = Pool(live, "live", 2);
            await using var _ = deadPool.Pool;
            await using var __ = livePool.Pool;

            var result = await new ArticleFetcher([deadPool, livePool]).FetchBodyAsync("<one@example.com>", ConnectionPurpose.Read, CancellationToken.None);

            Assert.Equal(livePool.ServerId, result.ServerId);
        }

        [Fact]
        public async Task NoServersGivesAClearMessage() {
            var error = await Assert.ThrowsAsync<ArticleUnavailableException>(() => new ArticleFetcher([]).FetchBodyAsync("<x@y>", ConnectionPurpose.Read, CancellationToken.None));

            Assert.Contains("Add one in Settings", error.Message, StringComparison.Ordinal);
        }
    }
}
