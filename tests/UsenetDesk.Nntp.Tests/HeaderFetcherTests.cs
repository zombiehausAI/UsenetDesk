using UsenetDesk.Core.Articles;
using UsenetDesk.Nntp.Fetching;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Nntp.Tests {
    public sealed class HeaderFetcherTests {
        private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

        private static FakeNntpServer ServerWithDays(int count) {
            var options = new FakeServerOptions();
            for (var i = 1; i <= count; i++) {
                var date = Now.AddDays(-(count - i)).ToString("ddd, dd MMM yyyy HH:mm:ss +0000", System.Globalization.CultureInfo.InvariantCulture);
                options.Articles.Add(new FakeArticle(i, $"<{i}@example.com>", $"Post {i}", "a@b", date, string.Empty, "x"));
            }

            return new FakeNntpServer(options);
        }

        private static async Task<List<ArticleHeader>> CollectAsync(IAsyncEnumerable<IReadOnlyList<ArticleHeader>> batches) {
            var all = new List<ArticleHeader>();
            await foreach (var batch in batches) {
                all.AddRange(batch);
            }

            return all;
        }

        [Fact]
        public async Task FirstSyncKeepsOnlyArticlesInsideTheRetentionPeriod() {
            await using var server = ServerWithDays(30);
            await using var connection = await ServerFixture.ConnectAsync(server);

            var headers = await CollectAsync(new GroupHeaderFetcher(connection, 7).FetchAsync("test.group", 0, Now.AddDays(-9.5), CancellationToken.None));

            Assert.Equal(Enumerable.Range(21, 10).Select(i => (long)i).Order(), headers.Select(header => header.Number).Order());
        }

        [Fact]
        public async Task FirstSyncStopsReadingOnceBatchesAreTooOld() {
            await using var server = ServerWithDays(100);
            await using var connection = await ServerFixture.ConnectAsync(server);

            await CollectAsync(new GroupHeaderFetcher(connection, 10).FetchAsync("test.group", 0, Now.AddDays(-5), CancellationToken.None));

            var requests = server.Commands.Count(command => command.StartsWith("OVER", StringComparison.Ordinal));
            Assert.InRange(requests, 1, 3);
        }

        [Fact]
        public async Task LaterSyncsFetchOnlyNewArticles() {
            await using var server = ServerWithDays(20);
            await using var connection = await ServerFixture.ConnectAsync(server);

            var headers = await CollectAsync(new GroupHeaderFetcher(connection, 5).FetchAsync("test.group", 17, Now.AddYears(-1), CancellationToken.None));

            Assert.Equal([18L, 19L, 20L], headers.Select(header => header.Number));
            Assert.Contains("OVER 18-20", server.Commands);
        }

        [Fact]
        public async Task NothingNewMeansNoRequests() {
            await using var server = ServerWithDays(5);
            await using var connection = await ServerFixture.ConnectAsync(server);

            var headers = await CollectAsync(new GroupHeaderFetcher(connection).FetchAsync("test.group", 5, Now.AddYears(-1), CancellationToken.None));

            Assert.Empty(headers);
            Assert.DoesNotContain(server.Commands, command => command.StartsWith("OVER", StringComparison.Ordinal));
        }

        [Fact]
        public async Task EmptyGroupIsFine() {
            await using var server = new FakeNntpServer();
            await using var connection = await ServerFixture.ConnectAsync(server);

            Assert.Empty(await CollectAsync(new GroupHeaderFetcher(connection).FetchAsync("test.group", 0, Now.AddYears(-1), CancellationToken.None)));
        }
    }
}
