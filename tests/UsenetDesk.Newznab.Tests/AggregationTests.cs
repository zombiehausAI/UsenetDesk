using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab.Tests {
    public class AggregationTests {
        private sealed class FakeProvider : ISearchProvider {
            private readonly IReadOnlyList<SearchResult> _results;
            private readonly string? _failure;

            public FakeProvider(string name, IReadOnlyList<SearchResult> results, string? failure = null) {
                Name = name;
                _results = results;
                _failure = failure;
            }

            public Guid Id { get; } = Guid.NewGuid();

            public string Name { get; }

            public Task<ProviderCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken) {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<SearchResult>> SearchAsync(SearchQuery query, CancellationToken cancellationToken) {
                return _failure is null ? Task.FromResult(_results) : throw new IndexerException(_failure);
            }

            public Task<byte[]> GetNzbAsync(string resultId, CancellationToken cancellationToken) {
                return Task.FromResult(new byte[] { 1 });
            }
        }

        private static SearchResult Result(string indexer, string title, long size = 100, string poster = "p", int day = 3) {
            return new SearchResult(Guid.NewGuid(), indexer, "id-" + indexer, title, size, new DateTimeOffset(2026, 3, day, 12, 0, 0, TimeSpan.Zero), poster, "g", "c", 0);
        }

        [Fact]
        public void SameReleaseOnTwoIndexersKeepsTheFirst() {
            var merged = ResultDeduplicator.Merge([Result("A", "Some.Show.S01E01"), Result("B", "some show s01e01")]);
            Assert.Equal("A", Assert.Single(merged).IndexerName);
        }

        [Fact]
        public void DifferentSizePosterOrDayAreDifferentReleases() {
            var merged = ResultDeduplicator.Merge([Result("A", "x"), Result("B", "x", size: 101), Result("C", "x", poster: "q"), Result("D", "x", day: 4)]);
            Assert.Equal(4, merged.Count);
        }

        [Fact]
        public async Task OneFailingIndexerDoesNotHideTheOthers() {
            var good = new FakeProvider("Good", [Result("Good", "x")]);
            var bad = new FakeProvider("Bad", [], "The indexer refused the API key.");
            var outcome = await SearchAggregator.SearchAsync([bad, good], new SearchQuery("x"), CancellationToken.None);
            Assert.Single(outcome.Results);
            Assert.Equal("The indexer refused the API key.", outcome.Failures["Bad"]);
        }

        [Fact]
        public async Task NzbComesFromTheIndexerThatListedIt() {
            var provider = new FakeProvider("A", []);
            var result = Result("A", "x") with { IndexerId = provider.Id };
            Assert.Equal([1], await SearchAggregator.GetNzbAsync([provider], result, CancellationToken.None));
            await Assert.ThrowsAsync<IndexerException>(() => SearchAggregator.GetNzbAsync([], result, CancellationToken.None));
        }
    }
}
