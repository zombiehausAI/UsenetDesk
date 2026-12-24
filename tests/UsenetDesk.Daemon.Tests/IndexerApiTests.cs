using UsenetDesk.Core.Api;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Daemon.Tests {
    public sealed class IndexerApiTests {
        private static IndexerInput Input(FakeIndexer fake, string key = "goodkey") {
            return new IndexerInput("Fake", fake.Address, key, true, 0, 0);
        }

        [Fact]
        public async Task TestReportsCapabilitiesAndWrongKey() {
            await using var fake = await FakeIndexer.StartAsync();
            await using var daemon = await RunningDaemon.StartAsync();

            var good = await daemon.Client.Indexers.TestAsync(Input(fake), CancellationToken.None);
            Assert.True(good.Ok);
            Assert.True(good.SupportsTv);
            Assert.False(good.SupportsMovie);

            var bad = await daemon.Client.Indexers.TestAsync(Input(fake, "wrong"), CancellationToken.None);
            Assert.False(bad.Ok);
            Assert.Contains("API key", bad.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("wrong", bad.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task KeyIsEncryptedAtRestAndNeverListed() {
            await using var fake = await FakeIndexer.StartAsync();
            await using var daemon = await RunningDaemon.StartAsync();

            var created = await daemon.Client.Indexers.CreateAsync(Input(fake, "goodkey"), CancellationToken.None);
            var listed = await daemon.Client.Indexers.ListAsync(CancellationToken.None);

            Assert.True(created.HasApiKey);
            Assert.DoesNotContain("goodkey", System.Text.Json.JsonSerializer.Serialize(listed), StringComparison.Ordinal);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Assert.DoesNotContain("goodkey", System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(daemon.Folder.DatabaseFile)), StringComparison.Ordinal);
        }

        [Fact]
        public async Task SearchReturnsResultsAndNzbIsFetchedOnlyOnRequest() {
            await using var fake = await FakeIndexer.StartAsync();
            await using var daemon = await RunningDaemon.StartAsync();
            await daemon.Client.Indexers.CreateAsync(Input(fake), CancellationToken.None);

            var response = await daemon.Client.Indexers.SearchAsync(new SearchQuery("release"), CancellationToken.None);

            var result = Assert.Single(response.Results);
            Assert.Equal("Release.One", result.Title);
            Assert.Empty(response.Failures);
            Assert.DoesNotContain(fake.Queries, q => q.Contains("t=get", StringComparison.Ordinal));
        }

        [Fact]
        public async Task OneBrokenIndexerIsReportedWhileTheOtherStillAnswers() {
            await using var good = await FakeIndexer.StartAsync();
            await using var broken = await FakeIndexer.StartAsync();
            await using var daemon = await RunningDaemon.StartAsync();
            await daemon.Client.Indexers.CreateAsync(Input(good), CancellationToken.None);
            await daemon.Client.Indexers.CreateAsync(new IndexerInput("Broken", broken.Address, "stale", true, 1, 0), CancellationToken.None);

            var response = await daemon.Client.Indexers.SearchAsync(new SearchQuery("release"), CancellationToken.None);

            Assert.Single(response.Results);
            Assert.Contains("Broken", response.Failures.Keys);
        }

        [Fact]
        public async Task SearchWithoutIndexersExplainsWhatToDo() {
            await using var daemon = await RunningDaemon.StartAsync();
            var ex = await Assert.ThrowsAsync<UsenetDesk.Client.DaemonApiException>(() => daemon.Client.Indexers.SearchAsync(new SearchQuery("x"), CancellationToken.None));
            Assert.Contains("No indexer is set up", ex.Problem.Detail, StringComparison.Ordinal);
        }

        [Fact]
        public async Task PlainHttpToARemoteHostIsRefused() {
            await using var daemon = await RunningDaemon.StartAsync();
            var ex = await Assert.ThrowsAsync<UsenetDesk.Client.DaemonApiException>(() => daemon.Client.Indexers.CreateAsync(new IndexerInput("X", "http://indexer.example", "k", true, 0, 1), CancellationToken.None));
            Assert.Contains("https", ex.Problem.Detail, StringComparison.Ordinal);
        }

        [Fact]
        public async Task UpdateWithoutAKeyKeepsTheSavedKey() {
            await using var fake = await FakeIndexer.StartAsync();
            await using var daemon = await RunningDaemon.StartAsync();
            var created = await daemon.Client.Indexers.CreateAsync(Input(fake), CancellationToken.None);

            await daemon.Client.Indexers.UpdateAsync(created.Id, Input(fake) with { ApiKey = null, Name = "Renamed" }, CancellationToken.None);

            var test = await daemon.Client.Indexers.TestSavedAsync(created.Id, CancellationToken.None);
            Assert.True(test.Ok);
            Assert.Equal("Renamed", Assert.Single(await daemon.Client.Indexers.ListAsync(CancellationToken.None)).Name);
        }
    }
}
